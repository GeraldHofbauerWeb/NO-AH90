using System.Collections.Generic;
using System.Linq;

namespace NOAH90.Core
{
    // A weapon mount the mod builds from the game's own: the rack of RackKey,
    // with each of its rounds replaced by the missile MissileKey carries
    // (model, rail settings of the rack's round, WeaponInfo). The empty rack
    // keeps RackKey's radar signature and drag; each loaded round adds what
    // one round adds on RoundValuesKey. Copied from the EA-12
    // (NO-RevokerECR), like the rest of the shared code.
    public sealed class SwappedMount
    {
        public string Key;
        public string RackKey;
        public string MissileKey;
        public string RoundValuesKey;
        // Where a new missile sits relative to the round it replaces, in
        // metres in that round's parent space. OutwardX moves it away from
        // the rack's centre line (rounds on the centre line stay there).
        public float OutwardX;
        public float Y;
        public float Z;
        // 0: one missile per round of the rack. 1: a single missile on the
        // rack's centre line (the mean x of its rounds); OutwardX then has no
        // effect. Other values are not supported.
        public int Rounds;
    }

    // RCS and drag of a mount follow the game's own rule: the empty rack has
    // emptyRCS/emptyDrag, and every loaded round adds
    // (RCS - emptyRCS) / ammo, which it takes away again at launch
    // (WeaponMount.GetRCSPerRound, MountedMissile.AttachToHardpoint).
    public static class MountMath
    {
        public static float PerRound(float loaded, float empty, int ammo)
        {
            return ammo > 0 ? (loaded - empty) / ammo : 0f;
        }

        public static float Loaded(float rackEmpty, float perRound, int rounds)
        {
            return rackEmpty + perRound * rounds;
        }

        public static float Outward(float x, float outward)
        {
            return x > 0f ? x + outward : x < 0f ? x - outward : x;
        }

        public static float Centre(params float[] xs)
        {
            if (xs.Length == 0) return 0f;
            float sum = 0f;
            foreach (float x in xs) sum += x;
            return sum / xs.Length;
        }

        // What one hardpoint with the mount costs: the empty rack plus every
        // round (WeaponChecker.GetLoadoutFullValue).
        public static float Cost(float emptyCost, float costPerRound, int rounds)
        {
            return emptyCost + costPerRound * rounds;
        }
    }

    // The AH-90's weapon options (Seb, 2026-12-06). The hardpoint sets are the
    // Ibis's without the door guns and the slingload hook; the fuselage pylons
    // offer more, and the large cargo bay is the "Weapon Bay" with the
    // 24-round launcher (RotaryLauncher). All keys are jsonKeys, which can differ from the asset
    // names: Seb's "AGM_heavy_double" (the Chicane's double heavy AGM) is
    // AGM_heavyx2.
    public static class WeaponTable
    {
        // No longer offered. The helicopter shows these hardpoints as if they
        // were set to empty. Door guns since 0.1.0, the slingload hook since 0.2.0.
        public static readonly string[] RemovedSets = { "Door guns", "Slingload Hook" };

        public static readonly string[] FuselageSets = { "Left Fuselage Pylon", "Right Fuselage Pylon" };

        // Taken off the fuselage pylons: the ECM is built in (0.2.0).
        public static readonly string[] FuselageRemovals = { "ECMPod1" };

        // Added after the Ibis's own fuselage pylon options, in this order.
        // 0.1.0 and 0.2.0; AGM-48 x4 (AGM1_quad) was one of them until 0.11.0
        // (Seb, 2026-12-07: taken off again). 0.12.0 (Seb): AGM-68 x1 and
        // AGM-99 x1, the fighters' single pylon mounts. 0.13.0 (Seb): IRM-S2
        // x1, MMR-S3 x1 and AGM-48 x3. Only the game's own mounts: the
        // vanilla check reads every key here before the AH-90 is built.
        public static readonly string[] FuselageAdditions =
        {
            "AGM_heavyx2", "Rocket2_4Podx3", "RocketPod1_triple", "AShM1_single",
            "AShM2_double", "IRMS1_triple", "AAM3_double", "AGM_heavy_single", "AShM2_single",
            "AAM3_single", "AAM1_single", "AGM1_triple",
        };

