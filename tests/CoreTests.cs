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
        // The Ibis's fuselage pylon options as jsonKeys (game log, 0.34.6).
        private static readonly string[] IbisFuselage =
        {
            "Gunpod_25mm_flex", "ECMPod1", "IRMS1_double", "AGM1_double_compact", "RocketPod1_single",
            "Rocket2_4Pod", "ATGM1_quad", "AGM_scanner1_double_compact",
        };

        [Fact]
        public void TheAgreedAdditions()
        {
            Assert.Equal(new[]
            {
                "AGM1_quad", "AGM_heavyx2", "Rocket2_4Podx3", "RocketPod1_triple", "AShM1_single",
                "AShM2_double", "IRMS1_triple", "AAM3_double",
            }, WeaponTable.FuselageAdditions);
        }

        // The game looks mounts up by jsonKey, and asset names differ for some
        // (AGM_heavy_double is AGM_heavyx2, turret_25mm_flexpod is
        // Gunpod_25mm_flex): 0.1.0 shipped without the heavy AGM because of
        // that. Every addition is a jsonKey seen in the game (0.34.6): the
        // Chicane's stub pylons, the FS-12's inner wing pylons (AShM1_single)
        // and the NO-Companion export (AShM2_double, AAM3_double).
        [Fact]
        public void AdditionsAreJsonKeysSeenInTheGame()
        {
            string[] seen =
            {
                "RocketPod1_triple", "AGM1_quad", "AGM_heavyx2", "Gunpod_25mm_flex", "IRMS1_triple",
                "AIR-2_Genie_single", "AGM2_6Pod", "Rocket2_4Podx3",
                "AShM1_single", "AShM2_double", "AAM3_double",
            };
            foreach (string key in WeaponTable.FuselageAdditions) Assert.Contains(key, seen);
        }

        [Fact]
        public void BothFuselagePylonsWithoutDoorGunsAndHook()
        {
            Assert.Equal(new[] { "Left Fuselage Pylon", "Right Fuselage Pylon" }, WeaponTable.FuselageSets);
            Assert.Equal(new[] { "Door guns", "Slingload Hook" }, WeaponTable.RemovedSets);
            Assert.Empty(WeaponTable.RemovedSets.Intersect(WeaponTable.FuselageSets));
        }

        [Fact]
        public void FuselageOptionsLoseTheEcmPodAndGainTheAdditions()
        {
            List<string> options = WeaponTable.FuselageOptions(IbisFuselage);
            Assert.DoesNotContain("ECMPod1", options);
            Assert.Equal(IbisFuselage.Where(k => k != "ECMPod1").Concat(WeaponTable.FuselageAdditions), options);
            // With the game's "empty" entry the menu shows 16.
            Assert.Equal(15, options.Count);
        }

        [Fact]
        public void AnAdditionTheGameAlreadyOffersIsNotListedTwice()
        {
            List<string> options = WeaponTable.FuselageOptions(new[] { "AGM1_quad", "ECMPod1" });
            Assert.Equal(1, options.Count(k => k == "AGM1_quad"));
        }

        [Fact]
        public void DefaultIsAgm48QuadAndTheEcmPodIsReplacedInLoadouts()
        {
            Assert.Equal("AGM1_quad", WeaponTable.FuselageDefault);
            Assert.Contains(WeaponTable.FuselageDefault, WeaponTable.FuselageOptions(IbisFuselage));
            Assert.Contains(WeaponTable.EcmPodReplacement, WeaponTable.FuselageOptions(IbisFuselage));
            // The Ibis's "Gunship" AI loadout, after removing door guns and hook.
            Assert.Equal(new[] { "Gunpod_25mm_flex", "AGM1_quad", null, "AGM1_rotaryLauncher_UtilityHelo1", null },
                WeaponTable.WithoutRemovedOptions(
                    new[] { "Gunpod_25mm_flex", "ECMPod1", null, "AGM1_rotaryLauncher_UtilityHelo1", null },
                    WeaponTable.EcmPodReplacement));
        }

        [Fact]
        public void NothingNuclear()
        {
            foreach (string key in WeaponTable.FuselageAdditions.Append(WeaponTable.FuselageDefault))
            {
                foreach (string marker in new[] { "nuclear", "Nuke", "20kt", "Genie" })
                    Assert.DoesNotContain(marker, key, System.StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    // The Ibis's sets (0.34.6): 0 Left Fuselage Pylon, 1 Right Fuselage Pylon,
    // 2 Door guns, 3 Cargo Bay (excludes 4, 5), 4 Cargo Bay (Front) (excludes 3),
    // 5 Cargo Bay (Rear) (excludes 3), 6 Slingload Hook. The builder removes the
    // door guns first (2), then the hook (6, by then at 5).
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
        public void RemovingTheHookAfterwardsLeavesTheCargoBaysAlone()
        {
            Assert.Equal(new byte[] { 3, 4 }, SetIndex.Exclusions(SetIndex.Exclusions(new byte[] { 4, 5 }, 2), 5));
            Assert.Equal(new byte[] { 2 }, SetIndex.Exclusions(SetIndex.Exclusions(new byte[] { 3 }, 2), 5));
        }

        [Fact]
        public void AnExclusionOfTheRemovedSetDisappears()
        {
            Assert.Equal(new byte[] { 0 }, SetIndex.Exclusions(new byte[] { 0, 2 }, 2));
        }

        [Fact]
        public void LoadoutsLoseTheDoorGunAndHookSlots()
        {
            // The Ibis's default loadout as jsonKeys (game log, 0.34.6).
            string[] ibis = { "ECMPod1", "ATGM1_quad", "Turret_12.7mm_door", null, "AGM1_rotaryLauncher_UtilityHelo1", "UGV1_grenadex1", "CargoHook" };
            Assert.Equal(new[] { "ECMPod1", "ATGM1_quad", null, "AGM1_rotaryLauncher_UtilityHelo1", "UGV1_grenadex1" },
                SetIndex.Without(SetIndex.Without(ibis, 2), 5));
            Assert.Equal(new[] { "a", "b" }, SetIndex.Without(new[] { "a", "b" }, 2));
            Assert.Empty(SetIndex.Without<string>(null, 2));
        }
    }

    // Seb, 2026-12-06: the VL-49's 12.7 mm rotary turret under the nose, own
    // copy with the door gun's RCS, preselected; 0.4.0: 30 cm further back,
    // first in the menu, cannot hit the helicopter, safe and stowed with the
    // gear down.
    public class NoseTurretTests
    {
        private const float Precision = 1e-4f;

        [Fact]
        public void TheAgreedMount()
        {
            Assert.Equal("Nose Turret", NoseTurret.SetName);
            Assert.Equal("12.7mmRotaryTurret", NoseTurret.SourceKey);
            Assert.StartsWith(Ah90Spec.JsonKey + "_", NoseTurret.Key);
            Assert.NotEqual(NoseTurret.SourceKey, NoseTurret.Key);
            // The Ibis's 12.7 mm door gun (game files, 0.34.6); the VL-49's turret has 0.1.
            Assert.Equal(0.05f, NoseTurret.Rcs);
            Assert.True(NoseTurret.FittedByDefault);
        }

        [Fact]
        public void ANewSetFirstInTheMenu()
        {
            Assert.Equal(0, NoseTurret.SetPosition);
            Assert.DoesNotContain(NoseTurret.SetName, WeaponTable.FuselageSets);
            Assert.DoesNotContain(NoseTurret.SetName, WeaponTable.RemovedSets);
        }

        [Fact]
        public void CannotHitTheHelicopter()
        {
            // Everything of the helicopter lies behind or above the turret:
            // the front half below the horizon is all it may cover.
            Assert.InRange(NoseTurret.TraverseLimit, 1f, 90f);
            Assert.True(NoseTurret.RearExclusionAngle >= 90f);
            Assert.True(NoseTurret.TraverseLimit + NoseTurret.RearExclusionAngle <= 180f);
        }

        [Fact]
        public void SafeWithTheGearDown()
        {
            Assert.True(NoseTurret.GearSafety);
        }

        [Fact]
        public void ThirtyCentimetresFurtherBackAndClearOfTheExtendedGear()
        {
            Assert.Equal(5.9f - 0.3f, NoseTurret.Z, Precision);
            Assert.InRange(NoseTurret.AheadOfNoseGear, 1.4f, 2.4f);
            // The turret body never reaches the extended nose wheel; the barrel
            // cannot swing back to it (TraverseLimit).
            Assert.True(NoseTurret.GapToNoseWheel > 0.5f);
        }

        [Fact]
        public void RecessedButNotIntoTheCockpit()
        {
            Assert.True(NoseTurret.MountY > NoseTurret.HullUndersideY);
            Assert.True(NoseTurret.MountY <= NoseTurret.CockpitFloorY);
            Assert.Equal(-1.942f, NoseTurret.MountY, Precision);
            Assert.Equal(-2.589f, NoseTurret.TurretBottomY, Precision);
            // Seb accepted 0.19 m below the nose wheel's ground line.
            Assert.True(NoseTurret.GroundClearance >= 0.15f);
        }

        [Fact]
        public void LoadoutsGetTheTurretFirst()
        {
            // The AH-90's default loadout after the removals: 5 sets.
            string[] five = { "AGM1_quad", "AGM1_quad", null, "AGM1_rotaryLauncher_UtilityHelo1", "UGV1_grenadex1" };
            Assert.Equal(new[] { NoseTurret.Key }.Concat(five), NoseTurret.Inserted(five, 5, 0, NoseTurret.Key));
            // Shorter lists are padded first, so every entry keeps its set.
            Assert.Equal(new[] { "t", "a", null, null }, NoseTurret.Inserted(new[] { "a" }, 3, 0, "t"));
            Assert.Equal(new string[] { "t", null, null }, NoseTurret.Inserted<string>(null, 2, 0, "t"));
        }

        [Fact]
        public void CargoBayExclusionsMoveUpWithTheirSets()
        {
            // After the removals: 2 Cargo Bay (excludes 3, 4), 3 and 4 (exclude 2).
            Assert.Equal(new byte[] { 4, 5 }, NoseTurret.ExclusionsAfterInsert(new byte[] { 3, 4 }, 0));
            Assert.Equal(new byte[] { 3 }, NoseTurret.ExclusionsAfterInsert(new byte[] { 2 }, 0));
            Assert.Empty(NoseTurret.ExclusionsAfterInsert(null, 0));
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
