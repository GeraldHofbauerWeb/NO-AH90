using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Mirage;
using NOAH90.Core;
using UnityEngine;

namespace NOAH90.Game
{
    // Shows at every start that building the AH-90 leaves the game's own
    // aircraft and weapons alone. Everything the AH-90 is copied from or reads
    // values from (the UH-90, the Chicane, the added fuselage mounts, the
    // racks and missiles of the mod's own racks, the VL-49's turret and the
    // UH-90's rotary launcher) is written down before the build and compared
    // after it.
    internal static class VanillaCheck
    {
        private static readonly string[] AircraftKeys = { Ah90Spec.OriginalKey, Ah90Spec.EcmDonorKey };
        private static readonly string[] DetectorFields = { "visualRange", "magnification", "maxSpeed", "checkInterval" };

        internal static string Take()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (string key in AircraftKeys) Aircraft(sb, key);
                // Never the mod's own keys: before the build they do not exist yet.
                foreach (string key in WeaponTable.FuselageAdditions
                             .Concat(WeaponTable.SwappedMounts.SelectMany(s => new[] { s.RackKey, s.MissileKey, s.RoundValuesKey }))
                             .Append(ChinTurret.SourceKey).Append(ChinTurret.PictureFrom).Append(RotaryLauncher.SourceKey)
                             .Distinct())
                    Mount(sb, key);
                return sb.ToString();
            }
            catch (Exception e)
            {
                Plugin.Fail("vanilla check", e);
                return null;
            }
        }

        internal static void Verify(string before)
        {
            if (before == null) return;
            string after = Take();
            if (after == null) return;
            string[] was = Lines(before), now = Lines(after);
            if (before == after)
            {
                Plugin.Log.LogInfo($"Vanilla check passed: UH-90, SAH-46, the added weapon mounts, the VL-49 turret and the UH-90 rotary launcher are unchanged " +
                    $"after building the AH-90 ({was.Length} entries compared)");
                return;
            }
            foreach (string line in was.Except(now)) Plugin.Log.LogError("Vanilla check, before: " + line);
            foreach (string line in now.Except(was)) Plugin.Log.LogError("Vanilla check, after:  " + line);
            Plugin.Log.LogError("Vanilla check FAILED: building the AH-90 changed the game's own aircraft or weapons. Please report this.");
        }

        private static void Aircraft(StringBuilder sb, string key)
        {
            AircraftDefinition def = Builder.Aircraft(key);
            if (def == null)
            {
                sb.AppendLine(key + ": missing");
                return;
            }
            string k = key + " ";
            sb.AppendLine(k + $"definition {def.name} \"{def.unitName}\" code={def.code} value={F(def.value)} mass={F(def.mass)} " +
                $"index={((INetworkDefinition)def).LookupIndex}");
            sb.AppendLine(k + "description " + def.description);
            sb.AppendLine(k + $"mapIcon {(def.mapIcon != null ? def.mapIcon.name : "none")}");

            AircraftParameters p = def.aircraftParameters;
            if (p != null)
            {
                sb.AppendLine(k + $"parameters {p.name} \"{p.aircraftName}\" rank={p.rankRequired} standardLoadouts={p.StandardLoadouts?.Length}");
                if (p.loadouts != null)
                {
                    for (int i = 0; i < p.loadouts.Count; i++)
                        sb.AppendLine(k + $"loadout {i}: {Keys(p.loadouts[i].weapons)}");
                }
                if (p.StandardLoadouts != null)
                {
                    foreach (StandardLoadout s in p.StandardLoadouts)
                        sb.AppendLine(k + $"standard loadout {s.Name}: {Keys(s.loadout?.weapons)}");
                }
            }

            GameObject root = def.unitPrefab;
            if (root == null)
            {
                sb.AppendLine(k + "prefab missing");
                return;
            }
            NetworkIdentity identity = root.GetComponent<NetworkIdentity>();
            Aircraft aircraft = root.GetComponent<Aircraft>();
            sb.AppendLine(k + $"prefab {root.name} hash=0x{(identity != null ? identity.PrefabHash : 0):X8} " +
                $"definition={(aircraft != null && ((Unit)aircraft).definition != null ? ((Unit)aircraft).definition.jsonKey : "none")}");

            foreach (Countermeasure c in root.GetComponentsInChildren<Countermeasure>(true))
                sb.AppendLine(k + $"{c.GetType().Name} @ {Inspector.PathOf(root, c.transform)}: \"{c.displayName}\" ammo={c.ammo}" +
                    (c is RadarJammer ? ", " + Reflect.Describe(c, "capacitance", "powerUsage", "jammingIntensity") : ""));
            foreach (TargetDetector d in root.GetComponentsInChildren<TargetDetector>(true))
                sb.AppendLine(k + $"{d.GetType().Name} @ {Inspector.PathOf(root, d.transform)}: {Reflect.Describe(d, DetectorFields)}");
            foreach (PowerSupply s in root.GetComponentsInChildren<PowerSupply>(true))
                sb.AppendLine(k + $"PowerSupply @ {Inspector.PathOf(root, s.transform)}: {Reflect.Describe(s, "maxCharge", "maxPower")}");
            foreach (LaserDesignator l in root.GetComponentsInChildren<LaserDesignator>(true))
                sb.AppendLine(k + $"LaserDesignator @ {Inspector.PathOf(root, l.transform)}: {Reflect.Describe(l, "maxTargets", "range")}");
            foreach (UnitPart part in root.GetComponentsInChildren<UnitPart>(true))
                sb.AppendLine(k + $"part {Inspector.PathOf(root, part.transform)}: mass={F(part.mass)}");
            // Hiding the AH-90's door gun pylons must not hide anything on the Ibis.
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            sb.AppendLine(k + $"renderers: {renderers.Count(r => r.enabled)} of {renderers.Length} enabled, " +
                $"{renderers.Sum(r => r.sharedMaterials.Length)} materials");

            WeaponManager wm = root.GetComponentInChildren<WeaponManager>(true);
            if (wm != null && wm.hardpointSets != null)
            {
                foreach (HardpointSet set in wm.hardpointSets)
                    sb.AppendLine(k + $"set \"{set.name}\" ({set.hardpoints?.Count} hardpoints, excludes " +
                        $"[{string.Join(", ", set.precludingHardpointSets ?? new List<byte>())}], mirrored={set.SymmetryWithPrev}): {Keys(set.weaponOptions)}");
            }
        }

        private static void Mount(StringBuilder sb, string key)
        {
            if (!Encyclopedia.WeaponLookup.TryGetValue(key, out WeaponMount m) || m == null)
            {
                sb.AppendLine(key + ": missing");
                return;
            }
            sb.AppendLine($"{key}: {m.name} \"{m.mountName}\" ammo={m.ammo} mass={F(m.mass)} emptyMass={F(m.emptyMass)} " +
                $"RCS={F(m.RCS)} emptyRCS={F(m.emptyRCS)} drag={F(m.drag)} emptyDrag={F(m.emptyDrag)} " +
                $"info={(m.info != null ? m.info.weaponName : "none")} icon={(m.info != null && m.info.weaponIcon != null ? m.info.weaponIcon.name : "none")} " +
                $"prefab={(m.prefab != null ? m.prefab.name : "none")} " +
                $"gearSafety={m.GearSafety} groundSafety={m.GroundSafety}");
            // The UH-90's launcher, copied and mirrored for the AH-90's.
            MountedMissile[] missiles = m.prefab != null ? m.prefab.GetComponentsInChildren<MountedMissile>(true) : new MountedMissile[0];
            if (missiles.Length > 0)
                sb.AppendLine($"{key} missiles: " + string.Join("; ", missiles.Select(x => $"{x.transform.localPosition.ToString("F3")} " +
                    $"{Reflect.Describe(x, "railDirection", "railLength", "priority")} doors={Reflect.Get<BayDoor[]>(x, "bayDoors")?.Length}")));
            BayDoor[] doors = m.prefab != null ? m.prefab.GetComponentsInChildren<BayDoor>(true) : new BayDoor[0];
            if (doors.Length > 0)
                sb.AppendLine($"{key} hatches: " + string.Join("; ", doors.Select(d => $"{d.name} {d.transform.localPosition.ToString("F3")} " +
                    $"{Reflect.Describe(d, "hingeAngle")}")) + $", renderers {m.prefab.GetComponentsInChildren<Renderer>(true).Length}, " +
                    $"children {m.prefab.GetComponentsInChildren<Transform>(true).Length}");
            Turret turret = m.prefab != null ? m.prefab.GetComponentInChildren<Turret>(true) : null;
            if (turret != null)
            {
                FiringCone[] cones = Reflect.Get<FiringCone[]>(turret, "firingCones") ?? new FiringCone[0];
                sb.AppendLine($"{key} turret: {Reflect.Describe(turret, "traverseRange", "minElevation", "maxElevation", "manual")} " +
                    $"cones=[{string.Join("; ", cones.Select(c => Reflect.Describe(c, "coneAngle", "exclusion") + " " + Reflect.Get<Transform>(c, "transform")?.localEulerAngles.ToString("F1")))}] " +
                    $"components={string.Join(",", m.prefab.GetComponentsInChildren<MonoBehaviour>(true).Select(b => b.GetType().Name))}");
            }
        }

        private static string Keys(IEnumerable<WeaponMount> mounts)
        {
            return mounts == null ? "none" : string.Join(", ", mounts.Select(m => m == null ? "-" : m.jsonKey));
        }

        private static string F(float value) => Reflect.Format(value);

        private static string[] Lines(string text) =>
            text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
