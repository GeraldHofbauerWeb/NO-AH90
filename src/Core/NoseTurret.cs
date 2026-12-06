using System.Collections.Generic;
using System.Linq;

namespace NOAH90.Core
{
    // The AH-90's own turret position under the nose (Seb, 2026-12-06): a
    // hardpoint set the Ibis does not have, carrying the VL-49's 12.7 mm
    // rotary turret. The turret is a complete mount (model, turret logic,
    // gun); the hardpoint is only an empty point, as the VL-49's floor hatch
    // mount is. The Ibis's model stays unchanged.
    public static class NoseTurret
    {
        public const string SetName = "Nose Turret";
        // First in the loadout menu, where most aircraft have their gun (0.4.0).
        public const int SetPosition = 0;

        // The VL-49 Tarantula's "Floor Turret Mount" option.
        public const string SourceKey = "12.7mmRotaryTurret";
        // The AH-90's copy: as the VL-49's, but with the radar signature of the
        // Ibis's 12.7 mm door gun (Seb, 2026-12-06). Mass, ammunition and drag
        // stay as on the VL-49.
        public const string Key = "AH90_12.7mmRotaryTurret";
        public const float Rcs = 0.05f;
        // Preselected in the hangar (Seb, 2026-12-06).
        public const bool FittedByDefault = true;

        // The copy cannot hit the helicopter (0.4.0): it turns at most this far
        // to either side of straight ahead (the VL-49's turns all the way
        // round), and a cone of this half-angle around straight back is closed
        // to aiming and to choosing targets. Every part of the helicopter lies
        // behind the turret or above it.
        public const float TraverseLimit = 90f;
        public const float RearExclusionAngle = 90f;
        // Safe while the gear is not fully retracted (the game's
        // WeaponMount.GearSafety; off on the VL-49's), and turned to straight
        // ahead from the moment the gear starts to extend.
        public const bool GearSafety = true;

        // The Ibis part the hardpoint belongs to; if it is shot off, the
        // turret goes with it.
        public const string PartName = "nose";

        // Geometry in the helicopter's own space (metres; y up, z forward),
        // read from the game files (0.34.6).
        public const float NoseGearZ = 4.012f;          // nose gear pivot
        public const float NoseWheelFrontZ = 4.44f;     // front of the extended nose wheel
        public const float NoseWheelBottomY = -2.777f;  // where the wheel meets the ground
        public const float TurretDepth = 0.647f;        // turret body below its mount point
        public const float TurretRadius = 0.203f;
        // 30 cm further back than in 0.3.0 (Seb, 2026-12-06), under the front
        // of the cockpit floor. Hull underside and the cockpit's footwell floor
        // there, on the centre line.
        public const float Z = 5.6f;
        public const float HullUndersideY = -2.192f;
        public const float CockpitFloorY = -1.923f;
        // Set into the hull like the VL-49's turret in its floor hatch, but
        // only as deep as the hull is thick there, so nothing shows in the
        // cockpit (Seb, 2026-12-06: 0.25 m, accepting less ground clearance).
        public const float Recess = 0.25f;

        public static float MountY => HullUndersideY + Recess;
        public static float TurretBottomY => MountY - TurretDepth;
        public static float GroundClearance => TurretBottomY - NoseWheelBottomY;
        public static float AheadOfNoseGear => Z - NoseGearZ;
        public static float GapToNoseWheel => Z - TurretRadius - NoseWheelFrontZ;

        // A per-set list (a loadout) with an entry for a set inserted at
        // `index`: missing entries are filled with the default first, so every
        // other entry keeps its set.
        public static List<T> Inserted<T>(IReadOnlyList<T> list, int setsBefore, int index, T entry)
        {
            var result = new List<T>();
            for (int i = 0; i < setsBefore; i++)
                result.Add(list != null && i < list.Count ? list[i] : default);
            result.Insert(index, entry);
            return result;
        }

        // A set's exclusion list after a set is inserted at `index`.
        public static List<byte> ExclusionsAfterInsert(IEnumerable<byte> precluding, int index)
        {
            return (precluding ?? Enumerable.Empty<byte>()).Select(i => (byte)(i >= index ? i + 1 : i)).ToList();
        }
    }
}
