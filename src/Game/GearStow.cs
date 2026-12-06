using System;
using UnityEngine;

namespace NOAH90.Game
{
    // Sits on the AH-90's copy of the 12.7 mm rotary turret (chin turret). While the gear is
    // not fully retracted it keeps the turret stowed, with the game's own
    // Turret.SetStowed: the turret stops aiming and firing and turns back to
    // straight ahead (Turret.StowForward, which ground vehicles use when they
    // deploy). It stows as soon as the gear starts to extend and comes back
    // once the gear is locked up. The gear state is synchronised, and
    // Aircraft.onSetGear fires on every machine, so all of them agree.
    // The mount's GearSafety keeps the station safe in the same states.
    internal sealed class GearStow : MonoBehaviour
    {
        private Aircraft aircraft;
        private Turret turret;

        // Runs after Hardpoint.SpawnMount has attached the turret.
        private void Start()
        {
            try
            {
                turret = GetComponentInChildren<Turret>(true);
                aircraft = GetComponentInParent<Aircraft>();
                if (turret == null || aircraft == null) return;
                aircraft.onSetGear += OnSetGear;
                Apply(aircraft.gearState);
            }
            catch (Exception e)
            {
                Plugin.Fail("chin turret stow", e);
            }
        }

        private void OnDestroy()
        {
            if (aircraft != null) aircraft.onSetGear -= OnSetGear;
        }

        private void OnSetGear(Aircraft.OnSetGear change)
        {
            Apply(change.gearState);
        }

        private void Apply(LandingGear.GearState state)
        {
            if (state == LandingGear.GearState.Uninitialized || turret == null) return;
            try
            {
                turret.SetStowed(state != LandingGear.GearState.LockedRetracted);
            }
            catch (Exception e)
            {
                Plugin.Fail("chin turret stow", e);
            }
        }
    }
}
