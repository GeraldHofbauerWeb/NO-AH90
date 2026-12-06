using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NOAH90.Core;
using Object = UnityEngine.Object;

namespace NOAH90.Game
{
    // Builds the AH-90 when the game has loaded its encyclopedia and makes it
    // known to the game: encyclopedia lists and network index, hangars that
    // offer the UH-90, and the UH-90's mission restrictions.
    internal static class Registry
    {
        internal static AircraftDefinition Imp { get; private set; }

        private static AccessTools.FieldRef<Hangar, AircraftDefinition[]> hangarAircraft;

        internal static void Apply(Harmony harmony)
        {
            Patch(harmony, AccessTools.Method(typeof(Encyclopedia), "AfterLoad", Type.EmptyTypes), nameof(AfterLoadPostfix),
                "Encyclopedia.AfterLoad not found (game update?). The AH-90 is not built.");
            Patch(harmony, AccessTools.Method(typeof(Hangar), "Awake"), nameof(HangarAwakePostfix),
                "Hangar.Awake not found (game update?). The AH-90 may be missing from hangars.");
            Patch(harmony, AccessTools.Method(typeof(FactionHQ), "OnMissionLoad"), nameof(MissionLoadPostfix),
                "FactionHQ.OnMissionLoad not found (game update?). UH-90 restrictions do not carry over to the AH-90.");
            try
            {
                hangarAircraft = AccessTools.FieldRefAccess<Hangar, AircraftDefinition[]>("availableAircraft");
            }
            catch (Exception e)
            {
                Plugin.Fail("hangar field", e);
            }
        }

        private static void Patch(Harmony harmony, System.Reflection.MethodInfo target, string postfix, string missing)
        {
            if (target == null)
            {
                Plugin.Log.LogWarning(missing);
                return;
            }
            harmony.Patch(target, postfix: new HarmonyMethod(typeof(Registry), postfix));
        }

        // Runs once, right after the game numbered its own definitions. The
        // AH-90 goes to the end of the index list, before any Blueprinter
        // content (Blueprinter appends frames later, after loading its
        // bundles), so the index is the same on every machine with the same
        // mods.
        private static void AfterLoadPostfix(Encyclopedia __instance)
        {
            if (Imp != null) return;
            try
            {
                if (Plugin.DebugDump.Value)
                {
                    Inspector.Dump("UH-90", Builder.Aircraft(Ah90Spec.OriginalKey));
                    Inspector.Dump("ECM donor SAH-46", Builder.Aircraft(Ah90Spec.EcmDonorKey));
                }

                string vanilla = VanillaCheck.Take();
                AircraftDefinition built = Builder.Build();
                __instance.aircraft.Add(built);
                Encyclopedia.Lookup[built.jsonKey] = built;
                Index(__instance, built);
                Reflect.Set(__instance, "aircraftAndVehiclesCache", null);
                Imp = built;

                if (Plugin.DebugDump.Value) Inspector.Dump("AH-90", Imp);
                Plugin.Log.LogInfo($"{Ah90Spec.FullName} ready: index {((INetworkDefinition)Imp).LookupIndex} of {__instance.IndexLookup.Count}, " +
                    $"prefab hash 0x{Ah90Spec.PrefabHash:X8}, empty weight {Imp.mass:0} kg");
                AddToAllHangars();
                VanillaCheck.Verify(vanilla);
            }
            catch (Exception e)
            {
                Plugin.Fail("build", e);
            }
        }

        private static void Index(Encyclopedia encyclopedia, INetworkDefinition definition)
        {
            definition.LookupIndex = encyclopedia.IndexLookup.Count;
            encyclopedia.IndexLookup.Add(definition);
        }

        private static void HangarAwakePostfix(Hangar __instance)
        {
            AddToHangar(__instance);
        }

        // Hangars that were already loaded when the AH-90 was built.
        internal static void AddToAllHangars()
        {
            if (Imp == null) return;
            foreach (Hangar hangar in Object.FindObjectsOfType<Hangar>(true)) AddToHangar(hangar);
        }

        private static void AddToHangar(Hangar hangar)
        {
            if (Imp == null || hangarAircraft == null || hangar == null) return;
            try
            {
                ref AircraftDefinition[] available = ref hangarAircraft(hangar);
                if (available == null || Array.IndexOf(available, Imp) >= 0) return;
                if (!available.Any(a => a != null && a.jsonKey == Ah90Spec.OriginalKey)) return;
                available = available.Append(Imp).ToArray();
            }
            catch (Exception e)
            {
                Plugin.Fail("hangar", e);
            }
        }

        // A mission that forbids the UH-90 also forbids the AH-90. Weapons need
        // nothing: the AH-90 only uses the game's own mounts.
        private static void MissionLoadPostfix(FactionHQ __instance)
        {
            if (Imp == null) return;
            try
            {
                AddIf(__instance.restrictedAircraft, Ah90Spec.OriginalKey, Ah90Spec.JsonKey);
            }
            catch (Exception e)
            {
                Plugin.Fail("restrictions", e);
            }
        }

        private static void AddIf(List<string> list, string ifPresent, string add)
        {
            if (list != null && list.Contains(ifPresent) && !list.Contains(add)) list.Add(add);
        }
    }
}
