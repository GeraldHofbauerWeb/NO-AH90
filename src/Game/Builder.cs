using System;
using System.Collections.Generic;
using System.Linq;
using Mirage;
using NOAH90.Core;
using NuclearOption.SavedMission;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOAH90.Game
{
    // Makes the AH-90 from the loaded UH-90 Ibis: a copy of its prefab,
    // definition and parameters, changed as Ah90Spec and WeaponTable say. The
    // Ibis itself is never touched. Same pattern as the EA-12 (NO-RevokerECR).
    internal static class Builder
    {
        private static GameObject storage;

        internal static AircraftDefinition Build()
        {
            AircraftDefinition original = Aircraft(Ah90Spec.OriginalKey)
                ?? throw new InvalidOperationException($"UH-90 ({Ah90Spec.OriginalKey}) is not in the encyclopedia");
            if (Encyclopedia.Lookup.ContainsKey(Ah90Spec.JsonKey))
                throw new InvalidOperationException($"the key {Ah90Spec.JsonKey} is already taken (another mod?)");
            if (Resources.FindObjectsOfTypeAll<NetworkIdentity>().Any(n => n.PrefabHash == Ah90Spec.PrefabHash))
                throw new InvalidOperationException($"prefab hash 0x{Ah90Spec.PrefabHash:X8} is already taken (another mod?)");

            try
            {
                // An inactive parent keeps Awake from running on the template:
                // some Awake methods write into serialized state (countermeasure
                // stations, the capacitor), which every spawned copy would then
                // inherit.
                storage = new GameObject("NOAH90_Storage");
                storage.SetActive(false);
                Object.DontDestroyOnLoad(storage);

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
                Step("capacitor", () => Capacitor(prefab));
                Step("laser designator", () => Laser(prefab));
                Step("weapons", () => Weapons(prefab, def));

                identity.ClearNetworkBehaviourCache();
                def.CacheMass();
                Check(original, def);
                return def;
            }
            catch
            {
                if (storage != null) Object.Destroy(storage);
                throw;
            }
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

        private static void Weapons(GameObject prefab, AircraftDefinition def)
        {
            WeaponManager manager = prefab.GetComponentInChildren<WeaponManager>(true)
                ?? throw new InvalidOperationException("the UH-90 has no weapon manager");
            AircraftParameters p = def.aircraftParameters;

            // First, so every position below is final.
            foreach (string name in WeaponTable.RemovedSets) RemoveSet(manager, p, name);

            var fuselage = new List<int>();
            foreach (string name in WeaponTable.FuselageSets)
            {
                int index = Array.FindIndex(manager.hardpointSets, h => h.name == name);
                if (index < 0)
                {
                    Plugin.Log.LogWarning($"AH-90 weapons: no set named \"{name}\", its options stay as on the UH-90");
                    continue;
                }
                fuselage.Add(index);
                HardpointSet set = manager.hardpointSets[index];
                var vanilla = set.weaponOptions.Where(m => m != null).ToList();
                var options = new List<WeaponMount>();
                // The game offers "empty" as a null first entry; keep it.
                if (set.weaponOptions.Count > 0 && set.weaponOptions[0] == null) options.Add(null);
                foreach (string key in WeaponTable.FuselageOptions(vanilla.Select(m => m.jsonKey)))
                {
                    WeaponMount mount = vanilla.FirstOrDefault(m => m.jsonKey == key) ?? Mount(key);
                    if (mount != null) options.Add(mount);
                }
                set.weaponOptions = options;
            }

            // loadouts[1] is what the hangar preselects until the player picks
            // something for this helicopter (LoadoutSelector.LoadDefaults).
            WeaponMount preset = Mount(WeaponTable.FuselageDefault);
            if (preset != null && p.loadouts != null && p.loadouts.Count > 1)
            {
                List<WeaponMount> weapons = p.loadouts[1].weapons;
                foreach (int i in fuselage.Where(i => i < weapons.Count)) weapons[i] = preset;
            }
            WeaponMount replacement = Mount(WeaponTable.EcmPodReplacement);
            foreach (Loadout loadout in (p.loadouts ?? new List<Loadout>()).Concat(
                         (p.StandardLoadouts ?? new StandardLoadout[0]).Select(s => s.loadout)).Where(l => l?.weapons != null))
            {
                loadout.weapons = loadout.weapons
                    .Select(m => m != null && WeaponTable.FuselageRemovals.Contains(m.jsonKey) ? replacement : m).ToList();
            }
            Plugin.Log.LogInfo($"AH-90 weapons: fuselage pylons offer {manager.hardpointSets[fuselage.FirstOrDefault()].weaponOptions.Count} entries; " +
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
