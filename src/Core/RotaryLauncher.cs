using System.Collections.Generic;
using System.Linq;

namespace NOAH90.Core
{
    public enum LauncherSide
    {
        Right,
        Left,
    }

    // The AH-90's 24-round AGM-48 rotary launcher (Seb, 2026-12-07): the
    // UH-90's 12-round launcher made twice as long, with a second chute and
    // hatch on the right, in the large cargo bay renamed "Weapon Bay" (0.10.0:
    // "Mission Bay").
    //
    // The UH-90's launcher (game files, 0.34.6) is one static drum mesh, 1.78 m
    // long, with a chute box along its upper left; 12 MountedMissiles stacked
    // 1 cm apart in that chute, each sliding 0.5 m out to the left before it
    // flies; and one hatch hinged at the top. Nothing turns. The AH-90's copy
    // adds a second drum behind the first, a mirrored copy of each drum for
    // the right chute, a mirrored hatch and 12 mirrored missiles.
    public static class RotaryLauncher
    {
        public const string SourceKey = "AGM1_rotaryLauncher_UtilityHelo1";
        public const string Key = "AH90_AGM1_rotaryLauncherx24";
        public const string MountName = "AGM-48 x24";

        public const int SourceRounds = 12;
        public const int PerSide = 12;
        public const int Rounds = 2 * PerSide;

        // The UH-90 launcher's empty mass and an AGM-48's (game files, 0.34.6:
        // 150 kg empty, 750 kg loaded). Two drums weigh twice as much.
        public const float SourceEmptyMass = 150f;
        public const float MissileMass = 50f;
        public const float EmptyMass = 2 * SourceEmptyMass;
        public static float LoadedMass => EmptyMass + Rounds * MissileMass;
        public const float EmptyCostFactor = 2f;

        // The UH-90's sets. The large one excludes the front and the rear bay
        // and the other way round; no game code refers to set names.
        public const string CargoBaySet = "Cargo Bay";
        // "Mission Bay" in 0.10.x, with the cargo options kept; since 0.11.0
        // (Seb) the "Weapon Bay" with only empty and the 24-round launcher.
        public const string MissionBayName = "Weapon Bay";
        // The UH-90's AI loadouts that carry pallets in the large bay. With the
        // pallets gone from it they are switched off (Seb, 0.11.0);
        // AircraftParameters.GetRandomStandardLoadout skips disabled ones.
        // Since game 0.35 the rule goes by content as well (AiLoadoutOff):
        // 0.35 added "Repair", with a dozer in the large bay. 0.35's new
        // "Troops" (UH-90 launcher in front, troops in the rear bay) is off
        // too (Seb, 2026-12-18), so "Gunship" is the AH-90's only AI loadout.
        public static readonly string[] DisabledAiLoadouts = { "Vehicle Rearming", "Naval Rearming", "Troops" };
        public const string FrontBaySet = "Cargo Bay (Front)";
        public const string RearBaySet = "Cargo Bay (Rear)";

        // Where the front bay's hardpoint is, seen from the large bay's (both
        // on floor_F, same orientation; game files, 0.34.6). The builder reads
        // the real value from the UH-90 and compares it with this one.
        public static readonly float[] ExpectedBayOffset = { 0f, -0.003f, 0.650f };
        public const float ExpectedDrumLength = 1.782f;

        // The mirrored drum that carries the right chute is this much smaller
        // around the drum's axis, so its cylinder hides inside the original and
        // only its chute shows; and a little shorter, so its ends stay inside.
        public const float MirrorShrink = 0.995f;
        public const float MirrorShrinkLength = 0.998f;

        // The rear hull is 1 to 2 cm narrower at chute height than the chute
        // reaches (outer skin |x| about 1.30 there, the chute ends at 1.315),
        // so the rear drums are this much narrower across. Their chutes then
        // end inside the hull wall (inner face about 1.18 to 1.26).
        public const float RearNarrow = 0.96f;

        // The UH-90's side doors and the launcher panel that replaces the left
        // one; the AH-90 gets a mirrored panel on the right. LauncherDoors
        // swaps both while the launcher is fitted. Parts are looked up by name
        // in the helicopter's part list: the game detaches them from the
        // helicopter's hierarchy when it gives each its own rigidbody (hangar
        // preview, the player's own aircraft); door and panel stay children.
        public const string LeftPart = "fuselage_L";
        public const string RightPart = "fuselage_R";
        public const string LeftDoorName = "slidingDoor_L";
        public const string LeftPanelName = "AGMPanel_L";
        public const string RightDoorName = "slidingDoor_R";
        public const string RightPanelName = "AGMPanel_R";
        public static string LeftPanel => LeftPart + "/" + LeftPanelName;
        public static string RightDoor => RightPart + "/" + RightDoorName;
        public static string RightPanel => RightPart + "/" + RightPanelName;

