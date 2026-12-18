using System;
using System.Collections.Generic;
using System.Linq;
using NuclearOption.SavedMission;

namespace NOAH90.Game
{
    // Since game 0.35 a loadout is a list of Loadout.Mount, one per hardpoint
    // set: empty, a weapon mount, or a cargo mount with the units it carries.
    // A Mount is a read-only struct, and Loadout.mounts builds its list once
    // from the serialized data and then always returns that same list. So the
    // AH-90 never edits a list it got from a loadout: every change becomes a
    // new Loadout with a list of its own, and the Ibis's loadouts cannot be
    // reached from here at all.
    internal static class Loadouts
    {
        internal static Loadout.Mount Of(WeaponMount mount) => Loadout.Mount.FromWeaponMountSafe(mount);

        internal static bool IsEmpty(Loadout.Mount mount) => mount.MountType == MountType.Empty || mount.WeaponMount == null;

        internal static bool Carries(Loadout.Mount mount, string jsonKey) => !IsEmpty(mount) && mount.WeaponMount.jsonKey == jsonKey;

        // A new loadout with its own copy of the mounts.
        internal static Loadout New(IEnumerable<Loadout.Mount> mounts) => new Loadout(new List<Loadout.Mount>(mounts));

        // The hangar default (AircraftParameters.DefaultPlayerLoadout, until
        // 0.34.6 loadouts[1]) and every AI loadout, each replaced by `change`.
        internal static void Change(AircraftParameters p, Func<List<Loadout.Mount>, IEnumerable<Loadout.Mount>> change)
        {
            if (p.DefaultPlayerLoadout != null) p.DefaultPlayerLoadout = New(change(p.DefaultPlayerLoadout.mounts.ToList()));
            foreach (StandardLoadout standard in Standard(p))
                standard.loadout = New(change(standard.loadout.mounts.ToList()));
        }

        internal static IEnumerable<StandardLoadout> Standard(AircraftParameters p)
        {
            return (p.StandardLoadouts ?? new StandardLoadout[0]).Where(s => s?.loadout != null);
        }

        // For the log and the vanilla check: the mount's jsonKey, "-" for
        // empty, a cargo mount with its units in brackets.
        internal static string Key(Loadout.Mount mount)
        {
            switch (mount.MountType)
            {
                case MountType.Empty:
                    return "-";
                case MountType.Cargo:
                    return $"{Name(mount.WeaponMount)}[{string.Join("+", mount.CargoLoad?.CarriedUnits ?? new List<string>())}]";
                default:
                    return Name(mount.WeaponMount);
            }
        }

        internal static string Keys(IEnumerable<Loadout.Mount> mounts)
        {
            return mounts == null ? "none" : string.Join(", ", mounts.Select(Key));
        }

        internal static string Keys(Loadout loadout) => Keys(loadout?.mounts);

        private static string Name(WeaponMount mount) => mount != null ? mount.jsonKey : "?";
    }
}
