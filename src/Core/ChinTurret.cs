using System.Collections.Generic;
using System.Linq;

namespace NOAH90.Core
{
    // Where the chin turret sits: centre on the centre line in the
    // helicopter's own space (metres; y up, z forward), the hull's underside
    // there, how deep the turret is set into the hull, and the lowest point of
    // the cockpit interior above the turret's footprint.
    public sealed class TurretPlacement
    {
        public string Name;
        public float Z;
        public float HullUndersideY;
        public float Recess;
        public float CockpitInteriorLowY;
        // How far the turret top may reach into the small cockpit part above
        // it (0 = not at all); only where Seb accepted it after seeing it.
        public float AcceptedCockpitPartCut;

        public float MountY => HullUndersideY + Recess;
        public float TurretBottomY => MountY - ChinTurret.TurretDepth;
        public float GroundClearance => TurretBottomY - ChinTurret.NoseWheelBottomY;
        public float FrontEdgeZ => Z + ChinTurret.TurretRadius;
        public float RearEdgeZ => Z - ChinTurret.TurretRadius;
        public float GapToNoseWheel => RearEdgeZ - ChinTurret.NoseWheelFrontZ;
    }

    // The AH-90's chin turret (Seb, 2026-12-06; named like the Chicane's): a
    // hardpoint set the Ibis does not have, carrying the VL-49's 12.7 mm
    // rotary turret. The turret is a complete mount (model, turret logic,
    // gun); the hardpoint is only an empty point, as the VL-49's floor hatch
    // mount is. The Ibis's model stays unchanged.
    public static class ChinTurret
    {
        public const string SetName = "Chin Turret";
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
        // Twice the VL-49's 1000 rounds, and the plain weapon name in the menu
        // instead of the game's "(1000 rounds)" (Seb, 2026-12-07).
        public const int Rounds = 2000;
        public const string MountName = "12.7mm Rotary Machine Gun";
        // The loadout menu (0.11.1) and the HUD in flight (0.11.2) show the
        // picture of the Chicane's chin gun ("30mm HE x750",
        // weaponIcon_gatlingGun) instead of the VL-49's 12.7 mm one (Seb,
        // 2026-12-07). Only the picture: the weapon data is the VL-49's.
        public const string PictureFrom = "turret_30mmHE_750";
        // WeaponInfo.massPerRound of the 12.7 mm rotary gun and the mount's
        // empty mass (game files, 0.34.6).
        public const float MassPerRound = 0.12f;
        public const float EmptyMass = 90f;
        public static float LoadedMass => EmptyMass + MassPerRound * Rounds;

        // The copy cannot hit the helicopter (0.4.0): it turns at most this far
        // to either side of straight ahead (the VL-49's turns all the way
        // round), and a cone of this half-angle around straight back is closed
        // to aiming and to choosing targets. 90/90 until 0.11.x; 0.12.0 (Seb,
        // 2026-12-07): 10 degrees further back on both sides. Checked against
        // the hull meshes: the barrel stays at least 5 cm off the hull, the
        // bullet path at least 34 cm off the helicopter.
        public const float TraverseLimit = 100f;
        public const float RearExclusionAngle = 80f;

        // How far up it aims. The VL-49's limit is its firing cone, not its
        // maxElevation of 10: a cone of 90 degrees around an axis tilted 5
        // degrees forward from straight down (game files, 0.34.6), so +5 ahead,
        // 0 at the sides. 0.12.0 (Seb): the axis tilts 10 degrees further
        // forward, so +15 ahead, tapering to 0 at the sides; maxElevation
        // rises to 15 so the cone is the limit everywhere.
        public const float VanillaConeAngle = 90f;
        public const float VanillaConeTilt = 5f;
        public const float ConeTiltIncrease = 10f;
        public static float ConeTilt => VanillaConeTilt + ConeTiltIncrease;
        public const float VanillaMaxElevation = 10f;
        public const float MaxElevation = 15f;

        // The highest elevation the cone allows at this angle off the nose
        // (degrees): with a 90-degree cone around an axis tilted t forward from
        // straight down, tan(elevation) = tan(t) * cos(azimuth).
        public static float UpwardLimit(float azimuth, float tilt)
        {
            double t = tilt * System.Math.PI / 180.0, a = azimuth * System.Math.PI / 180.0;
            float limit = (float)(System.Math.Atan(System.Math.Tan(t) * System.Math.Cos(a)) * 180.0 / System.Math.PI);
            return System.Math.Min(limit, MaxElevation);
        }

