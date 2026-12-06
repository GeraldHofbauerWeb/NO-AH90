using System.Collections.Generic;
using System.Linq;
using NOAH90.Core;
using Xunit;

namespace NOAH90.Tests
{
    // Seb's spec of 2026-12-06.
    public class SpecTests
    {
        [Fact]
        public void NamesAndKeys()
        {
            Assert.Equal("AH-90 Imp", Ah90Spec.FullName);
            Assert.Equal("AH-90", Ah90Spec.ShortName);
            Assert.StartsWith(Ah90Spec.ShortName + " ", Ah90Spec.FullName);
            Assert.Equal("UtilityHelo1", Ah90Spec.OriginalKey);
            Assert.Equal("AttackHelo1", Ah90Spec.EcmDonorKey);
            Assert.NotEqual(Ah90Spec.OriginalKey, Ah90Spec.JsonKey);
        }

        [Fact]
        public void PrefabHashSpellsTheKey()
        {
            string ascii = new string(new[] { 24, 16, 8, 0 }.Select(s => (char)((Ah90Spec.PrefabHash >> s) & 0xFF)).ToArray());
            Assert.Equal(Ah90Spec.JsonKey, ascii);
        }

        [Fact]
        public void RankPriceAndSystems()
        {
            Assert.Equal(3, Ah90Spec.Rank);
            Assert.Equal(40f, Ah90Spec.PriceMillions);
            Assert.Equal(128, Ah90Spec.Flares);
            Assert.Equal(4, Ah90Spec.LaserTargets);
            // The Chicane's: 300 kJ capacitor + 100 kJ from its Radar ECM (game files, 0.34.6).
            Assert.Equal(300f + 100f, Ah90Spec.CapacitorKJ);
        }
    }

    public class WeaponTableTests
    {
        [Fact]
        public void TheAgreedAdditions()
        {
            Assert.Equal(new[] { "AGM1_quad", "AGM_heavyx2", "Rocket2_4Podx3", "RocketPod1_triple", "AShM1_single" },
                WeaponTable.FuselageAdditions);
        }

        // The game looks mounts up by jsonKey. Asset names differ for some
        // (AGM_heavy_double is AGM_heavyx2, turret_25mm_flexpod is
        // Gunpod_25mm_flex), and 0.1.0 shipped without the heavy AGM because of
        // that. These are the jsonKeys the Chicane's stub pylons offer (0.34.6).
        [Fact]
        public void AdditionsAreJsonKeysTheChicaneOffers()
        {
            string[] chicaneStubPylons =
            {
                "RocketPod1_triple", "AGM1_quad", "AGM_heavyx2", "Gunpod_25mm_flex", "IRMS1_triple",
                "AIR-2_Genie_single", "AGM2_6Pod", "Rocket2_4Podx3",
            };
            foreach (string key in WeaponTable.FuselageAdditions.Where(k => k != "AShM1_single"))
                Assert.Contains(key, chicaneStubPylons);
        }

        [Fact]
        public void BothFuselagePylonsAndNoDoorGuns()
        {
            Assert.Equal(new[] { "Left Fuselage Pylon", "Right Fuselage Pylon" }, WeaponTable.FuselageSets);
            Assert.Equal("Door guns", WeaponTable.RemovedSet);
            Assert.DoesNotContain(WeaponTable.RemovedSet, WeaponTable.FuselageSets);
        }

        [Fact]
        public void AdditionsComeAfterTheVanillaOptionsWithoutDuplicates()
        {
            // The Ibis's fuselage pylon options (game files, 0.34.6).
            string[] vanilla =
            {
                "turret_25mm_flexpod", "ECMPod1", "IRMS1_double", "AGM1_double_compact", "RocketPod1_single",
                "Rocket2_4Pod", "ATGM1_quad", "AGM_scanner1_double_compact",
            };
            List<string> merged = WeaponTable.WithAdditions(vanilla, WeaponTable.FuselageAdditions);
            Assert.Equal(vanilla.Concat(WeaponTable.FuselageAdditions), merged);
            Assert.Equal(13, merged.Count);
            Assert.Equal(new[] { "a", "b", "c" }, WeaponTable.WithAdditions(new[] { "a", "b" }, new[] { "b", "c" }));
        }

