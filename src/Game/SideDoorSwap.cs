using NOAH90.Core;
using UnityEngine;

namespace NOAH90.Game
{
    // On the AH-90's 24-round launcher: while it is fitted, the right sliding
    // door is swapped for the launcher panel with the hatch slot. The game does
    // this for the left door through the hardpoint's pylon options, but the
    // right door belongs to no hardpoint. Mount prefabs are spawned on every
    // machine from the loadout, so every machine shows the same.
    internal sealed class SideDoorSwap : MonoBehaviour
    {
        private Renderer door;
        private Renderer panel;

        private void OnEnable()
        {
            for (Transform t = transform.parent; t != null; t = t.parent)
            {
                Transform d = t.Find(RotaryLauncher.RightDoor), p = t.Find(RotaryLauncher.RightPanel);
                if (d == null || p == null) continue;
                door = d.GetComponent<Renderer>();
                panel = p.GetComponent<Renderer>();
                break;
            }
            if (door != null) door.enabled = false;
            if (panel != null) panel.enabled = true;
        }

        // A loadout change in the hangar destroys the old launcher at the end
        // of the frame, after the new one was spawned: the new one keeps the
        // panel.
        private void OnDisable()
        {
            if (door == null || panel == null) return;
            foreach (SideDoorSwap other in door.transform.root.GetComponentsInChildren<SideDoorSwap>())
            {
                if (other != this && other.isActiveAndEnabled && other.door == door) return;
            }
            door.enabled = true;
            panel.enabled = false;
        }
    }
}