        // The mod's own racks for the fuselage pylons, offered after the
        // additions. 0.13.0 (Seb, 2026-12-15): Eyeball Mk.II x3 on the AGM-48
        // x3 rack. The Eyeball has the AGM-48's numbers (50 kg, 0.09 per
        // round, in-flight RCS 0.02), and the game's double racks of both are
        // alike in every value (AGM1_double_compact and
        // AGM_scanner1_double_compact: RCS 0.01/0.001, drag 0.12/0.01, empty
        // cost 0.04, rounds at the same spots), so each round adds what an
        // AGM-48 adds on this rack: the mount ends up with the AGM-48 x3's
        // RCS, drag, mass and cost. The rack's rounds and the Eyeball model
        // share their origin (game files, 0.34.6), so no offset.
        public static readonly SwappedMount[] SwappedMounts =
        {
            new SwappedMount
            {
                Key = "AH90_AGM_scanner1_triple", RackKey = "AGM1_triple",
                MissileKey = "AGM_scanner1_double_compact", RoundValuesKey = "AGM1_triple",
                OutwardX = 0f, Y = 0f, Z = 0f,
            },
        };

        // What the hangar preselects on the fuselage pylons, in the order of
        // FuselageSets (Seb, 2026-12-07): IRM-S1 x3 on the left, AGR-18
        // Lynchpin x21 (three pods) on the right. 0.2.0 to 0.9.1 had AGM-48 x4
        // on both; the Ibis has the ECM pod on the left and AT-145 x4 on the
        // right.
        public static readonly string[] FuselageDefaults = { "IRMS1_triple", "RocketPod1_triple" };

        // What the AI loadouts carry where the Ibis's have the ECM pod (all
        // four, right pylon): AGR-18 Lynchpin x21 since 0.11.0 (Seb), like the
        // player's default there; AGM-48 x4 before.
        public const string EcmPodReplacement = "RocketPod1_triple";

        // The vanilla options without the removed ones, followed by the
        // additions they do not have yet and the mod's own racks.
        public static List<string> FuselageOptions(IEnumerable<string> vanilla)
        {
            var result = vanilla.Where(k => !FuselageRemovals.Contains(k)).ToList();
            foreach (string key in FuselageAdditions.Concat(SwappedMounts.Select(m => m.Key)))
            {
                if (!result.Contains(key)) result.Add(key);
            }
            return result;
        }

        // A loadout's keys with every removed fuselage option replaced.
        public static List<string> WithoutRemovedOptions(IEnumerable<string> loadout, string replacement)
        {
            return loadout.Select(k => k != null && FuselageRemovals.Contains(k) ? replacement : k).ToList();
        }
    }

    // Loadouts and set exclusions refer to hardpoint sets by position, so
    // removing a set moves every later one down by one.
    public static class SetIndex
    {
        // The position a set has after the set at `removed` is gone; -1 for
        // the removed set itself.
        public static int After(int index, int removed)
        {
            return index == removed ? -1 : index > removed ? index - 1 : index;
        }

        // A set's exclusion list after the removal: the removed set drops out,
        // later sets move down.
        public static List<byte> Exclusions(IEnumerable<byte> precluding, int removed)
        {
            return (precluding ?? Enumerable.Empty<byte>())
                .Select(i => After(i, removed))
                .Where(i => i >= 0)
                .Select(i => (byte)i)
                .ToList();
        }

        // A per-set list (a loadout's weapons) without the removed set's entry.
        // Shorter lists keep what they have.
        public static List<T> Without<T>(IReadOnlyList<T> list, int removed)
        {
            var result = new List<T>();
            if (list == null) return result;
            for (int i = 0; i < list.Count; i++)
            {
                if (i != removed) result.Add(list[i]);
            }
            return result;
        }
    }
}
