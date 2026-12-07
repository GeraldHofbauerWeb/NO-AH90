namespace NOAH90.Core
{
    // The AH-90 Imp as Seb specified it on 2026-12-06. Everything not listed
    // here stays as on the vanilla UH-90 Ibis, including the model; changes to
    // the model and the pylons are planned for later versions.
    public static class Ah90Spec
    {
        // Game jsonKeys (game 0.34.6).
        public const string OriginalKey = "UtilityHelo1";  // UH-90 Ibis
        public const string EcmDonorKey = "AttackHelo1";   // SAH-46 Chicane

        public const string JsonKey = "AH90";
        // Mirage prefab hash of the cloned prefab: ASCII "AH90". It must differ
        // from the Ibis's, or clients would spawn an Ibis for it.
        public const int PrefabHash = 0x41483930;

        public const string FullName = "AH-90 Imp";
        public const string ShortName = "AH-90";
        // The encyclopedia text, Seb's (2026-12-07, 0.11.4; second sentence
        // reworded by Seb in 0.12.0).
        public const string Description =
            "The AH-90 grew out of the increasing demands placed on the Ibis in combat missions, including naval operations. " +
            "The Imp carries heavier ordnance, integrated ECM and accepts new modules such as dual rotary AGM launchers, " +
            "while keeping parts commonality with the legacy platform.";

        public const int Rank = 3;
        public const float PriceMillions = 40f;
        // 72 since 0.11.0 (Seb, 2026-12-07); 128 before. The Ibis has 64.
        public const int Flares = 72;
        // Capacitor as the HUD shows it, the same as the Chicane's: 300 kJ
        // plus the 100 kJ its "Radar ECM" adds at spawn (RadarJammer.capacitance).
        // The Ibis has 250 kJ and no ECM.
        public const float CapacitorKJ = 400f;
        public const int LaserTargets = 4;
        // Optical sensor (the root TargetDetector): a target is detected out to
        // its visibility x magnification, capped at the sensor's range. 1.5 on
        // the UH-90 and the Chicane (game files, 0.34.6); 2.0 since 0.12.0 (Seb).
        public const float Uh90Magnification = 1.5f;
        public const float Magnification = 2.0f;
        // E5 (Seb, 0.12.0): the cabin section whose last sub-mesh, under its own
        // material, is the door gunners' double seat with its four posts (game
        // files, 0.34.6). The AH-90 does not draw it.
        public const string CabinPath = "fuelTank_F/fuselage_F";
        public const int CabinMaterials = 4;
        public const string SeatMaterial = "utilityHelo1_attachments";
        // Empty weight over the UH-90's 7300 kg (the sum of its part masses,
        // game files 0.34.6) for the built-in jammer (Seb, 2026-12-07): 500 kg
        // in 0.11.3, 800 kg since 0.12.0. Max weight stays.
        public const float ExtraEmptyMassKg = 800f;
        public const float Uh90EmptyMassKg = 7300f;
    }
}