        [Fact]
        public void NothingNuclear()
        {
            foreach (string key in WeaponTable.FuselageAdditions)
            {
                foreach (string marker in new[] { "nuclear", "Nuke", "20kt", "Genie" })
                    Assert.DoesNotContain(marker, key, System.StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    // The Ibis's sets (0.34.6): 0 Left Fuselage Pylon, 1 Right Fuselage Pylon,
    // 2 Door guns, 3 Cargo Bay (excludes 4, 5), 4 Cargo Bay (Front) (excludes 3),
    // 5 Cargo Bay (Rear) (excludes 3), 6 Slingload Hook.
    public class SetIndexTests
    {
        [Fact]
        public void LaterSetsMoveDown()
        {
            Assert.Equal(new[] { 0, 1, -1, 2, 3, 4, 5 }, Enumerable.Range(0, 7).Select(i => SetIndex.After(i, 2)));
        }

        [Fact]
        public void CargoBayExclusionsFollowTheirSets()
        {
            Assert.Equal(new byte[] { 3, 4 }, SetIndex.Exclusions(new byte[] { 4, 5 }, 2));
            Assert.Equal(new byte[] { 2 }, SetIndex.Exclusions(new byte[] { 3 }, 2));
            Assert.Empty(SetIndex.Exclusions(new byte[0], 2));
            Assert.Empty(SetIndex.Exclusions(null, 2));
        }

        [Fact]
        public void AnExclusionOfTheRemovedSetDisappears()
        {
            Assert.Equal(new byte[] { 0 }, SetIndex.Exclusions(new byte[] { 0, 2 }, 2));
        }

        [Fact]
        public void LoadoutsLoseTheDoorGunSlot()
        {
            // The Ibis's default loadout (game files, 0.34.6).
            string[] ibis = { "ECMPod1", "ATGM1_quad", "turret_12.7mm_door", null, "AGM1_rotaryLauncher_UtilityHelo1", "UGV1_grenadex1", "CargoHook" };
            Assert.Equal(new[] { "ECMPod1", "ATGM1_quad", null, "AGM1_rotaryLauncher_UtilityHelo1", "UGV1_grenadex1", "CargoHook" },
                SetIndex.Without(ibis, 2));
            Assert.Equal(new[] { "a", "b" }, SetIndex.Without(new[] { "a", "b" }, 2));
            Assert.Empty(SetIndex.Without<string>(null, 2));
        }
    }

    public class FlareSplitTests
    {
        [Fact]
        public void TheIbisSingleEjectorGetsAll()
        {
            Assert.Equal(new[] { 128 }, FlareSplit.Split(Ah90Spec.Flares, new[] { 64 }));
        }

        [Fact]
        public void TwoEjectorsShareInProportion()
        {
            Assert.Equal(new[] { 64, 64 }, FlareSplit.Split(128, new[] { 32, 32 }));
            Assert.Equal(128, FlareSplit.Split(128, new[] { 10, 20, 30 }).Sum());
        }

        [Fact]
        public void NoEjectorsNoFlares()
        {
            Assert.Empty(FlareSplit.Split(128, new int[0]));
        }
    }

    public class ServerTests
    {
        // A process filter on "NuclearOption.exe" kept the EA-12 out of the
        // dedicated server (NuclearOptionServer), so the server reported a
        // version without the mod's tag and players with the mod could not see
        // it in the server list.
        [Fact]
        public void PluginHasNoProcessFilter()
        {
            var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "src", "Plugin.cs")))
                dir = dir.Parent;
            Assert.NotNull(dir);
            string plugin = System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName, "src", "Plugin.cs"));
            Assert.DoesNotContain("[BepInProcess(", plugin);
        }
    }

    public class VersionTagTests
    {
        [Fact]
        public void AppendsTheModVersion()
        {
            Assert.Equal("0.34.6_NO-AH90-v0.1.0", VersionTag.Append("0.34.6", "0.1.0"));
        }

        [Fact]
        public void DoesNotAppendTwice()
        {
            string once = VersionTag.Append("0.34.6", "0.1.0");
            Assert.Equal(once, VersionTag.Append(once, "0.1.0"));
        }

        [Fact]
        public void KeepsWhatOtherModsAddedBefore()
        {
            Assert.Equal("0.34.6_NO-RevokerECR-v1.1.0_NO-AH90-v0.1.0", VersionTag.Append("0.34.6_NO-RevokerECR-v1.1.0", "0.1.0"));
        }

        [Fact]
        public void NullGameVersionStillTagged()
        {
            Assert.Equal("_NO-AH90-v0.1.0", VersionTag.Append(null, "0.1.0"));
        }
    }
}
