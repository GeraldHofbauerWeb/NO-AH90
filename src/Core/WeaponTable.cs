using System.Collections.Generic;
using System.Linq;

namespace NOAH90.Core
{
    // The AH-90's weapon options (Seb, 2026-12-06). The hardpoint sets are the
    // Ibis's; the door guns are gone and the fuselage pylons offer more.
    public static class WeaponTable
    {
        // No longer offered. The helicopter shows these hardpoints as if they
        // were set to empty.
        public const string RemovedSet = "Door guns";

        public static readonly string[] FuselageSets = { "Left Fuselage Pylon", "Right Fuselage Pylon" };

        // Added after the Ibis's own fuselage pylon options, in this order.
        // These are jsonKeys, which can differ from the asset names: Seb's
        // "AGM_heavy_double" (the Chicane's double heavy AGM) is AGM_heavyx2.
        public static readonly string[] FuselageAdditions =
        {
            "AGM1_quad", "AGM_heavyx2", "Rocket2_4Podx3", "RocketPod1_triple", "AShM1_single",
        };

        // The vanilla options followed by the additions they do not have yet.
        public static List<string> WithAdditions(IEnumerable<string> vanilla, IEnumerable<string> additions)
        {
            var result = vanilla.ToList();
            foreach (string key in additions)
            {
                if (!result.Contains(key)) result.Add(key);
            }
            return result;
        }
    }

    // Loadouts and set exclusions refer to hardpoint sets by position, so
    // removing a set moves every later one down by one.
    public static class SetIndex
    {
        // The position a set has after the set at `removed` is gone; -1 for
        // the removed set itself.
        public static int After(int index, int removed)
        {
            return index == removed ? -1 : index > removed ? index - 1 : index;
        }

        // A set's exclusion list after the removal: the removed set drops out,
        // later sets move down.
        public static List<byte> Exclusions(IEnumerable<byte> precluding, int removed)
        {
            return (precluding ?? Enumerable.Empty<byte>())
                .Select(i => After(i, removed))
                .Where(i => i >= 0)
                .Select(i => (byte)i)
                .ToList();
        }

        // A per-set list (a loadout's weapons) without the removed set's entry.
        // Shorter lists keep what they have.
        public static List<T> Without<T>(IReadOnlyList<T> list, int removed)
        {
            var result = new List<T>();
            if (list == null) return result;
            for (int i = 0; i < list.Count; i++)
            {
                if (i != removed) result.Add(list[i]);
            }
            return result;
        }
    }
}