        public static float UpwardLimit(float azimuth) => UpwardLimit(azimuth, ConeTilt);
        // It aims 10 degrees less far down than the VL-49's (Seb, 2026-12-07,
        // 0.11.0): minElevation -45 there (game files, 0.34.6), -35 here.
        // Turret.AimTurret clamps the aim at it; target choice only looks at
        // the firing cones, so the AI gunner may still pick a target further
        // below and holds at the limit until it comes into reach.
        public const float VanillaMinElevation = -45f;
        public const float DepressionReduction = 10f;
        public static float MinElevation => VanillaMinElevation + DepressionReduction;
        // With the gear down it behaves as the VL-49's: no safety, no stowing
        // (0.4.0 tried both; Seb, 2026-12-07: back to vanilla).

        // The Ibis part the hardpoint belongs to; if it is shot off, the
        // turret goes with it.
        public const string PartName = "nose";

        // Geometry read from the game files (0.34.6).
        public const float NoseGearZ = 4.012f;          // nose gear pivot
        public const float NoseWheelFrontZ = 4.44f;     // front of the extended nose wheel
        // The nose wheel folds forward (-90 deg) while its hinge moves 0.5 m back,
        // so the retracted wheel ends about here; the gear well opening ends
        // where the bulge's underside starts.
        public const float RetractedWheelFrontZ = 4.46f;
        public const float GearWellLipZ = 4.759f;
        public const float NoseWheelBottomY = -2.777f;  // where the wheel meets the ground
        public const float TurretDepth = 0.647f;        // turret body below its mount point
        public const float TurretRadius = 0.203f;
        // The bulge under the cockpit ends in a forward-facing sensor face that
        // starts at this z (hull underside -2.155 there, rising to -1.923).
        public const float SensorFaceZ = 5.60f;
        // A small part inside the cockpit reaches down to y -2.024 between
        // z 5.145 and 5.194 (on the centre line); the turret must stay in
        // front of it, behind it or below it.
        public const float CockpitPartRearZ = 5.145f;
        public const float CockpitPartFrontZ = 5.194f;
        public const float CockpitPartLowY = -2.024f;

        // 0.8.0 (Seb, 2026-12-07): 0.7.0 still clipped slightly, so 10 cm back
        // and 5 cm up; 0.9.0: still slight clipping, another 5 cm up; 0.9.1:
        // 3 cm down again (Seb's fine-tuning). The top
        // now encloses the small cockpit part (a ring about 5 cm across at
        // y -2.0, below the cabin floor at about -1.5, so hardly visible);
        // the top stays about 0.4 m below that floor. Ground clearance about
        // 0.16 m; rear edge 18 cm ahead of the gear well's lip.
        public static readonly TurretPlacement Tuned = new TurretPlacement
        {
            Name = "tuned (0.9.1)", Z = 5.14f, HullUndersideY = -2.29f, Recess = 0.324f, CockpitInteriorLowY = -1.545f,
            AcceptedCockpitPartCut = 0.058f,
        };

        // 0.7.0 (Seb, 2026-12-07): 0.6.0's spot kept the sensor clear, but the
        // turret clipped into the opening nose gear hatch; 30 cm forward and
        // 18 cm down. The small cockpit part now lies above the footprint, so
        // the top stays 1 cm below it; ground clearance about 0.09 m (Seb
        // accepted it). Rear edge 28 cm ahead of the gear well's lip.
        public static readonly TurretPlacement UnderCockpitPart = new TurretPlacement
        {
            Name = "under the cockpit part", Z = 5.24f, HullUndersideY = -2.274f, Recess = 0.238f, CockpitInteriorLowY = -1.545f,
        };

        // 0.6.0 (Seb, 2026-12-07: the sensor was still blocked at z 5.40):
        // 46 cm further back than 0.4.0, under the rear of the bulge, between
        // the small cockpit part (front edge 2 mm short of it) and the nose
        // gear well (rear edge 2 cm past its lip, about 0.3 m ahead of the
        // nose wheel extended or retracted). The cockpit floor is high here,
        // so it sits 0.45 m deep like the VL-49's, with more ground clearance.
        public static readonly TurretPlacement AheadOfGearWell = new TurretPlacement
        {
            Name = "ahead of the nose gear well", Z = 4.94f, HullUndersideY = -2.306f, Recess = 0.45f, CockpitInteriorLowY = -1.775f,
        };

        // 0.4.0's position, kept for a possible revert (Seb, 2026-12-07): in
        // front of the cockpit part, across the sensor face; 0.25 m into the
        // hull, as deep as the hull under the footwell is thick.
        public static readonly TurretPlacement Alternate = new TurretPlacement
        {
            Name = "alternate (0.4.0)", Z = 5.60f, HullUndersideY = -2.192f, Recess = 0.25f, CockpitInteriorLowY = -1.923f,
        };

        // The one the builder uses; the others are kept for a quick switch.
        public static TurretPlacement Placement => Tuned;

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
