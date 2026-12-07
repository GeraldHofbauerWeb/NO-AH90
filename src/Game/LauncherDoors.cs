using System.Linq;
using NOAH90.Core;
using UnityEngine;

namespace NOAH90.Game
{
    // On the AH-90's 24-round launcher: while it is fitted, both sliding doors
    // are swapped for the launcher panels with the hatch slot.
    //
    // The game's own route (a pylon option on the Mission Bay's hardpoint)
    // cannot do it: the empty front bay comes after the Mission Bay when a
    // loadout is applied, and its Hardpoint.ShowPylon(false) hides the left
    // panel again and switches its plug, the left door, back on (0.10.0). The
    // right door belongs to no hardpoint at all. So this acts after the game
    // has applied the whole loadout (WeaponManager.OnWeaponsLoaded, also used
    // by the hangar), and finds the doors through the helicopter's part list:
    // in the hangar preview and on the player's own aircraft every part has its
    // own rigidbody and is detached from the helicopter's hierarchy.
    //
    // Mount prefabs are spawned on every machine from the loadout, so every
    // machine shows the same.
    internal sealed class LauncherDoors : MonoBehaviour
    {
        private static bool reported;

        private WeaponManager manager;
        private Renderer leftDoor, leftPanel, rightDoor, rightPanel;

        private void OnEnable()
        {
            UnitPart part = GetComponentInParent<UnitPart>();
            Aircraft aircraft = part != null ? part.parentUnit as Aircraft : null;
            if (aircraft == null || aircraft.partLookup == null || aircraft.weaponManager == null)
            {
                Report("no helicopter found above the launcher, doors unchanged");
                return;
            }
            manager = aircraft.weaponManager;
            leftDoor = Child(aircraft, RotaryLauncher.LeftPart, RotaryLauncher.LeftDoorName);
            leftPanel = Child(aircraft, RotaryLauncher.LeftPart, RotaryLauncher.LeftPanelName);
            rightDoor = Child(aircraft, RotaryLauncher.RightPart, RotaryLauncher.RightDoorName);
            rightPanel = Child(aircraft, RotaryLauncher.RightPart, RotaryLauncher.RightPanelName);
            manager.OnWeaponsLoaded += Apply;
            Report($"found left door {leftDoor != null}, left panel {leftPanel != null}, right door {rightDoor != null}, " +
                $"right panel {rightPanel != null}");
        }

        private void Start()
        {
            Apply();
        }

        // A launcher being replaced stays subscribed until the end of the
        // frame; the check keeps it from acting on a loadout without one.
        private void Apply()
        {
            if (!LauncherFitted()) return;
            Show(leftDoor, false);
            Show(rightDoor, false);
            Show(leftPanel, true);
            Show(rightPanel, true);
        }

        // The left side is the game's: it has already set door or panel for
        // the new loadout (the UH-90's launcher in the front bay shows the left
        // panel). The right side is only ever touched here.
        private void OnDisable()
        {
            if (manager == null) return;
            manager.OnWeaponsLoaded -= Apply;
            if (LauncherFitted()) return;
            Show(rightDoor, true);
            Show(rightPanel, false);
        }

        private bool LauncherFitted()
        {
            return manager != null && manager.hardpointSets != null &&
                manager.hardpointSets.Any(s => s != null && s.weaponMount != null && s.weaponMount.jsonKey == RotaryLauncher.Key);
        }

        private static Renderer Child(Aircraft aircraft, string partName, string child)
        {
            UnitPart part = aircraft.partLookup.FirstOrDefault(p => p != null && p.name == partName);
            Transform t = part != null ? part.transform.Find(child) : null;
            return t != null ? t.GetComponent<Renderer>() : null;
        }

        private static void Show(Renderer renderer, bool visible)
        {
            if (renderer != null) renderer.enabled = visible;
        }

        // Once per game start, so a tester's log shows whether the doors were found.
        private static void Report(string what)
        {
            if (reported) return;
            reported = true;
            Plugin.Log.LogInfo("AH-90 launcher doors: " + what);
        }
    }
}
