using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NOAH90.Core;
using NuclearOption.SavedMission;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOAH90.Game
{
    // The AH-90's 24-round AGM-48 launcher and the "Weapon Bay" that carries
    // it (Seb, 2026-12-07). Everything is made from what the game already has:
    // the UH-90's 12-round launcher (drum, hatch, missiles) and the UH-90's
    // launcher panel, copied, moved and mirrored. The UH-90's own launcher and
    // the Ibis stay untouched; VanillaCheck compares them.
    internal static class RotaryLauncherBuilder
    {
        // The mount, with its own prefab in the inactive storage. Null if the
        // UH-90's launcher is missing.
        internal static WeaponMount Mount(Transform storage, GameObject ibis)
        {
            if (!Encyclopedia.WeaponLookup.TryGetValue(RotaryLauncher.SourceKey, out WeaponMount source) || source == null || source.prefab == null)
            {
                Plugin.Log.LogWarning($"AH-90 rotary launcher: {RotaryLauncher.SourceKey} not found, no 24-round launcher");
                return null;
            }
            if (Encyclopedia.WeaponLookup.ContainsKey(RotaryLauncher.Key))
            {
                Plugin.Log.LogWarning($"AH-90 rotary launcher: {RotaryLauncher.Key} already exists (another mod?), no 24-round launcher");
                return null;
            }
            Vector3 offset = BayOffset(ibis);

            GameObject prefab = Object.Instantiate(source.prefab, storage, false);
            prefab.name = RotaryLauncher.Key;
            MountedMissile[] left = prefab.GetComponentsInChildren<MountedMissile>(true);
            BayDoor[] hatches = prefab.GetComponentsInChildren<BayDoor>(true);
            if (left.Length != RotaryLauncher.SourceRounds || hatches.Length != 1)
                throw new InvalidOperationException($"{RotaryLauncher.SourceKey} has {left.Length} missiles and {hatches.Length} hatches, " +
                    $"expected {RotaryLauncher.SourceRounds} and 1 (game update?)");
            if (left.Any(m => Reflect.Get<MountedMissile.RailDirection>(m, "railDirection") != MountedMissile.RailDirection.Left))
                throw new InvalidOperationException($"{RotaryLauncher.SourceKey}'s missiles do not leave to the left (game update?)");
            Transform drum = left[0].transform.parent;
            MeshFilter drumMesh = drum.GetComponent<MeshFilter>();
            if (drumMesh == null || drumMesh.sharedMesh == null || left.Any(m => m.transform.parent != drum))
                throw new InvalidOperationException($"{RotaryLauncher.SourceKey} is built differently (game update?)");
            ColorableMount colorable = prefab.GetComponent<ColorableMount>();

            // The front section where the UH-90's sits on the front bay.
            foreach (Transform child in prefab.transform) child.localPosition += offset;

            // The drum: a cylinder around (0, centre.y) along z, the chute box
            // on its upper left (game files, 0.34.6).
            Bounds b = drumMesh.sharedMesh.bounds;
            float length = b.size.z;
            var axis = new Vector3(0f, b.center.y, b.center.z);
            float n = RotaryLauncher.RearNarrow, k = RotaryLauncher.MirrorShrink, kz = RotaryLauncher.MirrorShrinkLength;
            DrumCopy(drum, "drum_rear", new Vector3(n, 1f, 1f), axis, -length);
            DrumCopy(drum, "drum_front_chuteR", new Vector3(-k, k, kz), axis, 0f);
            DrumCopy(drum, "drum_rear_chuteR", new Vector3(-k * n, k, kz), axis, -length);

            // The right hatch: the left one mirrored at the centre plane, so it
            // swings up and out to the right.
            Transform hatchMount = hatches[0].transform.parent;
            var mirror = new GameObject("mirror_R");
            mirror.transform.SetParent(hatchMount.parent, false);
            mirror.transform.localScale = new Vector3(-1f, 1f, 1f);
            GameObject rightHatch = Object.Instantiate(hatchMount.gameObject, mirror.transform, false);
            rightHatch.name = hatchMount.name + "_R";
            BayDoor rightDoor = rightHatch.GetComponentInChildren<BayDoor>(true);
            if (colorable != null) AddLikeSource(colorable, "skinnableRenderers", hatchMount.gameObject, rightHatch);

            // 12 more missiles in the right chute, sliding out to the right
            // through the right hatch. Launch order: right, left, right, ...
            var right = new List<MountedMissile>();
            for (int i = 0; i < left.Length; i++)
            {
                Transform l = left[i].transform;
                GameObject copy = Object.Instantiate(l.gameObject, drum, false);
                copy.name = l.name + "_R";
                Vector3 p = l.localPosition;
                copy.transform.localPosition = new Vector3(-p.x, p.y, p.z);
                copy.transform.localRotation = Mirrored(l.localRotation);
                MountedMissile m = copy.GetComponent<MountedMissile>();
                Reflect.Set(m, "railDirection", MountedMissile.RailDirection.Right);
                Reflect.Set(m, "bayDoors", new[] { rightDoor });
                m.priority = RotaryLauncher.Priority(LauncherSide.Right, i);
                left[i].priority = RotaryLauncher.Priority(LauncherSide.Left, i);
                right.Add(m);
            }
            prefab.AddComponent<LauncherDoors>();

            WeaponMount mount = Object.Instantiate(source);
            mount.name = RotaryLauncher.Key;
            mount.jsonKey = RotaryLauncher.Key;
            mount.prefab = prefab;
            mount.mountName = RotaryLauncher.MountName;
            mount.ammo = RotaryLauncher.Rounds;
            mount.emptyMass = RotaryLauncher.EmptyMass;
            float missile = left[0].info != null ? left[0].info.massPerRound : RotaryLauncher.MissileMass;
            mount.mass = mount.emptyMass + missile * RotaryLauncher.Rounds;
            mount.emptyCost = source.emptyCost * RotaryLauncher.EmptyCostFactor;

            if (Mathf.Abs(missile - RotaryLauncher.MissileMass) > 0.01f || Mathf.Abs(source.emptyMass - RotaryLauncher.SourceEmptyMass) > 0.01f)
                Plugin.Log.LogWarning($"AH-90 rotary launcher: the UH-90's launcher weighs {F(source.emptyMass)} kg and an AGM-48 {F(missile)} kg " +
                    $"(0.34.6: {F(RotaryLauncher.SourceEmptyMass)} and {F(RotaryLauncher.MissileMass)}; game update?)");
            if (Mathf.Abs(length - RotaryLauncher.ExpectedDrumLength) > 0.01f)
                Plugin.Log.LogWarning($"AH-90 rotary launcher: the drum is {F(length)} m long, 0.34.6 had {F(RotaryLauncher.ExpectedDrumLength)} m (game update?)");
            string order = string.Join(" ", left.Concat(right).OrderBy(m => m.priority)
                .Select(m => (right.Contains(m) ? "R" : "L") + m.priority.ToString(CultureInfo.InvariantCulture)));
            Plugin.Log.LogInfo($"AH-90 rotary launcher {mount.jsonKey} \"{mount.mountName}\" from {source.jsonKey} \"{source.mountName}\": " +
                $"ammo={mount.ammo} mass={F(mount.mass)} emptyMass={F(mount.emptyMass)} emptyCost={F(mount.emptyCost)} " +
                $"(UH-90: {source.ammo}, {F(source.mass)}, {F(source.emptyMass)}, {F(source.emptyCost)}), drag={F(mount.drag)} RCS={F(mount.RCS)} " +
                $"gearSafety={mount.GearSafety} groundSafety={mount.GroundSafety} sortWeapons={mount.sortWeapons}; bay offset {offset.ToString("F3")}; " +
                $"drum {F(length)} m long, axis y={F(axis.y)}, x {F(b.min.x)}..{F(b.max.x)}, launcher z {F(drum.localPosition.z + b.min.z - length)}.." +
                $"{F(drum.localPosition.z + b.max.z)} on the hardpoint; right hatch {Reflect.Describe(rightDoor, "hingeAngle")}, " +
                $"skinnable {(colorable != null ? Reflect.Get<Renderer[]>(colorable, "skinnableRenderers").Length : 0)}; " +
                $"right missile {right[0].transform.localPosition.ToString("F3")} {Reflect.Describe(right[0], "railDirection", "railLength")}; " +
                $"launch order {order}");
            return mount;
        }

        // Renames the large cargo bay, offers the launcher there, adds the
        // right panel and puts the launcher into the default and the AI
        // loadouts. The doors are swapped by LauncherDoors on the launcher.
        internal static void MissionBay(GameObject prefab, AircraftDefinition def, WeaponMount launcher)
        {
            WeaponManager manager = prefab.GetComponentInChildren<WeaponManager>(true)
                ?? throw new InvalidOperationException("the UH-90 has no weapon manager");
            int mission = SetIndexOf(manager, RotaryLauncher.CargoBaySet);
            int front = SetIndexOf(manager, RotaryLauncher.FrontBaySet);
            int rear = SetIndexOf(manager, RotaryLauncher.RearBaySet);
            HardpointSet set = manager.hardpointSets[mission];
            if (set.hardpoints == null || set.hardpoints.Count != 1)
                throw new InvalidOperationException($"\"{set.name}\" has {set.hardpoints?.Count} hardpoints, expected 1 (game update?)");

            // Only empty and the launcher (Seb, 0.11.0); the UH-90's cargo
            // options go.
            string removed = string.Join(", ", set.weaponOptions.Where(m => m != null).Select(m => m.jsonKey));
            set.name = RotaryLauncher.MissionBayName;
            set.weaponOptions = new List<WeaponMount> { null, launcher };

            Renderer leftPanel = Find(prefab, RotaryLauncher.LeftPanel);
            Renderer rightPanel = RightPanel(prefab, leftPanel);

            AircraftParameters p = def.aircraftParameters;
            Func<WeaponMount, bool> isSource = m => m != null && m.jsonKey == RotaryLauncher.SourceKey;
            var changed = new List<string>();
            foreach (StandardLoadout standard in (p.StandardLoadouts ?? new StandardLoadout[0]).Where(s => s?.loadout?.weapons != null))
            {
                List<WeaponMount> before = standard.loadout.weapons;
                standard.loadout.weapons = RotaryLauncher.WithLongLauncher(before, isSource, launcher, mission, front, rear);
                if (!before.SequenceEqual(standard.loadout.weapons)) changed.Add(standard.Name);
            }
            // The supply loadouts carried pallets in this bay; they are off,
            // and nothing the bay no longer offers stays in any AI loadout.
            var disabled = new List<string>();
            foreach (StandardLoadout standard in (p.StandardLoadouts ?? new StandardLoadout[0]).Where(s => s?.loadout?.weapons != null))
            {
                List<WeaponMount> weapons = standard.loadout.weapons;
                if (mission < weapons.Count && weapons[mission] != null && !set.weaponOptions.Contains(weapons[mission])) weapons[mission] = null;
                if (RotaryLauncher.DisabledAiLoadouts.Contains(standard.Name))
                {
                    standard.disabled = true;
                    disabled.Add(standard.Name);
                }
            }
            // loadouts[1] is the hangar default; loadouts[0] stays empty.
            if (p.loadouts != null && p.loadouts.Count > 1 && p.loadouts[1].weapons != null)
            {
                List<WeaponMount> weapons = p.loadouts[1].weapons;
                if (mission < weapons.Count) weapons[mission] = launcher;
                if (front < weapons.Count) weapons[front] = null;
                if (rear < weapons.Count) weapons[rear] = null;
            }

            Plugin.Log.LogInfo($"AH-90 weapon bay: set {mission} \"{set.name}\" (was \"{RotaryLauncher.CargoBaySet}\", excludes " +
                $"[{string.Join(", ", set.precludingHardpointSets)}]) offers {Keys(set.weaponOptions)} (removed: {removed}); " +
                $"left panel {Inspector.PathOf(prefab, leftPanel.transform)}, right panel {Inspector.PathOf(prefab, rightPanel.transform)} at {prefab.transform.InverseTransformPoint(rightPanel.transform.position).ToString("F3")} " +
                $"scale {rightPanel.transform.localScale.ToString("F1")}; AI loadouts with the 24-round launcher: " +
                $"{(changed.Count > 0 ? string.Join(", ", changed) : "none")}; AI loadouts disabled: " +
                $"{(disabled.Count > 0 ? string.Join(", ", disabled) : "none")}; AI loadouts now: " +
                string.Join(" | ", (p.StandardLoadouts ?? new StandardLoadout[0]).Where(s => s?.loadout?.weapons != null)
                    .Select(s => $"{s.Name}{(s.disabled ? " (off)" : "")}: {Keys(s.loadout.weapons)}")));
        }

        private static string Keys(IEnumerable<WeaponMount> mounts) =>
            string.Join(", ", mounts.Select(m => m == null ? "-" : m.jsonKey));

        // A copy of the drum without missiles, hatch or collider, scaled by
        // `scale` around `axis` (drum space) and moved `shift` metres along it.
        private static void DrumCopy(Transform drum, string name, Vector3 scale, Vector3 axis, float shift)
        {
            GameObject copy = Object.Instantiate(drum.gameObject, drum.parent, false);
            copy.name = name;
            for (int i = copy.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(copy.transform.GetChild(i).gameObject);
            foreach (Collider c in copy.GetComponents<Collider>()) Object.DestroyImmediate(c);
            Vector3 local = axis - Vector3.Scale(scale, axis) + new Vector3(0f, 0f, shift);
            copy.transform.localRotation = drum.localRotation;
            copy.transform.localScale = Vector3.Scale(drum.localScale, scale);
            copy.transform.localPosition = drum.localPosition + drum.localRotation * Vector3.Scale(drum.localScale, local);
        }

        // The UH-90's left launcher panel mirrored onto the right side wall,
        // hidden until a launcher is fitted (LauncherDoors), and painted and
        // damaged with the right wall like the door it covers.
        private static Renderer RightPanel(GameObject prefab, Renderer leftPanel)
        {
            Transform root = prefab.transform;
            Transform part = root.Find(RotaryLauncher.RightPart)
                ?? throw new InvalidOperationException($"the UH-90 has no {RotaryLauncher.RightPart}");
            if (part.Find(RotaryLauncher.RightPanelName) != null)
                throw new InvalidOperationException($"the UH-90 already has {RotaryLauncher.RightPanel} (game update?)");
            Find(prefab, RotaryLauncher.RightDoor);

            Transform l = leftPanel.transform;
            GameObject copy = Object.Instantiate(l.gameObject, part, false);
            copy.name = RotaryLauncher.RightPanelName;
            Vector3 p = root.InverseTransformPoint(l.position);
            copy.transform.position = root.TransformPoint(new Vector3(-p.x, p.y, p.z));
            copy.transform.rotation = root.rotation * Mirrored(Quaternion.Inverse(root.rotation) * l.rotation);
            copy.transform.localScale = new Vector3(-l.localScale.x, l.localScale.y, l.localScale.z);
            foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Renderer panel = copy.GetComponent<Renderer>();
            panel.enabled = false;

            UnitPart unitPart = part.GetComponent<UnitPart>();
            DamageMaterial damage = unitPart != null ? Reflect.Get<DamageMaterial>(unitPart, "damageMaterial") : null;
            if (damage?.renderers != null && !damage.renderers.Contains(panel)) damage.renderers.Add(panel);
            else Plugin.Log.LogWarning($"AH-90 mission bay: {RotaryLauncher.RightPart} has no damage material, the right panel keeps its base paint");
            return panel;
        }

        // Where the front bay's hardpoint is in the large bay's space.
        private static Vector3 BayOffset(GameObject ibis)
        {
            WeaponManager manager = ibis.GetComponentInChildren<WeaponManager>(true)
                ?? throw new InvalidOperationException("the UH-90 has no weapon manager");
            Transform large = manager.hardpointSets[SetIndexOf(manager, RotaryLauncher.CargoBaySet)].hardpoints[0].transform;
            Transform front = manager.hardpointSets[SetIndexOf(manager, RotaryLauncher.FrontBaySet)].hardpoints[0].transform;
            if (Quaternion.Angle(large.rotation, front.rotation) > 0.1f)
                throw new InvalidOperationException("the UH-90's cargo bay hardpoints point different ways (game update?)");
            Vector3 offset = large.InverseTransformPoint(front.position);
            var expected = new Vector3(RotaryLauncher.ExpectedBayOffset[0], RotaryLauncher.ExpectedBayOffset[1], RotaryLauncher.ExpectedBayOffset[2]);
            if ((offset - expected).magnitude > 0.01f)
                Plugin.Log.LogWarning($"AH-90 rotary launcher: the front bay is at {offset.ToString("F3")} from the large bay, " +
                    $"0.34.6 had {expected.ToString("F3")} (game update?)");
            return offset;
        }

        // Adds each renderer under `copy` to the list field where its
        // counterpart under `source` is (same hierarchy, same order).
        private static void AddLikeSource(Component owner, string field, GameObject source, GameObject copy)
        {
            Renderer[] list = Reflect.Get<Renderer[]>(owner, field) ?? new Renderer[0];
            Renderer[] from = source.GetComponentsInChildren<Renderer>(true), to = copy.GetComponentsInChildren<Renderer>(true);
            var added = new List<Renderer>();
            for (int i = 0; i < from.Length && i < to.Length; i++)
            {
                if (list.Contains(from[i])) added.Add(to[i]);
            }
            Reflect.Set(owner, field, list.Concat(added).ToArray());
        }

        // A rotation seen in a mirror at the centre plane (x -> -x).
        private static Quaternion Mirrored(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);

        private static int SetIndexOf(WeaponManager manager, string name)
        {
            int index = Array.FindIndex(manager.hardpointSets, s => s.name == name);
            if (index < 0) throw new InvalidOperationException($"the UH-90 has no set named \"{name}\" (game update?)");
            return index;
        }

        private static Renderer Find(GameObject prefab, string path)
        {
            Transform t = prefab.transform.Find(path) ?? throw new InvalidOperationException($"the UH-90 has no {path} (game update?)");
            return t.GetComponent<Renderer>() ?? throw new InvalidOperationException($"{path} has no renderer (game update?)");
        }

        private static string F(float value) => Reflect.Format(value);
    }
}