        // A weapon station fires its weapons in the order of Weapon.priority
        // (WeaponStation.SortWeapons; position only breaks ties). Every AGM-48
        // on the helicopter shares one station, and the pylon racks' missiles
        // have priority 0 (game files, 0.34.6). So the bay's missiles start
        // above them: with AGM-48 on the pylons too, those go first. Within the
        // bay: right, left, right, left, the right side first (Seb).
        public const int PriorityBase = 100;

        public static int Priority(LauncherSide side, int n)
        {
            return PriorityBase + 2 * n + (side == LauncherSide.Right ? 0 : 1);
        }

        // The bay's launch order, as the game sorts it.
        public static List<(LauncherSide Side, int N)> LaunchOrder()
        {
            var all = new List<(LauncherSide, int)>();
            for (int n = 0; n < PerSide; n++)
            {
                all.Add((LauncherSide.Left, n));
                all.Add((LauncherSide.Right, n));
            }
            return all.OrderBy(m => Priority(m.Item1, m.Item2)).ToList();
        }

        // A loadout (one mount key per set) after the AI swap: where the front
        // bay has the UH-90's launcher, the Weapon Bay gets the AH-90's and
        // both small bays are emptied, since the Weapon Bay excludes them.
        public static List<T> WithLongLauncher<T>(IReadOnlyList<T> loadout, System.Func<T, bool> isSource, T longLauncher,
            int missionBay, int frontBay, int rearBay)
        {
            var result = loadout.ToList();
            if (frontBay < 0 || frontBay >= result.Count || !isSource(result[frontBay])) return result;
            if (missionBay < 0 || missionBay >= result.Count) return result;
            result[missionBay] = longLauncher;
            result[frontBay] = default;
            if (rearBay >= 0 && rearBay < result.Count) result[rearBay] = default;
            return result;
        }

        // The hangar default: the AH-90's launcher in the Weapon Bay and both
        // small bays empty, since the Weapon Bay excludes them. `default` is an
        // empty entry (null, or Loadout.Mount.Empty since game 0.35).
        public static List<T> WithDefaultBays<T>(IReadOnlyList<T> loadout, T longLauncher, int missionBay, int frontBay, int rearBay)
        {
            var result = (loadout ?? new List<T>()).ToList();
            if (missionBay >= 0 && missionBay < result.Count) result[missionBay] = longLauncher;
            if (frontBay >= 0 && frontBay < result.Count) result[frontBay] = default;
            if (rearBay >= 0 && rearBay < result.Count) result[rearBay] = default;
            return result;
        }

        // An AI loadout's Weapon Bay entry once the bay offers only empty and
        // the launcher: anything else, such as the UH-90's cargo (a cargo
        // mount with its units since game 0.35), becomes empty.
        public static List<T> WithoutUnoffered<T>(IReadOnlyList<T> loadout, int missionBay, System.Func<T, bool> offered)
        {
            var result = (loadout ?? new List<T>()).ToList();
            if (CarriesUnoffered(result, missionBay, offered)) result[missionBay] = default;
            return result;
        }

        public static bool CarriesUnoffered<T>(IReadOnlyList<T> loadout, int missionBay, System.Func<T, bool> offered)
        {
            return loadout != null && missionBay >= 0 && missionBay < loadout.Count && !offered(loadout[missionBay]);
        }

        // An AI loadout is switched off when it is one of the named supply
        // runs or carries in the large bay what the Weapon Bay no longer
        // offers (cargo): without it, the run has nothing left to do. In
        // 0.34.6 both describe the same two loadouts; in 0.35 the content
        // rule also takes "Repair" (a dozer in the large bay). Run it after
        // WithLongLauncher, which puts the AH-90's launcher into the bay.
        public static bool AiLoadoutOff<T>(string name, IReadOnlyList<T> loadout, int missionBay, System.Func<T, bool> offered)
        {
            return DisabledAiLoadouts.Contains(name) || CarriesUnoffered(loadout, missionBay, offered);
        }
    }
}
