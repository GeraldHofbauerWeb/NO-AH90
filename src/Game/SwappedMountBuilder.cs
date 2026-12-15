using System;
using System.Linq;
using NOAH90.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOAH90.Game
{
    // The mod's own racks (WeaponTable.SwappedMounts): a game rack whose
    // rounds are replaced by another missile. Copied from the EA-12
    // (NO-RevokerECR), like the rest of the shared code. The game's rack and
    // missile mounts stay untouched; VanillaCheck compares them.
    internal static class SwappedMountBuilder
    {
        // How a round leaves its rack. A swapped missile keeps the rack's
        // values: on some racks the rails are turned sideways, and a missile's
        // own slide would push it out sideways before launch.
        internal static readonly string[] RailFields = { "railDirection", "railLength", "railSpeed", "railDelay" };

        // The rack of spec.RackKey with its rounds replaced by the missile of
        // spec.MissileKey. The copy of the rack lives in the inactive storage;
        // hardpoints instantiate it like any mount prefab (no network spawn),
        // and the mount itself goes by its network index like every other.
        // Null if a game mount is missing; throws if the rack cannot be built.
        internal static WeaponMount Mount(Transform storage, SwappedMount spec)
        {
            WeaponMount rack = Find(spec.RackKey), donor = Find(spec.MissileKey), values = Find(spec.RoundValuesKey);
            if (rack == null || donor == null || values == null) return null;
            if (Encyclopedia.WeaponLookup.ContainsKey(spec.Key))
                throw new InvalidOperationException("the key is already taken (another mod?)");
            MountedMissile missile = donor.prefab != null ? donor.prefab.GetComponentInChildren<MountedMissile>(true) : null;
            if (missile == null || missile.info == null)
                throw new InvalidOperationException($"{spec.MissileKey} carries no missile");
            if (rack.prefab == null || rack.prefab.GetComponentsInChildren<MountedMissile>(true).Length == 0)
                throw new InvalidOperationException($"{spec.RackKey} has no missile rounds");
            if (spec.Rounds != 0 && spec.Rounds != 1)
                throw new InvalidOperationException($"Rounds = {spec.Rounds} is not supported (0 or 1)");

            GameObject prefab = Object.Instantiate(rack.prefab, storage, false);
            prefab.name = spec.Key;
            try
            {
                return SwapRounds(spec, rack, values, missile, prefab);
            }
            catch
            {
                Object.Destroy(prefab);
                throw;
            }
        }

        // The game's mounts that carry the same missile: a mission that
        // forbids any of them forbids the swapped mount too.
        internal static string[] SameMissile(WeaponInfo info)
        {
            return Encyclopedia.WeaponLookup.Values
                .Where(m => m != null && m.info != null && (m.info == info || (info.weaponPrefab != null && m.info.weaponPrefab == info.weaponPrefab)))
                .Select(m => m.jsonKey).OrderBy(k => k).ToArray();
        }

        private static WeaponMount SwapRounds(SwappedMount spec, WeaponMount rack, WeaponMount values, MountedMissile missile, GameObject prefab)
        {
            MountedMissile[] old = prefab.GetComponentsInChildren<MountedMissile>(true);
            if (spec.Rounds == 1)
            {
                // One missile on the rack's centre line, at the height and
                // fore/aft position of the rack's first round.
                Transform first = old[0].transform;
                if (old.Any(r => r.transform.parent != first.parent))
                    throw new InvalidOperationException($"the rounds of {spec.RackKey} hang from different parents");
                float centre = MountMath.Centre(old.Select(r => r.transform.localPosition.x).ToArray());
                Place(missile, old[0], new Vector3(centre, first.localPosition.y + spec.Y, first.localPosition.z + spec.Z));
            }
            else
            {
                foreach (MountedMissile round in old)
                {
                    Vector3 p = round.transform.localPosition;
                    Place(missile, round, new Vector3(MountMath.Outward(p.x, spec.OutwardX), p.y + spec.Y, p.z + spec.Z));
                }
            }
            // Immediately, so the count below and every later
            // GetComponentsInChildren see only the new rounds.
            foreach (MountedMissile round in old)
                Object.DestroyImmediate(round.gameObject);

            int rounds = prefab.GetComponentsInChildren<MountedMissile>(true).Length;
            WeaponMount mount = Object.Instantiate(rack);
            mount.name = spec.Key;
            mount.jsonKey = spec.Key;
            mount.prefab = prefab;
            mount.info = missile.info;
            mount.ammo = rounds;
            // What the game's WeaponMount.Initialize would set. It cannot be
            // called here: it counts weapons without inactive objects.
            mount.mass = MountMath.Loaded(rack.emptyMass, missile.info.massPerRound, rounds);
            mount.mountName = rounds > 1 ? $"{missile.info.weaponName} x{rounds}" : missile.info.weaponName;
            mount.emptyRCS = rack.emptyRCS;
            mount.emptyDrag = rack.emptyDrag;
            mount.RCS = MountMath.Loaded(rack.emptyRCS, MountMath.PerRound(values.RCS, values.emptyRCS, values.ammo), rounds);
            mount.drag = MountMath.Loaded(rack.emptyDrag, MountMath.PerRound(values.drag, values.emptyDrag, values.ammo), rounds);
            // The price needs nothing of its own: the game adds the rack's
            // emptyCost (copied with it) and costPerRound of the missile's
            // WeaponInfo per round.
            Plugin.Log.LogInfo($"AH-90 mount {spec.Key} \"{mount.mountName}\": {rounds} on the {spec.RackKey} rack, " +
                $"mass {F(mount.mass)} kg, RCS {F(mount.RCS)} (empty {F(mount.emptyRCS)}), " +
                $"drag {F(mount.drag)} (empty {F(mount.emptyDrag)}), " +
                $"cost {F(MountMath.Cost(mount.emptyCost, missile.info.costPerRound, rounds))} " +
                $"(rack {F(mount.emptyCost)} + {rounds} x {F(missile.info.costPerRound)}); " +
                $"{spec.RackKey}: \"{rack.mountName}\" mass {F(rack.mass)}, RCS {F(rack.RCS)}, drag {F(rack.drag)}, " +
                $"cost {F(MountMath.Cost(rack.emptyCost, rack.info != null ? rack.info.costPerRound : 0f, rack.ammo))}");
            return mount;
        }

        // A new round of the missile in place of the rack's round `at`, with
        // that round's rotation, list position and rail settings.
        private static void Place(MountedMissile missile, MountedMissile at, Vector3 localPosition)
        {
            Transform t = at.transform;
            GameObject fresh = Object.Instantiate(missile.gameObject, t.parent, false);
            fresh.name = missile.gameObject.name;
            fresh.transform.localPosition = localPosition;
            fresh.transform.localRotation = t.localRotation;
            fresh.transform.SetSiblingIndex(t.GetSiblingIndex());
            Reflect.Copy(at, fresh.GetComponent<MountedMissile>(), RailFields);
        }

        private static WeaponMount Find(string key)
        {
            if (Encyclopedia.WeaponLookup.TryGetValue(key, out WeaponMount m) && m != null) return m;
            Plugin.Log.LogWarning($"AH-90 weapons: weapon mount {key} not found");
            return null;
        }

        private static string F(float value) => Reflect.Format(value);
    }
}
