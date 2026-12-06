using System.Collections.Generic;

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
        // The VL-49 Tarantula's "Floor Turret Mount" option.
        public const string SourceKey = "12.7mmRotaryTurret";
        // The AH-90's copy: as the VL-49's, but with the radar signature of the
        // Ibis's 12.7 mm door gun (Seb, 2026-12-06). Mass, ammunition and drag
        // stay as on the VL-49.
        public const string Key = "AH90_12.7mmRotaryTurret";
        public const float Rcs = 0.05f;
        // Preselected in the hangar (Seb, 2026-12-06).
        public const bool FittedByDefault = true;

        // The Ibis part the hardpoint belongs to; if it is shot off, the
        // turret goes with it.
        public const string PartName = "nose";

        // Geometry in the helicopter's own space (metres; y up, z forward),
        // read from the game files (0.34.6).
        public const float NoseGearZ = 4.012f;          // nose gear pivot
        public const float NoseWheelBottomY = -2.777f;  // where the wheel meets the ground
        public const float TurretDepth = 0.647f;        // turret body below its mount point
        // The hull's underside at the turret, on the centre line. The cockpit
        // and its floor end at z = 5.8; from there the nose rises.
        public const float Z = 5.9f;
        public const float HullUndersideY = -1.877f;
        // Like the VL-49's turret in its floor hatch, the top sits inside the
        // hull, so the turret does not hang lower than the nose wheel.
        public const float Recess = 0.35f;

        public static float MountY => HullUndersideY + Recess;
        public static float TurretBottomY => MountY - TurretDepth;
        public static float GroundClearance => TurretBottomY - NoseWheelBottomY;
        public static float AheadOfNoseGear => Z - NoseGearZ;

        // A per-set list (a loadout) with one more entry for a set appended at
        // the end: missing entries before it are filled with the default.
        public static List<T> Appended<T>(IReadOnlyList<T> list, int setsBefore, T entry)
        {
            var result = new List<T>();
            for (int i = 0; i < setsBefore; i++)
                result.Add(list != null && i < list.Count ? list[i] : default);
            result.Add(entry);
            return result;
        }
    }
}
