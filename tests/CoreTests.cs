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
            // 72 since 0.11.0 (Seb, 2026-12-07).
            Assert.Equal(72, Ah90Spec.Flares);
            Assert.Equal(4, Ah90Spec.LaserTargets);
            // The Chicane's: 300 kJ capacitor + 100 kJ from its Radar ECM (game files, 0.34.6).
            Assert.Equal(300f + 100f, Ah90Spec.CapacitorKJ);
        }

        // Seb's encyclopedia text (2026-12-07), no longer the placeholder.
        [Fact]
        public void EncyclopediaText()
        {
            Assert.StartsWith("The AH-90 grew out of the increasing demands placed on the Ibis", Ah90Spec.Description);
            Assert.EndsWith("while keeping parts commonality with the legacy platform.", Ah90Spec.Description);
            // Seb's rewording of 0.12.0.
            Assert.Contains("The Imp carries heavier ordnance, integrated ECM and accepts new modules", Ah90Spec.Description);
            Assert.DoesNotContain("  ", Ah90Spec.Description);
        }

        // Seb, 2026-12-07: 500 kg over the UH-90 for the built-in jammer
        // (0.11.3), 800 kg since 0.12.0.
        [Fact]
        public void EightHundredKilosHeavierThanTheUh90()
        {
            Assert.Equal(800f, Ah90Spec.ExtraEmptyMassKg);
            Assert.Equal(8100f, Ah90Spec.Uh90EmptyMassKg + Ah90Spec.ExtraEmptyMassKg);
        }

        // Seb, 2026-12-07 (0.12.0): optical sensor 1.5 -> 2.
        [Fact]
        public void SeesFurther()
        {
            Assert.Equal(1.5f, Ah90Spec.Uh90Magnification);
            Assert.Equal(2.0f, Ah90Spec.Magnification);
        }

        // E5: the door gunner seats are the cabin's last of four sub-meshes.
        [Fact]
        public void GunnerSeatsAreTheCabinsLastSubMesh()
        {
            Assert.Equal("fuelTank_F/fuselage_F", Ah90Spec.CabinPath);
            Assert.Equal(4, Ah90Spec.CabinMaterials);
            Assert.Equal("utilityHelo1_attachments", Ah90Spec.SeatMaterial);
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
                "AGM_heavyx2", "Rocket2_4Podx3", "RocketPod1_triple", "AShM1_single",
                "AShM2_double", "IRMS1_triple", "AAM3_double", "AGM_heavy_single", "AShM2_single",
                "AAM3_single", "AAM1_single", "AGM1_triple",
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
                // AGM-68 x1 and AGM-99 x1 (game files, 0.34.6), 0.12.0.
                "AGM_heavy_single", "AShM2_single",
                // IRM-S2 x1, MMR-S3 x1, AGM-48 x3 (NO-Companion export and
                // game files, 0.34.6), 0.13.0.
                "AAM3_single", "AAM1_single", "AGM1_triple",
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
            Assert.Equal(IbisFuselage.Where(k => k != "ECMPod1").Concat(WeaponTable.FuselageAdditions)
                .Append("AH90_AGM_scanner1_triple"), options);
            // With the game's "empty" entry the menu shows 21; the EA-12's
            // wing pylons show 24 without scrolling.
            Assert.Equal(20, options.Count);
            // AGM-48 x4 is off the pylons since 0.11.0 (Seb, 2026-12-07).
            Assert.DoesNotContain("AGM1_quad", options);
        }

        // Seb, 2026-12-15: Eyeball Mk.II x3 on the AGM-48 x3 rack, named like
        // the EA-12's own racks (EA12_AShM3_double): prefix, the missile's
        // family from the game key, the count.
        [Fact]
        public void EyeballTripleOnTheAgm48TripleRack()
        {
            SwappedMount eyeball = Assert.Single(WeaponTable.SwappedMounts);
            Assert.Equal("AH90_AGM_scanner1_triple", eyeball.Key);
            Assert.Equal(("AGM1_triple", "AGM_scanner1_double_compact", "AGM1_triple"),
                (eyeball.RackKey, eyeball.MissileKey, eyeball.RoundValuesKey));
            // One Eyeball per round of the rack, where the AGM-48 sat.
            Assert.Equal(0, eyeball.Rounds);
            Assert.Equal((0f, 0f, 0f), (eyeball.OutwardX, eyeball.Y, eyeball.Z));
        }

        // The vanilla check reads FuselageAdditions before the build, when the
        // mod's own keys do not exist yet; they would show up as a change.
        [Fact]
        public void OwnRacksAreOfferedButNotAmongTheGamesAdditions()
        {
            foreach (SwappedMount m in WeaponTable.SwappedMounts)
            {
                Assert.StartsWith("AH90_", m.Key);
                Assert.DoesNotContain(m.Key, WeaponTable.FuselageAdditions);
                Assert.Contains(m.Key, WeaponTable.FuselageOptions(IbisFuselage));
                foreach (string source in new[] { m.RackKey, m.MissileKey, m.RoundValuesKey })
                    Assert.DoesNotContain("AH90_", source);
            }
        }

        [Fact]
        public void EveryOwnKeyIsUnique()
        {
            string[] own = WeaponTable.SwappedMounts.Select(m => m.Key).Append(ChinTurret.Key).Append(RotaryLauncher.Key).ToArray();
            Assert.Equal(own.Length, own.Distinct().Count());
        }

        [Fact]
        public void AnAdditionTheGameAlreadyOffersIsNotListedTwice()
        {
            List<string> options = WeaponTable.FuselageOptions(new[] { "RocketPod1_triple", "ECMPod1" });
            Assert.Equal(1, options.Count(k => k == "RocketPod1_triple"));
        }

        // Seb, 2026-12-07: IRM-S1 x3 on the left pylon, AGR-18 Lynchpin x21
        // (three pods, Seb's "Lynchpin x3") on the right.
        [Fact]
        public void DefaultsPerSideAndTheEcmPodIsReplacedInLoadouts()
        {
            Assert.Equal(new[] { "IRMS1_triple", "RocketPod1_triple" }, WeaponTable.FuselageDefaults);
            Assert.Equal(WeaponTable.FuselageSets.Length, WeaponTable.FuselageDefaults.Length);
            foreach (string key in WeaponTable.FuselageDefaults) Assert.Contains(key, WeaponTable.FuselageOptions(IbisFuselage));
            Assert.Contains(WeaponTable.EcmPodReplacement, WeaponTable.FuselageOptions(IbisFuselage));
            // The Ibis's "Gunship" AI loadout, after removing door guns and hook.
            // Since 0.11.0 the AI carries AGR-18 Lynchpin x21 there (Seb).
            Assert.Equal("RocketPod1_triple", WeaponTable.EcmPodReplacement);
            Assert.Equal(new[] { "Gunpod_25mm_flex", "RocketPod1_triple", null, "AGM1_rotaryLauncher_UtilityHelo1", null },
                WeaponTable.WithoutRemovedOptions(
                    new[] { "Gunpod_25mm_flex", "ECMPod1", null, "AGM1_rotaryLauncher_UtilityHelo1", null },
                    WeaponTable.EcmPodReplacement));
        }

        [Fact]
        public void NothingNuclear()
        {
            foreach (string key in WeaponTable.FuselageAdditions.Concat(WeaponTable.FuselageDefaults).Append(RotaryLauncher.Key)
                         .Concat(WeaponTable.SwappedMounts.SelectMany(m => new[] { m.Key, m.RackKey, m.MissileKey })))
            {
                foreach (string marker in new[] { "nuclear", "Nuke", "20kt", "Genie" })
                    Assert.DoesNotContain(marker, key, System.StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    public class MountMathTests
    {
        private const float Precision = 1e-6f;

        [Fact]
        public void PerRoundIsTheGamesFormula()
        {
            // (RCS - emptyRCS) / ammo, as WeaponMount.GetRCSPerRound.
            Assert.Equal(0.004f, MountMath.PerRound(0.01f, 0.002f, 2), Precision);
            Assert.Equal(0f, MountMath.PerRound(0.2f, 0.02f, 0));
        }

        // Game files (0.34.6): AGM1_triple has RCS 0.012 / empty 0.002, drag
        // 0.18 / empty 0.01, empty mass 0 and empty cost 0.02. An Eyeball
        // weighs 50 kg and costs 0.09, like an AGM-48.
        [Fact]
        public void EyeballTripleMatchesTheAgm48Triple()
        {
            Assert.Equal(0.012f, MountMath.Loaded(0.002f, MountMath.PerRound(0.012f, 0.002f, 3), 3), Precision);
            Assert.Equal(0.18f, MountMath.Loaded(0.01f, MountMath.PerRound(0.18f, 0.01f, 3), 3), Precision);
            Assert.Equal(150f, MountMath.Loaded(0f, 50f, 3), Precision);
            Assert.Equal(0.29f, MountMath.Cost(0.02f, 0.09f, 3), Precision);
        }

        // The same values on the Eyeball's own double rack: what the game
        // prices an Eyeball x2 at (0.04 + 2 x 0.09).
        [Fact]
        public void CostIsTheRackPlusEveryRound()
        {
            Assert.Equal(0.22f, MountMath.Cost(0.04f, 0.09f, 2), Precision);
            Assert.Equal(0.01f, MountMath.Cost(0.01f, 0.18f, 0), Precision);
        }

        [Fact]
        public void OutwardMovesAwayFromTheCentreLine()
        {
            Assert.Equal(0.3f, MountMath.Outward(0.2f, 0.1f), Precision);
            Assert.Equal(-0.3f, MountMath.Outward(-0.2f, 0.1f), Precision);
            Assert.Equal(0f, MountMath.Outward(0f, 0.1f));
        }

        [Fact]
        public void CentreIsTheMeanOfTheRounds()
        {
            Assert.Equal(0f, MountMath.Centre(-0.239f, 0f, 0.239f), Precision);
            Assert.Equal(0f, MountMath.Centre());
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
    // copy with the door gun's RCS, preselected; 0.4.0: first in the menu,
    // cannot hit the helicopter; 0.5.0: "Chin Turret" like the Chicane's,
    // 2000 rounds, the 0.4.0 position kept as the alternate; 0.6.0: ahead of
    // the nose gear well, no gear safety or stowing (vanilla again); 0.7.0:
    // 30 cm forward and 18 cm down, under the small cockpit part; 0.8.0 to
    // 0.9.1: 10 cm back and 7 cm up from there.
    public class ChinTurretTests
    {
        private const float Precision = 1e-4f;

        public static IEnumerable<object[]> Placements()
        {
            yield return new object[] { ChinTurret.Tuned };
            yield return new object[] { ChinTurret.UnderCockpitPart };
            yield return new object[] { ChinTurret.AheadOfGearWell };
            yield return new object[] { ChinTurret.Alternate };
        }

        [Fact]
        public void TheAgreedMount()
        {
            Assert.Equal("Chin Turret", ChinTurret.SetName);
            Assert.Equal("12.7mmRotaryTurret", ChinTurret.SourceKey);
            Assert.Equal("AH90_12.7mmRotaryTurret", ChinTurret.Key);
            // The Ibis's 12.7 mm door gun (game files, 0.34.6); the VL-49's turret has 0.1.
            Assert.Equal(0.05f, ChinTurret.Rcs);
            Assert.True(ChinTurret.FittedByDefault);
        }

        [Fact]
        public void TwoThousandRoundsAndThePlainName()
        {
            Assert.Equal(2000, ChinTurret.Rounds);
            // The weapon's name (WeaponInfo.weaponName), without the game's "(1000 rounds)".
            Assert.Equal("12.7mm Rotary Machine Gun", ChinTurret.MountName);
            Assert.DoesNotContain("rounds", ChinTurret.MountName);
            // 90 kg empty + 2000 x 0.12 kg, what the gun puts on the helicopter in flight.
            Assert.Equal(330f, ChinTurret.LoadedMass, 1e-3f);
        }

        [Fact]
        public void ANewSetFirstInTheMenu()
        {
            Assert.Equal(0, ChinTurret.SetPosition);
            Assert.DoesNotContain(ChinTurret.SetName, WeaponTable.FuselageSets);
            Assert.DoesNotContain(ChinTurret.SetName, WeaponTable.RemovedSets);
        }

        [Fact]
        public void CannotHitTheHelicopter()
        {
            // Everything of the helicopter lies behind or above the turret.
            // Up to 100 degrees to either side was checked against the hull
            // meshes (0.12.0): the bullet path stays at least 0.34 m off the
            // helicopter. The rear exclusion closes everything beyond.
            Assert.InRange(ChinTurret.TraverseLimit, 1f, 100f);
            Assert.True(ChinTurret.RearExclusionAngle >= 80f);
            Assert.True(ChinTurret.TraverseLimit + ChinTurret.RearExclusionAngle <= 180f);
        }

        // Seb, 2026-12-07: the picture of the Chicane's chin gun ("30mm HE
        // x750", game files 0.34.6) in the loadout menu (0.11.1) and the HUD
        // (0.11.2), only the picture.
        [Fact]
        public void ShowsTheChicaneChinGunPicture()
        {
            Assert.Equal("turret_30mmHE_750", ChinTurret.PictureFrom);
            Assert.NotEqual(ChinTurret.SourceKey, ChinTurret.PictureFrom);
        }

        // Seb, 2026-12-07 (0.12.0): 10 degrees further back on both sides, and
        // 10 degrees higher straight ahead by tilting the VL-49's cone.
        [Fact]
        public void TurnsFurtherBackAndAimsHigherAhead()
        {
            Assert.Equal(100f, ChinTurret.TraverseLimit);
            Assert.Equal(80f, ChinTurret.RearExclusionAngle);
            Assert.Equal(180f, ChinTurret.TraverseLimit + ChinTurret.RearExclusionAngle);
            Assert.Equal(15f, ChinTurret.ConeTilt);
            Assert.Equal(15f, ChinTurret.MaxElevation);
        }

        [Theory]
        [InlineData(0f, 5f, 15f)]
        [InlineData(30f, 4.33f, 13.06f)]
        [InlineData(60f, 2.50f, 7.63f)]
        [InlineData(90f, 0f, 0f)]
        [InlineData(100f, -0.87f, -2.66f)]
        public void UpwardLimitPerAngle(float azimuth, float vl49, float ah90)
        {
            Assert.Equal(vl49, ChinTurret.UpwardLimit(azimuth, ChinTurret.VanillaConeTilt), 2);
            Assert.Equal(ah90, ChinTurret.UpwardLimit(azimuth), 2);
            Assert.Equal(ChinTurret.UpwardLimit(-azimuth), ChinTurret.UpwardLimit(azimuth), 4);
        }

        // Seb, 2026-12-07 (0.11.0): 10 degrees less far down than the VL-49's -45.
        [Fact]
        public void AimsTenDegreesLessFarDown()
        {
            Assert.Equal(-45f, ChinTurret.VanillaMinElevation);
            Assert.Equal(-35f, ChinTurret.MinElevation);
        }

        [Fact]
        public void TheTunedSpotIsTheOneInUse()
        {
            Assert.Same(ChinTurret.Tuned, ChinTurret.Placement);
            // 10 cm back and 7 cm up from 0.7.0 (0.8.0: +5 cm, 0.9.0: +5 cm, 0.9.1: -3 cm).
            Assert.Equal(ChinTurret.UnderCockpitPart.Z - 0.10f, ChinTurret.Tuned.Z, Precision);
            Assert.Equal(ChinTurret.UnderCockpitPart.MountY + 0.07f, ChinTurret.Tuned.MountY, 2e-3f);
            // The top stays well below the cabin floor there (about -1.5).
            Assert.True(ChinTurret.Tuned.MountY < ChinTurret.Tuned.CockpitInteriorLowY - 0.3f);
            Assert.True(ChinTurret.Tuned.FrontEdgeZ < 5.603f);
            Assert.True(ChinTurret.Tuned.RearEdgeZ > ChinTurret.GearWellLipZ + 0.15f);
            // How far the top reaches past the cockpit part's bottom.
            Assert.Equal(0.058f, ChinTurret.Tuned.MountY - ChinTurret.CockpitPartLowY, 2e-3f);
        }

        [Fact]
        public void ThePlacementOf070StaysAvailable()
        {
            // 30 cm forward of and 18 cm lower than 0.6.0, which clipped into
            // the opening nose gear hatch.
            Assert.Equal(ChinTurret.AheadOfGearWell.Z + 0.30f, ChinTurret.UnderCockpitPart.Z, Precision);
            Assert.Equal(ChinTurret.AheadOfGearWell.MountY - 0.18f, ChinTurret.UnderCockpitPart.MountY, Precision);
            Assert.True(ChinTurret.UnderCockpitPart.RearEdgeZ > ChinTurret.GearWellLipZ + 0.25f);
            // Still behind 0.5.0's front edge (z 5.603), which blocked the sensor.
            Assert.True(ChinTurret.UnderCockpitPart.FrontEdgeZ < 5.603f);
            // The cockpit part lies above the footprint: the top stays below it.
            Assert.True(ChinTurret.UnderCockpitPart.MountY < ChinTurret.CockpitPartLowY);
            Assert.Equal(0f, ChinTurret.UnderCockpitPart.AcceptedCockpitPartCut);
        }

        [Fact]
        public void TheEarlierPlacementsStayAvailable()
        {
            Assert.True(ChinTurret.AheadOfGearWell.FrontEdgeZ < ChinTurret.CockpitPartRearZ);
            Assert.True(ChinTurret.AheadOfGearWell.RearEdgeZ > ChinTurret.GearWellLipZ - 0.03f);
            Assert.Equal(5.60f, ChinTurret.Alternate.Z, Precision);
        }

        [Theory]
        [MemberData(nameof(Placements))]
        public void PlacementRules(TurretPlacement p)
        {
            // Set into the hull, but nothing shows in the cockpit.
            Assert.True(p.MountY > p.HullUndersideY);
            Assert.True(p.MountY <= p.CockpitInteriorLowY);
            // Clear of the small cockpit part reaching down at z 5.145-5.194:
            // entirely in front of it, behind it or below it.
            Assert.True(p.RearEdgeZ > ChinTurret.CockpitPartFrontZ || p.FrontEdgeZ < ChinTurret.CockpitPartRearZ
                || p.MountY <= ChinTurret.CockpitPartLowY + p.AcceptedCockpitPartCut + 1e-3f);
            // Never in the way of the nose wheel, extended or retracted, and
            // clear of the ground (Seb accepted about 0.09 m in 0.7.0).
            Assert.True(p.GapToNoseWheel > 0.25f);
            Assert.True(p.RearEdgeZ - ChinTurret.RetractedWheelFrontZ > 0.25f);
            Assert.True(p.GroundClearance >= 0.08f);
        }

        [Fact]
        public void TheNumbersOfBothPlacements()
        {
            Assert.Equal(-1.966f, ChinTurret.Tuned.MountY, Precision);
            Assert.Equal(-2.613f, ChinTurret.Tuned.TurretBottomY, Precision);
            Assert.Equal(-2.036f, ChinTurret.UnderCockpitPart.MountY, Precision);
            Assert.Equal(-2.683f, ChinTurret.UnderCockpitPart.TurretBottomY, Precision);
            Assert.Equal(-1.856f, ChinTurret.AheadOfGearWell.MountY, Precision);
            Assert.Equal(-2.503f, ChinTurret.AheadOfGearWell.TurretBottomY, Precision);
            Assert.True(ChinTurret.AheadOfGearWell.GroundClearance > 0.27f);
            Assert.Equal(-1.942f, ChinTurret.Alternate.MountY, Precision);
            Assert.Equal(-2.589f, ChinTurret.Alternate.TurretBottomY, Precision);
        }

        [Fact]
        public void LoadoutsGetTheTurretFirst()
        {
            // The AH-90's default loadout after the removals: 5 sets.
            string[] five = { "AGM1_quad", "AGM1_quad", null, "AGM1_rotaryLauncher_UtilityHelo1", "UGV1_grenadex1" };
            Assert.Equal(new[] { ChinTurret.Key }.Concat(five), ChinTurret.Inserted(five, 5, 0, ChinTurret.Key));
            // Shorter lists are padded first, so every entry keeps its set.
            Assert.Equal(new[] { "t", "a", null, null }, ChinTurret.Inserted(new[] { "a" }, 3, 0, "t"));
            Assert.Equal(new string[] { "t", null, null }, ChinTurret.Inserted<string>(null, 2, 0, "t"));
        }

        [Fact]
        public void CargoBayExclusionsMoveUpWithTheirSets()
        {
            // After the removals: 2 Cargo Bay (excludes 3, 4), 3 and 4 (exclude 2).
            Assert.Equal(new byte[] { 4, 5 }, ChinTurret.ExclusionsAfterInsert(new byte[] { 3, 4 }, 0));
            Assert.Equal(new byte[] { 3 }, ChinTurret.ExclusionsAfterInsert(new byte[] { 2 }, 0));
            Assert.Empty(ChinTurret.ExclusionsAfterInsert(null, 0));
        }
    }

    // Seb, 2026-12-07: the UH-90's 12-round AGM-48 launcher made twice as
    // long, with a second chute and hatch on the right, in the "Mission Bay".
    public class RotaryLauncherTests
    {
        // The AH-90's sets after the door guns and the hook are gone, before
        // the chin turret goes in front: 0 Left Fuselage Pylon, 1 Right
        // Fuselage Pylon, 2 Cargo Bay, 3 Cargo Bay (Front), 4 Cargo Bay (Rear).
        private const int Mission = 2, Front = 3, Rear = 4;

        [Fact]
        public void TheAgreedMount()
        {
            Assert.Equal("AGM1_rotaryLauncher_UtilityHelo1", RotaryLauncher.SourceKey);
            Assert.Equal("AH90_AGM1_rotaryLauncherx24", RotaryLauncher.Key);
            Assert.StartsWith("AH90_", RotaryLauncher.Key);
            Assert.Equal("AGM-48 x24", RotaryLauncher.MountName);
            Assert.Equal(24, RotaryLauncher.Rounds);
            Assert.Equal(2 * RotaryLauncher.SourceRounds, RotaryLauncher.Rounds);
        }

        // The UH-90's launcher: 150 kg empty, 750 kg with 12 AGM-48 (game
        // files, 0.34.6). Two drums and 24 missiles.
        [Fact]
        public void TwiceTheMass()
        {
            Assert.Equal(750f, RotaryLauncher.SourceEmptyMass + RotaryLauncher.SourceRounds * RotaryLauncher.MissileMass);
            Assert.Equal(300f, RotaryLauncher.EmptyMass);
            Assert.Equal(1500f, RotaryLauncher.LoadedMass);
        }

        [Fact]
        public void TheLargeCargoBayIsTheMissionBay()
        {
            Assert.Equal("Cargo Bay", RotaryLauncher.CargoBaySet);
            // "Mission Bay" in 0.10.x; "Weapon Bay" with only empty and the
            // launcher since 0.11.0 (Seb).
            Assert.Equal("Weapon Bay", RotaryLauncher.MissionBayName);
            Assert.Equal("Cargo Bay (Front)", RotaryLauncher.FrontBaySet);
            Assert.Equal("Cargo Bay (Rear)", RotaryLauncher.RearBaySet);
        }

        [Fact]
        public void RightFirstThenAlternating()
        {
            List<(LauncherSide Side, int N)> order = RotaryLauncher.LaunchOrder();
            Assert.Equal(24, order.Count);
            for (int i = 0; i < order.Count; i++)
            {
                Assert.Equal(i % 2 == 0 ? LauncherSide.Right : LauncherSide.Left, order[i].Side);
                Assert.Equal(i / 2, order[i].N);
            }
        }

        // The game sorts by priority, so every missile needs its own, and the
        // pylon racks' AGM-48 (priority 0, game files 0.34.6) go before the bay.
        [Fact]
        public void PrioritiesAreDistinctAndAfterThePylons()
        {
            var all = Enumerable.Range(0, RotaryLauncher.PerSide)
                .SelectMany(n => new[] { RotaryLauncher.Priority(LauncherSide.Right, n), RotaryLauncher.Priority(LauncherSide.Left, n) })
                .ToList();
            Assert.Equal(24, all.Distinct().Count());
            Assert.True(all.Min() > 0);
            // Weapon positions only break ties (WeaponStation.SortWeapons:
            // squared distance x 0.001 minus priority), so neighbours must be
            // a whole step apart.
            Assert.Equal(1, RotaryLauncher.Priority(LauncherSide.Left, 0) - RotaryLauncher.Priority(LauncherSide.Right, 0));
        }

        // The Ibis's "Gunship" AI loadout, after door guns and hook are gone
        // and the ECM pod is replaced.
        [Fact]
        public void TheAiGunshipGetsTheLongLauncher()
        {
            var gunship = new List<string> { "Gunpod_25mm_flex", "RocketPod1_triple", null, RotaryLauncher.SourceKey, null };
            Assert.Equal(new[] { "Gunpod_25mm_flex", "RocketPod1_triple", RotaryLauncher.Key, null, null },
                RotaryLauncher.WithLongLauncher(gunship, k => k == RotaryLauncher.SourceKey, RotaryLauncher.Key, Mission, Front, Rear));
        }

        // The Weapon Bay excludes both small bays, so they are emptied too.
        [Fact]
        public void TheRearBayIsEmptiedWithIt()
        {
            var loadout = new List<string> { "IRMS1_double", "RocketPod1_triple", null, RotaryLauncher.SourceKey, "UGV1_grenadex1" };
            Assert.Equal(new[] { "IRMS1_double", "RocketPod1_triple", RotaryLauncher.Key, null, null },
                RotaryLauncher.WithLongLauncher(loadout, k => k == RotaryLauncher.SourceKey, RotaryLauncher.Key, Mission, Front, Rear));
        }

        [Fact]
        public void OtherAiLoadoutsStay()
        {
            var rearming = new List<string> { "IRMS1_double", "RocketPod1_triple", "MunitionsPallet1x1", null, null };
            Assert.Equal(rearming,
                RotaryLauncher.WithLongLauncher(rearming, k => k == RotaryLauncher.SourceKey, RotaryLauncher.Key, Mission, Front, Rear));
        }

        // The UH-90's AI loadouts with pallets in the large bay (game files,
        // 0.34.6); off since 0.11.0 (Seb), the bay no longer carries pallets.
        // 0.35's "Troops" is off as well (Seb, 2026-12-18).
        [Fact]
        public void TheSupplyRunsAndTroopsAreOff()
        {
            Assert.Equal(new[] { "Vehicle Rearming", "Naval Rearming", "Troops" }, RotaryLauncher.DisabledAiLoadouts);
            Assert.DoesNotContain("Gunship", RotaryLauncher.DisabledAiLoadouts);
        }

        [Fact]
        public void SidePartsAreTheUh90s()
        {
            Assert.Equal("fuselage_L/AGMPanel_L", RotaryLauncher.LeftPanel);
            Assert.Equal("fuselage_R/slidingDoor_R", RotaryLauncher.RightDoor);
            Assert.Equal("fuselage_R/AGMPanel_R", RotaryLauncher.RightPanel);
            // The parts LauncherDoors looks up by name, and their children.
            Assert.Equal(("fuselage_L", "slidingDoor_L", "AGMPanel_L"),
                (RotaryLauncher.LeftPart, RotaryLauncher.LeftDoorName, RotaryLauncher.LeftPanelName));
            Assert.Equal(("fuselage_R", "slidingDoor_R", "AGMPanel_R"),
                (RotaryLauncher.RightPart, RotaryLauncher.RightDoorName, RotaryLauncher.RightPanelName));
        }

        // The mirrored drum hides inside the original; the rear drums' chutes
        // (1.315 m from the centre) end inside the rear hull wall (outer skin
        // about 1.30, inner face about 1.18 to 1.26; game files, 0.34.6).
        [Fact]
        public void CopiesStayInsideTheHull()
        {
            Assert.InRange(RotaryLauncher.MirrorShrink, 0.99f, 0.999f);
            Assert.InRange(RotaryLauncher.MirrorShrinkLength, 0.99f, 0.999f);
            Assert.InRange(1.315f * RotaryLauncher.RearNarrow, 1.18f, 1.29f);
        }

        // Since game 0.35 the UH-90's large bay carries one cargo mount with
        // its units; the Weapon Bay offers only empty and the launcher.
        [Fact]
        public void TheWeaponBayKeepsOnlyWhatItOffers()
        {
            System.Func<string, bool> offered = k => k == null || k == RotaryLauncher.Key;
            var rearming = new List<string> { "IRMS1_double", "RocketPod1_triple", "UnitCargo", null, null };
            Assert.Equal(new[] { "IRMS1_double", "RocketPod1_triple", null, null, null },
                RotaryLauncher.WithoutUnoffered(rearming, Mission, offered));
            var gunship = new List<string> { "Gunpod_25mm_flex", "RocketPod1_triple", RotaryLauncher.Key, null, null };
            Assert.Equal(gunship, RotaryLauncher.WithoutUnoffered(gunship, Mission, offered));
            Assert.Equal(new[] { "a" }, RotaryLauncher.WithoutUnoffered(new[] { "a" }, Mission, offered));
        }

        // The UH-90's AI loadouts in game 0.35 (game files), after door guns
        // and hook are gone, the ECM pod is replaced and the long launcher is
        // in. "Troops" and "Repair" are new in 0.35; "Vehicle Rearming" and
        // "UGV Mixed" are already off in the game itself. "Troops" is off by
        // name (Seb), "Repair" by its cargo in the Weapon Bay.
        [Theory]
        [InlineData("Gunship", "Gunpod_25mm_flex", RotaryLauncher.Key, null, null, false)]
        [InlineData("Troops", "Gunpod_25mm_flex", RotaryLauncher.Key, null, null, true)]
        [InlineData("Vehicle Rearming", "IRMS1_double", "UnitCargo", null, null, true)]
        [InlineData("Naval Rearming", "IRMS1_double", "UnitCargo", null, null, true)]
        [InlineData("UGV Mixed", "IRMS1_double", null, "UnitCargo", "UnitCargo", false)]
        [InlineData("Repair", "IRMS1_double", "UnitCargo", null, null, true)]
        public void AiLoadoutsWithCargoInTheWeaponBayAreOff(string name, string left, string bay, string front, string rear, bool off)
        {
            var loadout = new List<string> { left, "RocketPod1_triple", bay, front, rear };
            Assert.Equal(off, RotaryLauncher.AiLoadoutOff(name, loadout, Mission, k => k == null || k == RotaryLauncher.Key));
        }

        [Fact]
        public void TroopsIsOff()
        {
            // 0.35's "Troops": the UH-90's launcher in front, eight troops in
            // the rear bay. Rebuilt like "Gunship" it would be a second Gunship
            // without its troops; Seb switched it off instead (2026-12-18).
            var troops = new List<string> { "Gunpod_25mm_flex", "RocketPod1_triple", null, RotaryLauncher.SourceKey, "Troopsx8_UtilityHelo1_R" };
            List<string> rebuilt = RotaryLauncher.WithLongLauncher(troops, k => k == RotaryLauncher.SourceKey, RotaryLauncher.Key, Mission, Front, Rear);
            Assert.Equal(new[] { "Gunpod_25mm_flex", "RocketPod1_triple", RotaryLauncher.Key, null, null }, rebuilt);
            Assert.True(RotaryLauncher.AiLoadoutOff("Troops", rebuilt, Mission, k => k == null || k == RotaryLauncher.Key));
        }

        [Fact]
        public void TheHangarDefaultGetsTheLauncherAndEmptySmallBays()
        {
            var ibis = new List<string> { "IRMS1_triple", "RocketPod1_triple", "UnitCargo", RotaryLauncher.SourceKey, "UGV1_grenadex1" };
            Assert.Equal(new[] { "IRMS1_triple", "RocketPod1_triple", RotaryLauncher.Key, null, null },
                RotaryLauncher.WithDefaultBays(ibis, RotaryLauncher.Key, Mission, Front, Rear));
            // Sets the loadout does not reach stay out of it.
            Assert.Equal(new[] { "a", "b", RotaryLauncher.Key }, RotaryLauncher.WithDefaultBays(new[] { "a", "b", "c" }, RotaryLauncher.Key, Mission, Front, Rear));
            Assert.Empty(RotaryLauncher.WithDefaultBays<string>(null, RotaryLauncher.Key, Mission, Front, Rear));
        }
    }

    // Since game 0.35 a loadout is a list of Loadout.Mount, a read-only struct
    // whose default value is the empty mount (MountType.Empty, no weapon). The
    // per-set helpers are generic; these run them with such a struct, so an
    // empty entry is a default struct and not null.
    public class MountListTests
    {
        private readonly struct TestMount
        {
            public readonly string Key;
            public readonly string[] Units;

            public TestMount(string key, params string[] units)
            {
                Key = key;
                Units = units.Length > 0 ? units : null;
            }

            public override string ToString() => Key == null ? "-" : Units != null ? $"{Key}[{string.Join("+", Units)}]" : Key;
        }

        private static TestMount M(string key, params string[] units) => new TestMount(key, units);

        private static string[] Text(IEnumerable<TestMount> mounts) => mounts.Select(m => m.ToString()).ToArray();

        private const int Mission = 2, Front = 3, Rear = 4;

        [Fact]
        public void RemovedSetsTakeTheirMountsAlong()
        {
            var ibis = new[] { M("ECMPod1"), M("ATGM1_quad"), M("Turret_12.7mm_door"), M("UnitCargo", "UGV1"), M(RotaryLauncher.SourceKey), default, M("CargoHook") };
            Assert.Equal(new[] { "ECMPod1", "ATGM1_quad", "UnitCargo[UGV1]", RotaryLauncher.SourceKey, "-" },
                Text(SetIndex.Without(SetIndex.Without(ibis, 2), 5)));
        }

        [Fact]
        public void ShortLoadoutsArePaddedWithEmptyMounts()
        {
            Assert.Equal(new[] { ChinTurret.Key, "a", "-", "-" }, Text(ChinTurret.Inserted(new[] { M("a") }, 3, 0, M(ChinTurret.Key))));
            Assert.Equal(new[] { "-", "a", "b" }, Text(ChinTurret.Inserted(new[] { M("a"), M("b") }, 2, 0, default(TestMount))));
        }

        [Fact]
        public void TheSmallBaysAreEmptiedWithEmptyMounts()
        {
            var gunship = new[] { M("Gunpod_25mm_flex"), M("RocketPod1_triple"), default, M(RotaryLauncher.SourceKey), M("UGV1_grenadex1") };
            Assert.Equal(new[] { "Gunpod_25mm_flex", "RocketPod1_triple", RotaryLauncher.Key, "-", "-" },
                Text(RotaryLauncher.WithLongLauncher(gunship, m => m.Key == RotaryLauncher.SourceKey, M(RotaryLauncher.Key), Mission, Front, Rear)));
        }

        [Fact]
        public void CargoLeavesTheWeaponBay()
        {
            var rearming = new[] { M("IRMS1_double"), M("RocketPod1_triple"), M("UnitCargo", "Ammo", "Fuel"), default, default };
            Assert.Equal(new[] { "IRMS1_double", "RocketPod1_triple", "-", "-", "-" },
                Text(RotaryLauncher.WithoutUnoffered(rearming, Mission, m => m.Key == null || (m.Units == null && m.Key == RotaryLauncher.Key))));
        }

        // The steps the builder takes for the hangar default, in its order:
        // door guns and hook out, fuselage presets, Weapon Bay, chin turret
        // first. One mount per set, as WeaponManager.InitializeWeaponManager
        // and LoadoutSelector.LoadDefaults expect.
        [Fact]
        public void TheHangarDefaultHasOneMountPerSet()
        {
            var ibis = new[] { M("ECMPod1"), M("ATGM1_quad"), M("Turret_12.7mm_door"), M("UnitCargo", "UGV1"), M(RotaryLauncher.SourceKey), M("UGV1_grenadex1"), M("CargoHook") };
            List<TestMount> five = SetIndex.Without(SetIndex.Without(ibis, 2), 5);
            for (int side = 0; side < WeaponTable.FuselageDefaults.Length; side++) five[side] = M(WeaponTable.FuselageDefaults[side]);
            List<TestMount> bays = RotaryLauncher.WithDefaultBays(five, M(RotaryLauncher.Key), Mission, Front, Rear);
            List<TestMount> six = ChinTurret.Inserted(bays, bays.Count, ChinTurret.SetPosition, M(ChinTurret.Key));
            Assert.Equal(new[] { ChinTurret.Key, "IRMS1_triple", "RocketPod1_triple", RotaryLauncher.Key, "-", "-" }, Text(six));
        }
    }

    // E4 (Seb, 2026-12-07): pylon stubs on the UH-90's icon, shape C1 (0.12.2;
    // 0.12.1 had C2, rear 1.5 px longer at the fuselage).
    public class IconStubTests
    {
        [Fact]
        public void TheRightStubMirrorsTheLeft()
        {
            for (int y = 0; y < IconStubs.IconSize; y++)
                for (int x = 0; x < IconStubs.IconSize; x++)
                    Assert.Equal(IconStubs.Coverage(x, y), IconStubs.Coverage(IconStubs.IconSize - 1 - x, y), 4);
        }

        // The fuselage outline pixels (column 52 left, 75 right) are only
        // partly bright; the stubs cover them fully, so no darker seam.
        [Fact]
        public void NoSeamAtTheFuselage()
        {
            for (int y = 28; y <= 38; y++)
            {
                Assert.Equal(1f, IconStubs.Coverage(52, y));
                Assert.Equal(1f, IconStubs.Coverage(53, y));
                Assert.Equal(1f, IconStubs.Coverage(75, y));
            }
            Assert.Equal(0f, IconStubs.Coverage(52, 39));
        }

        [Fact]
        public void RoundedFrontTipAndSweptRear()
        {
            // Outer front corner rounded, the rest of the outer edge straight.
            Assert.InRange(IconStubs.Coverage(41, 28), 0f, 0.5f);
            Assert.Equal(1f, IconStubs.Coverage(41, 32));
            Assert.Equal(1f, IconStubs.Coverage(45, 28));
            // Rear edge: row 37 at the tip, 39 at the fuselage (as on C1).
            Assert.Equal(37f, IconStubs.RearAt(IconStubs.Tip));
            Assert.Equal(39f, IconStubs.RearAt(IconStubs.BodyEdge));
            Assert.Equal(0f, IconStubs.Coverage(42, 38));
            Assert.Equal(0f, IconStubs.Coverage(45, 38));
            Assert.True(IconStubs.Coverage(51, 38) > 0f);
            Assert.Equal(1f, IconStubs.Coverage(51, 37));
        }

        [Fact]
        public void NothingOutsideTheStubs()
        {
            for (int y = 0; y < IconStubs.IconSize; y++)
            {
                Assert.Equal(0f, IconStubs.Coverage(40, y));
                Assert.Equal(0f, IconStubs.Coverage(54, y));
                Assert.Equal(0f, IconStubs.Coverage(64, y));
            }
            for (int x = 0; x < IconStubs.IconSize; x++)
            {
                Assert.Equal(0f, IconStubs.Coverage(x, 27));
                Assert.Equal(0f, IconStubs.Coverage(x, 41));
            }
        }

        // Seb, 2026-12-15: C1v4 is C1 with 2 px more at the rear, moved 2 px
        // forward. The outer edge is two rows longer, the rear edge and its
        // soft pixels are C1's, and the front starts below row 27, where the
        // fuselage beside the stub is a shade darker (198 of 206).
        [Fact]
        public void C1v4IsTwoRowsLongerAtTheFront()
        {
            Assert.Equal(28f, IconStubs.Front);
            Assert.Equal((37f, 39f), (IconStubs.RearAtTip, IconStubs.RearAtBody));
            for (int y = 28; y <= 36; y++) Assert.Equal(1f, IconStubs.Coverage(50, y));
            // The straight part of the outer edge: rows 32 to 36 (C1: 34 to 36).
            Assert.Equal(new[] { 32, 33, 34, 35, 36 },
                Enumerable.Range(0, IconStubs.IconSize).Where(y => IconStubs.Coverage(41, y) == 1f));
            Assert.True(IconStubs.Y0 <= 27);
        }

        [Fact]
        public void TheFuselageStaysAsItIs()
        {
            Assert.Equal(0.8f, IconStubs.Blend(0.8f, 0.8f, 1f));
            Assert.Equal(0.8f, IconStubs.Blend(0.8f, 0.8f, 0.5f));
            Assert.Equal(0.4f, IconStubs.Blend(0f, 0.8f, 0.5f), 4);
        }

        [Fact]
        public void TextureRowsCountFromTheBottom()
        {
            Assert.Equal(127, IconStubs.TextureRow(0, 128));
            Assert.Equal(0, IconStubs.TextureRow(127, 128));
        }
    }

    public class FlareSplitTests
    {
        [Fact]
        public void TheIbisSingleEjectorGetsAll()
        {
            Assert.Equal(new[] { 72 }, FlareSplit.Split(Ah90Spec.Flares, new[] { 64 }));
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
