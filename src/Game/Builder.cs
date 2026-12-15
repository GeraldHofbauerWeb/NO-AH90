using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Mirage;
using NOAH90.Core;
using NuclearOption.SavedMission;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOAH90.Game
{
    internal sealed class BuildResult
    {
        public AircraftDefinition Aircraft;
        public readonly List<WeaponMount> Mounts = new List<WeaponMount>();
        // For each mount the mod made: the game's mounts whose mission
        // restriction also restricts it.
        public readonly Dictionary<string, string[]> RestrictedWith = new Dictionary<string, string[]>();
    }

    // Makes the AH-90 from the loaded UH-90 Ibis: a copy of its prefab,
    // definition and parameters, changed as Ah90Spec, WeaponTable and
    // ChinTurret say. The Ibis itself is never touched. Same pattern as the
    // EA-12 (NO-RevokerECR).
    internal static class Builder
    {
        private static GameObject storage;

        internal static BuildResult Build()
        {
            AircraftDefinition original = Aircraft(Ah90Spec.OriginalKey)
                ?? throw new InvalidOperationException($"UH-90 ({Ah90Spec.OriginalKey}) is not in the encyclopedia");
            if (Encyclopedia.Lookup.ContainsKey(Ah90Spec.JsonKey))
                throw new InvalidOperationException($"the key {Ah90Spec.JsonKey} is already taken (another mod?)");
            if (Resources.FindObjectsOfTypeAll<NetworkIdentity>().Any(n => n.PrefabHash == Ah90Spec.PrefabHash))
                throw new InvalidOperationException($"prefab hash 0x{Ah90Spec.PrefabHash:X8} is already taken (another mod?)");

            var result = new BuildResult();
            try
            {
                // An inactive parent keeps Awake from running on the template:
                // some Awake methods write into serialized state (countermeasure
                // stations, the capacitor), which every spawned copy would then
                // inherit.
                storage = new GameObject("NOAH90_Storage");
                storage.SetActive(false);
                Object.DontDestroyOnLoad(storage);

                WeaponMount turret = TurretMount();
                if (turret != null)
                {
                    result.Mounts.Add(turret);
                    result.RestrictedWith[turret.jsonKey] = new[] { ChinTurret.SourceKey };
                }
                WeaponMount launcher = LauncherMount(original.unitPrefab);
                if (launcher != null)
                {
                    result.Mounts.Add(launcher);
                    result.RestrictedWith[launcher.jsonKey] = new[] { RotaryLauncher.SourceKey };
                }
                // After the turret and the launcher, so their network indices
                // stay where they were.
                foreach (SwappedMount spec in WeaponTable.SwappedMounts)
                {
                    WeaponMount m = Swapped(spec);
                    if (m == null) continue;
                    result.Mounts.Add(m);
                    result.RestrictedWith[m.jsonKey] = SwappedMountBuilder.SameMissile(m.info);
                }

                GameObject prefab = Object.Instantiate(original.unitPrefab, storage.transform, false);
                prefab.name = Ah90Spec.JsonKey;

                AircraftDefinition def = Object.Instantiate(original);
                def.name = Ah90Spec.JsonKey;
                def.jsonKey = Ah90Spec.JsonKey;
                def.unitName = Ah90Spec.FullName;
                def.code = Ah90Spec.ShortName;
                def.description = Ah90Spec.Description;
                def.value = Ah90Spec.PriceMillions;
                def.unitPrefab = prefab;
                // A ScriptableObject reference: without its own copy, changing
                // rank or loadouts would change the Ibis too.
                def.aircraftParameters = Object.Instantiate(original.aircraftParameters);
                def.aircraftParameters.name = Ah90Spec.JsonKey + "_Parameters";
                def.aircraftParameters.aircraftName = Ah90Spec.ShortName;
                def.aircraftParameters.rankRequired = Ah90Spec.Rank;

                Aircraft aircraft = prefab.GetComponent<Aircraft>();
                ((Unit)aircraft).definition = def;
                NetworkIdentity identity = prefab.GetComponent<NetworkIdentity>();
                identity.PrefabHash = Ah90Spec.PrefabHash;

                Step("flares", () => Flares(prefab));
                // Before the capacitor: its total counts the ECM's 100 kJ.
                Step("ECM", () => Ecm(prefab, aircraft));
                Step("empty weight", () => Mass(prefab));
                Step("optical sensor", () => Sensor(prefab));
                Step("gunner seats", () => GunnerSeats(prefab));
                Step("icon", () => IconPainter.Paint(def));
                Step("capacitor", () => Capacitor(prefab));
                Step("laser designator", () => Laser(prefab));
                Step("weapons", () => Weapons(prefab, def, result.Mounts));
                // Between the two: set positions as the weapons step left them.
                if (launcher != null) Step("weapon bay", () => RotaryLauncherBuilder.MissionBay(prefab, def, launcher));
                // After the weapons step: the set goes after the remaining ones.
                if (turret != null) Step("chin turret", () => AddChinTurret(prefab, def, turret));

                identity.ClearNetworkBehaviourCache();
                def.CacheMass();
                Check(original, def);
                result.Aircraft = def;
                return result;
            }
            catch
            {
                if (storage != null) Object.Destroy(storage);
                foreach (WeaponMount m in result.Mounts) Object.Destroy(m);
                throw;
            }
        }

        // The AH-90's copy of the VL-49's 12.7 mm rotary turret mount, with its
        // own radar signature. The prefab (model, turret, gun) is shared and
        // stays untouched.
        private static WeaponMount TurretMount()
        {
            if (!Encyclopedia.WeaponLookup.TryGetValue(ChinTurret.SourceKey, out WeaponMount source) || source == null)
            {
                Plugin.Log.LogWarning($"AH-90 chin turret: {ChinTurret.SourceKey} not found, no chin turret");
                return null;
            }
            if (Encyclopedia.WeaponLookup.ContainsKey(ChinTurret.Key))
            {
                Plugin.Log.LogWarning($"AH-90 chin turret: {ChinTurret.Key} already exists (another mod?), no chin turret");
                return null;
            }
            if (source.prefab == null || source.prefab.GetComponentInChildren<Turret>(true) == null)
            {
                Plugin.Log.LogWarning($"AH-90 chin turret: {ChinTurret.SourceKey} has no turret (game update?), no chin turret");
                return null;
            }

            // The AH-90's own copy of the turret prefab, so the VL-49's keeps
            // turning all the way round. It lives in the inactive storage;
            // hardpoints instantiate it like any mount prefab.
            GameObject prefab = Object.Instantiate(source.prefab, storage.transform, false);
            prefab.name = ChinTurret.Key;
            Turret turret = prefab.GetComponentInChildren<Turret>(true);
            Reflect.Set(turret, "traverseRange", ChinTurret.TraverseLimit);
            // 10 degrees less far down than the VL-49's (0.11.0).
            float vanillaMin = Reflect.Get<float>(turret, "minElevation");
            if (Mathf.Abs(vanillaMin - ChinTurret.VanillaMinElevation) > 0.01f)
                Plugin.Log.LogWarning($"AH-90 chin turret: the VL-49's turret aims down to {Reflect.Format(vanillaMin)} deg, " +
                    $"0.34.6 had {Reflect.Format(ChinTurret.VanillaMinElevation)} (game update?)");
            Reflect.Set(turret, "minElevation", vanillaMin + ChinTurret.DepressionReduction);
            // A closed cone around straight back: Turret.AssessTargetPriority
            // skips targets in it and the aim is held at its edge. On the fixed
            // root, next to the game's own cone, not on the turning part.
            var rear = new GameObject("firingConeRearExclusion");
            rear.transform.SetParent(prefab.transform, false);
            rear.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var cone = new FiringCone();
            Reflect.Set(cone, "transform", rear.transform);
            Reflect.Set(cone, "coneAngle", ChinTurret.RearExclusionAngle);
            Reflect.Set(cone, "exclusion", true);
            FiringCone[] cones = Reflect.Get<FiringCone[]>(turret, "firingCones") ?? new FiringCone[0];
            string upward = TiltUpwardCone(turret, cones);
            Reflect.Set(turret, "firingCones", cones.Append(cone).ToArray());
            // The gun's full load is magazineCapacity x (1 + magazines), and
            // the mount and every rearm take it from there (Gun.GetFullAmmo).
            // One belt of 2000 like the VL-49's one of 1000, no reload pause.
            Gun gun = prefab.GetComponentInChildren<Gun>(true)
                ?? throw new InvalidOperationException($"{ChinTurret.SourceKey} has no gun");
            Reflect.Set(gun, "magazineCapacity", ChinTurret.Rounds);
            Reflect.Set(gun, "magazines", 0);

            WeaponMount mount = Object.Instantiate(source);
            mount.name = ChinTurret.Key;
            mount.jsonKey = ChinTurret.Key;
            mount.prefab = prefab;
            mount.RCS = ChinTurret.Rcs;
            mount.emptyRCS = ChinTurret.Rcs;
            mount.ammo = ChinTurret.Rounds;
            mount.mountName = ChinTurret.MountName;
            // What the gun really adds in flight: the empty mount plus every
            // round (Hardpoint.SpawnMount, Gun.AttachToHardpoint). The VL-49's
            // mount lists 300 kg, but puts 90 + 1000 x 0.12 = 210 kg on.
            mount.mass = mount.emptyMass + mount.info.massPerRound * ChinTurret.Rounds;
            string picture = Picture(mount, source, gun);
            Plugin.Log.LogInfo($"AH-90 chin turret mount {mount.jsonKey} \"{mount.mountName}\" (VL-49: \"{source.mountName}\"): {picture}, " +
                $"ammo={mount.ammo} (VL-49: {source.ammo}), {Reflect.Describe(gun, "magazineCapacity", "magazines")}, mass={Reflect.Format(mount.mass)} " +
                $"emptyMass={Reflect.Format(mount.emptyMass)} RCS={Reflect.Format(mount.RCS)} (VL-49: {Reflect.Format(source.RCS)}) " +
                $"drag={Reflect.Format(mount.drag)} emptyDrag={Reflect.Format(mount.emptyDrag)} gearSafety={mount.GearSafety} (VL-49: {source.GearSafety}), " +
                Reflect.Describe(turret, "traverseRange", "minElevation", "maxElevation") + $" (VL-49: minElevation={Reflect.Format(vanillaMin)}), firing cones {cones.Length} + rear exclusion " +
                $"{Reflect.Format(ChinTurret.RearExclusionAngle)} deg; {upward}");
            return mount;
        }

        // How far up the turret aims is set by the VL-49's firing cone around
        // an axis just forward of straight down (Turret.AimTurret clamps the
        // aim into it, AssessTargetPriority skips targets outside it). Tilting
        // the axis forward raises the limit ahead and leaves the sides alone;
        // maxElevation rises with it so the cone stays the limit. Only the
        // AH-90's prefab copy is changed.
        private static string TiltUpwardCone(Turret turret, FiringCone[] cones)
        {
            FiringCone[] open = cones.Where(c => !Reflect.Get<bool>(c, "exclusion")).ToArray();
            if (open.Length != 1)
                return $"upward limit unchanged ({open.Length} open cones, 0.34.6 had 1; game update?)";
            Transform axis = Reflect.Get<Transform>(open[0], "transform");
            float angle = Reflect.Get<float>(open[0], "coneAngle");
            float tilt = 90f - axis.localEulerAngles.x;
            if (Mathf.Abs(angle - ChinTurret.VanillaConeAngle) > 0.01f || Mathf.Abs(tilt - ChinTurret.VanillaConeTilt) > 0.1f)
                return $"upward limit unchanged (cone {Reflect.Format(angle)} deg tilted {Reflect.Format(tilt)}, 0.34.6 had " +
                    $"{Reflect.Format(ChinTurret.VanillaConeAngle)} and {Reflect.Format(ChinTurret.VanillaConeTilt)}; game update?)";
            Vector3 e = axis.localEulerAngles;
            axis.localEulerAngles = new Vector3(90f - ChinTurret.ConeTilt, e.y, e.z);
            float vanillaMax = Reflect.Get<float>(turret, "maxElevation");
            Reflect.Set(turret, "maxElevation", ChinTurret.MaxElevation);
            return $"upward cone tilted {Reflect.Format(tilt)} -> {Reflect.Format(ChinTurret.ConeTilt)} deg, maxElevation {Reflect.Format(vanillaMax)} -> " +
                $"{Reflect.Format(ChinTurret.MaxElevation)}, up limit " + string.Join(", ", new[] { 0f, 30f, 60f, 90f, ChinTurret.TraverseLimit }
                    .Select(a => $"{Reflect.Format(a)}: {ChinTurret.UpwardLimit(a, tilt).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}" +
                        $"->{ChinTurret.UpwardLimit(a).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}"));
        }

        // The loadout menu shows the picture of the mount's WeaponInfo
        // (LoadoutSelector.ShowMountInfo), the HUD in flight that of the weapon
        // station, which is the gun's (WeaponStation.RegisterWeapon). Mount and
        // gun share one copy of the VL-49's WeaponInfo with the Chicane chin
        // gun's picture; every value is the VL-49's. The game matches bullets
        // to stations by WeaponInfo (Unit.RegisterHit), and bullets take the
        // gun's (BulletSim), so the copy stays consistent on every machine.
        private static string Picture(WeaponMount mount, WeaponMount source, Gun gun)
        {
            if (!Encyclopedia.WeaponLookup.TryGetValue(ChinTurret.PictureFrom, out WeaponMount from) || from == null
                || from.info == null || from.info.weaponIcon == null)
                return $"picture unchanged ({ChinTurret.PictureFrom} not found)";
            if (gun.info != source.info)
                return $"picture unchanged (the gun's WeaponInfo is not the mount's, game update?)";
            WeaponInfo shown = Object.Instantiate(source.info);
            shown.name = ChinTurret.Key + "_Info";
            shown.weaponIcon = from.info.weaponIcon;
            mount.info = shown;
            gun.info = shown;
            return $"menu and HUD picture {shown.weaponIcon.name} from {from.jsonKey} \"{from.mountName}\" " +
                $"(VL-49: {(source.info.weaponIcon != null ? source.info.weaponIcon.name : "none")})";
        }

        // The 24-round launcher. A failure leaves it out and logs why; the
        // rest of the helicopter is still built.
        private static WeaponMount LauncherMount(GameObject ibis)
        {
            try
            {
                return RotaryLauncherBuilder.Mount(storage.transform, ibis);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"AH-90 rotary launcher: {e.Message} (no 24-round launcher)");
                return null;
            }
        }

        // One of the mod's own racks. A failure leaves it out and logs why;
        // the rest of the helicopter is still built.
        private static WeaponMount Swapped(SwappedMount spec)
        {
            try
            {
                return SwappedMountBuilder.Mount(storage.transform, spec);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"AH-90 mount {spec.Key}: {e.Message} (not created)");
                return null;
            }
        }

        // A hardpoint set the Ibis does not have: one empty point under the
        // nose, like the VL-49's floor hatch mount, offering the turret. The
        // mount brings its model and logic; on spawn the game hooks the turret
        // into the helicopter's weapons and its optical sensor (EOTS), so the
        // AI gunner engages targets as on the VL-49.
        private static void AddChinTurret(GameObject prefab, AircraftDefinition def, WeaponMount turret)
        {
            WeaponManager manager = prefab.GetComponentInChildren<WeaponManager>(true)
                ?? throw new InvalidOperationException("the UH-90 has no weapon manager");
            if (manager.hardpointSets.Any(s => s.name == ChinTurret.SetName))
                throw new InvalidOperationException($"the UH-90 already has a set named \"{ChinTurret.SetName}\" (game update?)");
            UnitPart part = prefab.GetComponentsInChildren<UnitPart>(true).FirstOrDefault(p => p.name == ChinTurret.PartName)
                ?? throw new InvalidOperationException($"the UH-90 has no part named \"{ChinTurret.PartName}\"");

            var point = new GameObject("hardpoint_turret_chin");
            point.transform.SetParent(part.transform, false);
            point.transform.position = prefab.transform.TransformPoint(new Vector3(0f, ChinTurret.Placement.MountY, ChinTurret.Placement.Z));
            point.transform.rotation = prefab.transform.rotation;

            var hardpoint = new Hardpoint
            {
                transform = point.transform,
                part = part,
                bayDoors = new BayDoor[0],
                doorOpenDuration = 0f,
                Pylon = null,
                Plug = null,
                BuiltInWeapons = new Weapon[0],
                BuiltInTurrets = new Turret[0],
                // No entry in the HUD's pylon display, like the slingload hook.
                HardpointIndex = -1,
            };
            // Hardpoint.ShowPylon walks this list; no pylon models here.
            Reflect.Set(hardpoint, "pylonOptions", Array.CreateInstance(AccessTools.Inner(typeof(Hardpoint), "HardpointPylon"), 0));

            var set = new HardpointSet
            {
                name = ChinTurret.SetName,
                precludingHardpointSets = new List<byte>(),
                SymmetryWithPrev = false,
                SymmetryName = "",
                weaponOptions = new List<WeaponMount> { null, turret },
                hardpoints = new List<Hardpoint> { hardpoint },
            };
            // First in the menu: every other set moves up by one, and so do the
            // exclusions that refer to them by position.
            int before = manager.hardpointSets.Length;
            int at = Math.Min(ChinTurret.SetPosition, before);
            foreach (HardpointSet other in manager.hardpointSets)
                other.precludingHardpointSets = ChinTurret.ExclusionsAfterInsert(other.precludingHardpointSets, at);
            var sets = manager.hardpointSets.ToList();
            sets.Insert(at, set);
            manager.hardpointSets = sets.ToArray();
            // The set after it may be mirrored from the one before it; a new
            // neighbour in front would break that pair.
            if (at + 1 < sets.Count && sets[at + 1].SymmetryWithPrev)
            {
                sets[at + 1].SymmetryWithPrev = false;
                Plugin.Log.LogWarning($"AH-90 chin turret: \"{sets[at + 1].name}\" was mirrored from the set before it, no longer");
            }

            // Every loadout gets an entry for the new set: the hangar default
            // and the AI loadouts carry the turret, the empty loadout does not.
            AircraftParameters p = def.aircraftParameters;
            WeaponMount preset = ChinTurret.FittedByDefault ? turret : null;
            if (p.loadouts != null)
            {
                for (int i = 0; i < p.loadouts.Count; i++)
                    p.loadouts[i].weapons = ChinTurret.Inserted(p.loadouts[i].weapons, before, at, i == 0 ? null : preset);
            }
            if (p.StandardLoadouts != null)
            {
                foreach (StandardLoadout standard in p.StandardLoadouts.Where(s => s.loadout != null))
                    standard.loadout.weapons = ChinTurret.Inserted(standard.loadout.weapons, before, at, preset);
            }
            Plugin.Log.LogInfo($"AH-90 chin turret: set \"{set.name}\" {at} of {sets.Count}, placement \"{ChinTurret.Placement.Name}\" at {Inspector.PathOf(prefab, point.transform)}, " +
                $"position {prefab.transform.InverseTransformPoint(point.transform.position).ToString("F3")} on part {part.name}, " +
                $"turret bottom y={Reflect.Format(ChinTurret.Placement.TurretBottomY)}, {Reflect.Format(ChinTurret.Placement.GroundClearance)} m above the nose wheel's ground line, " +
                $"{Reflect.Format(ChinTurret.Placement.GapToNoseWheel)} m ahead of the extended nose wheel");
        }

        // One change failing leaves that value as on the Ibis and is logged;
        // the rest of the helicopter is still built. Every machine does the
        // same, so a failure cannot make peers disagree.
        private static void Step(string what, Action change)
        {
            try
            {
                change();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"AH-90 {what}: {e.Message} (left as on the UH-90)");
            }
        }

        private static void Flares(GameObject prefab)
        {
            FlareEjector[] ejectors = prefab.GetComponentsInChildren<FlareEjector>(true);
            if (ejectors.Length == 0) throw new InvalidOperationException("the UH-90 has no flare ejector");
            int[] counts = FlareSplit.Split(Ah90Spec.Flares, ejectors.Select(e => e.ammo).ToArray());
            for (int i = 0; i < ejectors.Length; i++) ejectors[i].ammo = counts[i];
            Plugin.Log.LogInfo($"AH-90 flares: {string.Join(" + ", counts)} = {counts.Sum()}");
        }

        // The Chicane's self-protection jammer ("Radar ECM"), copied onto the
        // helicopter's root like on the Chicane. It is a plain component, not a
        // network one: in its Awake it registers with the countermeasures and
        // adds its capacitance to the capacitor.
        private static void Ecm(GameObject prefab, Aircraft aircraft)
        {
            if (prefab.GetComponentsInChildren<RadarJammer>(true).Length > 0)
            {
                Plugin.Log.LogWarning("AH-90 ECM: the UH-90 already has a jammer (game update?), none added");
                return;
            }
            RadarJammer donor = Prefab(Ah90Spec.EcmDonorKey).GetComponentsInChildren<RadarJammer>(true).FirstOrDefault()
                ?? throw new InvalidOperationException("the Chicane has no jammer");
            RadarJammer jammer = prefab.AddComponent<RadarJammer>();
            Reflect.CopySerialized(donor, jammer);
            // CopySerialized also copied the Chicane's own aircraft reference.
            jammer.aircraft = aircraft;
            Plugin.Log.LogInfo($"AH-90 ECM: \"{jammer.displayName}\" like the Chicane's, " +
                Reflect.Describe(jammer, "capacitance", "powerUsage", "jammingIntensity"));
        }

        // Flight physics and the empty weight in the encyclopedia and the
        // hangar all add up UnitPart.mass (as on the EA-12). The extra weight
        // goes on the root part, where the jammer sits, close to the centre of
        // gravity.
        private static void Mass(GameObject prefab)
        {
            UnitPart part = prefab.GetComponent<UnitPart>()
                ?? throw new InvalidOperationException("the UH-90 has no root part");
            float before = prefab.GetComponentsInChildren<UnitPart>(true).Sum(p => p.mass);
            part.mass += Ah90Spec.ExtraEmptyMassKg;
            if (Mathf.Abs(before - Ah90Spec.Uh90EmptyMassKg) > 0.5f)
                Plugin.Log.LogWarning($"AH-90 empty weight: the UH-90's parts weigh {Reflect.Format(before)} kg, 0.34.6 had " +
                    $"{Reflect.Format(Ah90Spec.Uh90EmptyMassKg)} (game update?)");
            Plugin.Log.LogInfo($"AH-90 empty weight: {Reflect.Format(before)} + {Reflect.Format(Ah90Spec.ExtraEmptyMassKg)} kg on the root part = " +
                $"{Reflect.Format(before + Ah90Spec.ExtraEmptyMassKg)} kg");
        }

        // The optical sensor on the root (an exact TargetDetector, not the
        // radar): a target is detected out to its visibility x magnification
        // (TargetDetector, Unit.LineOfSight), capped at its range.
        private static void Sensor(GameObject prefab)
        {
            TargetDetector[] optical = prefab.GetComponents<TargetDetector>().Where(d => d.GetType() == typeof(TargetDetector)).ToArray();
            if (optical.Length != 1) throw new InvalidOperationException($"the UH-90 has {optical.Length} optical sensors on its root, expected 1");
            float before = Reflect.Get<float>(optical[0], "magnification");
            if (Mathf.Abs(before - Ah90Spec.Uh90Magnification) > 0.01f)
                Plugin.Log.LogWarning($"AH-90 optical sensor: the UH-90's magnification is {Reflect.Format(before)}, 0.34.6 had " +
                    $"{Reflect.Format(Ah90Spec.Uh90Magnification)} (game update?)");
            Reflect.Set(optical[0], "magnification", Ah90Spec.Magnification);
            Plugin.Log.LogInfo($"AH-90 optical sensor: magnification {Reflect.Format(before)} -> {Reflect.Format(Ah90Spec.Magnification)}, " +
                Reflect.Describe(optical[0], "visualRange"));
        }

        // E5: the door gunner seats (two back to back, with their four posts)
        // are the last sub-mesh of the cabin section, under their own material.
        // A renderer draws no sub-mesh it has no material for, so the AH-90's
        // keeps the other three. Liveries and damage only use the first
        // material (UnitPart.SetLivery, damageMaterial).
        private static void GunnerSeats(GameObject prefab)
        {
            Transform cabin = prefab.transform.Find(Ah90Spec.CabinPath)
                ?? throw new InvalidOperationException($"the UH-90 has no {Ah90Spec.CabinPath}");
            MeshRenderer renderer = cabin.GetComponent<MeshRenderer>();
            MeshFilter filter = cabin.GetComponent<MeshFilter>();
            Material[] materials = renderer != null ? renderer.sharedMaterials : new Material[0];
            int subMeshes = filter != null && filter.sharedMesh != null ? filter.sharedMesh.subMeshCount : 0;
            if (materials.Length != Ah90Spec.CabinMaterials || subMeshes != Ah90Spec.CabinMaterials
                || materials[materials.Length - 1] == null || materials[materials.Length - 1].name != Ah90Spec.SeatMaterial)
                throw new InvalidOperationException($"{Ah90Spec.CabinPath} has {materials.Length} materials and {subMeshes} sub-meshes, last " +
                    $"\"{(materials.Length > 0 && materials[materials.Length - 1] != null ? materials[materials.Length - 1].name : "none")}\" " +
                    $"(0.34.6: {Ah90Spec.CabinMaterials}, last \"{Ah90Spec.SeatMaterial}\"; game update?)");
            renderer.sharedMaterials = materials.Take(materials.Length - 1).ToArray();
            Plugin.Log.LogInfo($"AH-90 gunner seats: {Ah90Spec.CabinPath} draws {renderer.sharedMaterials.Length} of {subMeshes} sub-meshes " +
                $"(without \"{Ah90Spec.SeatMaterial}\")");
        }

        // The HUD value is maxCharge plus what jammers add in their Awake. The
        // maximum power comes from the Chicane as well: the HUD's power bar is
        // drawn power over maxPower, and the Ibis's 20 is less than the ECM's
        // draw of 50.
        private static void Capacitor(GameObject prefab)
        {
            PowerSupply supply = prefab.GetComponentInChildren<PowerSupply>(true)
                ?? throw new InvalidOperationException("the UH-90 has no capacitor (PowerSupply)");
            PowerSupply donor = Prefab(Ah90Spec.EcmDonorKey).GetComponentInChildren<PowerSupply>(true)
                ?? throw new InvalidOperationException("the Chicane has no capacitor (PowerSupply)");
            float jammers = prefab.GetComponentsInChildren<RadarJammer>(true).Sum(j => Reflect.Get<float>(j, "capacitance"));
            Reflect.Set(supply, "maxCharge", Ah90Spec.CapacitorKJ - jammers);
            Reflect.Copy(donor, supply, "maxPower");
            Plugin.Log.LogInfo($"AH-90 capacitor: {Ah90Spec.CapacitorKJ - jammers} kJ + {jammers} kJ ECM = {Ah90Spec.CapacitorKJ} kJ, " +
                Reflect.Describe(supply, "maxPower"));
        }

        private static void Laser(GameObject prefab)
        {
            LaserDesignator laser = prefab.GetComponentInChildren<LaserDesignator>(true)
                ?? throw new InvalidOperationException("the UH-90 has no laser designator");
            Reflect.Set(laser, "maxTargets", Ah90Spec.LaserTargets);
            Plugin.Log.LogInfo("AH-90 laser designator: " + Reflect.Describe(laser, "maxTargets", "range"));
        }

        // `created` are the mod's own mounts: the encyclopedia gets them only
        // after the build (Registry), so they are looked up here first.
        private static void Weapons(GameObject prefab, AircraftDefinition def, List<WeaponMount> created)
        {
            WeaponManager manager = prefab.GetComponentInChildren<WeaponManager>(true)
                ?? throw new InvalidOperationException("the UH-90 has no weapon manager");
            AircraftParameters p = def.aircraftParameters;
            var own = created.ToDictionary(m => m.jsonKey);

            // First, so every position below is final.
            foreach (string name in WeaponTable.RemovedSets) RemoveSet(manager, p, name);

            // Set position and its place in FuselageSets (and FuselageDefaults).
            var fuselage = new List<(int Index, int Side)>();
            for (int side = 0; side < WeaponTable.FuselageSets.Length; side++)
            {
                string name = WeaponTable.FuselageSets[side];
                int index = Array.FindIndex(manager.hardpointSets, h => h.name == name);
                if (index < 0)
                {
                    Plugin.Log.LogWarning($"AH-90 weapons: no set named \"{name}\", its options stay as on the UH-90");
                    continue;
                }
                fuselage.Add((index, side));
                HardpointSet set = manager.hardpointSets[index];
                var vanilla = set.weaponOptions.Where(m => m != null).ToList();
                var options = new List<WeaponMount>();
                // The game offers "empty" as a null first entry; keep it.
                if (set.weaponOptions.Count > 0 && set.weaponOptions[0] == null) options.Add(null);
                foreach (string key in WeaponTable.FuselageOptions(vanilla.Select(m => m.jsonKey)))
                {
                    WeaponMount mount = vanilla.FirstOrDefault(m => m.jsonKey == key)
                        ?? (own.TryGetValue(key, out WeaponMount made) ? made : Mount(key));
                    if (mount != null) options.Add(mount);
                }
                set.weaponOptions = options;
            }

            // loadouts[1] is what the hangar preselects until the player picks
            // something for this helicopter (LoadoutSelector.LoadDefaults).
            if (p.loadouts != null && p.loadouts.Count > 1)
            {
                List<WeaponMount> weapons = p.loadouts[1].weapons;
                foreach ((int index, int side) in fuselage.Where(f => f.Index < weapons.Count))
                {
                    WeaponMount preset = Mount(WeaponTable.FuselageDefaults[side]);
                    if (preset != null) weapons[index] = preset;
                }
            }
            WeaponMount replacement = Mount(WeaponTable.EcmPodReplacement);
            foreach (Loadout loadout in (p.loadouts ?? new List<Loadout>()).Concat(
                         (p.StandardLoadouts ?? new StandardLoadout[0]).Select(s => s.loadout)).Where(l => l?.weapons != null))
            {
                loadout.weapons = loadout.weapons
                    .Select(m => m != null && WeaponTable.FuselageRemovals.Contains(m.jsonKey) ? replacement : m).ToList();
            }
            Plugin.Log.LogInfo($"AH-90 weapons: fuselage pylons offer {manager.hardpointSets[fuselage.FirstOrDefault().Index].weaponOptions.Count} entries; " +
                $"default loadout {Keys(p.loadouts != null && p.loadouts.Count > 1 ? p.loadouts[1].weapons : null)}");
        }

        private static WeaponMount Mount(string key)
        {
            if (Encyclopedia.WeaponLookup.TryGetValue(key, out WeaponMount mount) && mount != null) return mount;
            Plugin.Log.LogWarning($"AH-90 weapons: weapon mount {key} not found, left out");
            return null;
        }

        private static string Keys(IEnumerable<WeaponMount> mounts)
        {
            return mounts == null ? "none" : string.Join(", ", mounts.Select(m => m == null ? "-" : m.jsonKey));
        }

        // Takes a hardpoint set out of the menu. Its hardpoints stay on the
        // model and look empty; loadouts and the other sets' exclusions are
        // renumbered, since they refer to sets by position.
        private static void RemoveSet(WeaponManager manager, AircraftParameters p, string name)
        {
            HardpointSet[] sets = manager.hardpointSets;
            int removed = Array.FindIndex(sets, h => h.name == name);
            if (removed < 0)
            {
                Plugin.Log.LogWarning($"AH-90 weapons: no set named \"{name}\", nothing removed");
                return;
            }

            // What the game does for an empty hardpoint when it applies a
            // loadout (Hardpoint.ShowPylon(false)): pylon models off, plug on.
            // Without the set, the game never calls it for these.
            foreach (Hardpoint hardpoint in sets[removed].hardpoints) hardpoint.ShowPylon(false);

            HardpointSet[] kept = sets.Where((_, i) => i != removed).ToArray();
            foreach (HardpointSet set in kept)
                set.precludingHardpointSets = SetIndex.Exclusions(set.precludingHardpointSets, removed);
            // A set mirrored from the one before it now has a different neighbour.
            if (removed < kept.Length && kept[removed].SymmetryWithPrev)
            {
                kept[removed].SymmetryWithPrev = false;
                Plugin.Log.LogWarning($"AH-90 weapons: \"{kept[removed].name}\" was mirrored from \"{name}\", no longer");
            }
            manager.hardpointSets = kept;

            if (p.loadouts != null)
            {
                foreach (Loadout loadout in p.loadouts)
                    loadout.weapons = SetIndex.Without(loadout.weapons, removed);
            }
            if (p.StandardLoadouts != null)
            {
                foreach (StandardLoadout standard in p.StandardLoadouts)
                {
                    if (standard.loadout != null) standard.loadout.weapons = SetIndex.Without(standard.loadout.weapons, removed);
                }
            }
            Plugin.Log.LogInfo($"AH-90 weapons: set \"{name}\" ({sets[removed].hardpoints.Count} hardpoints) removed, " +
                $"{kept.Length} sets left: " + string.Join(", ", kept.Select(s => $"\"{s.name}\"")));
        }

        private static void Check(AircraftDefinition original, AircraftDefinition def)
        {
            if (original.jsonKey != Ah90Spec.OriginalKey || original.unitPrefab == def.unitPrefab
                || original.aircraftParameters == def.aircraftParameters)
                throw new InvalidOperationException("the UH-90 was changed while building the AH-90");
        }

        internal static AircraftDefinition Aircraft(string key)
        {
            return Encyclopedia.Lookup != null && Encyclopedia.Lookup.TryGetValue(key, out UnitDefinition u) ? u as AircraftDefinition : null;
        }

        private static GameObject Prefab(string key)
        {
            return Aircraft(key)?.unitPrefab ?? throw new InvalidOperationException($"{key} is not in the encyclopedia");
        }
    }
}
