using System;

namespace BreachProtocol.Core
{
    /// <summary>空间骨架类型；LegacyCenter 保留默认中心平台场地，其余为独立拓扑骨架。</summary>
    public enum ArenaSkeletonKind
    {
        LegacyCenter = 0,
        CrossFireLanes = 1,
        FreightAisles = 2,
        RingPipeGallery = 3,
        LShapeHub = 4,
        SunkenTrench = 5,
        HighlandCommand = 6,
        GateBastion = 7,
        FoundryPit = 8,
        StormGallery = 9,
        MoltenAntechamber = 10,
        CommandGalleryBridge = 11,
        PipeTrenchLane = 12,
        BrokenRailDepot = 13,
        CryoPumpOctagon = 14
    }

    public enum StageLayoutVariant
    {
        Standard = 0,
        Crossfire = 1,
        FreightYard = 2,
        ReactorRing = 3,
        CommandDeck = 4,
        BreacherGate = 5,
        MoltenCore = 6,
        StormDeck = 7,
        SplitBridge = 8,
        CornerFoundry = 9,
        ServiceTrench = 10,
        AegisRing = 11,
        EclipseGate = 12,
        TwinLaneDepot = 13,
        CoolingTowerYard = 14,
        DockPlatform = 15,
        OperationsHub = 16,
        BrokenRailHub = 17,
        CryoPumpRing = 18,
        RadarWell = 19,
        OuterCommandGallery = 20,
        StormCorridor = 21
    }

    public enum StageDeviceEffect
    {
        None = 0,
        JammerPulse = 1,
        SupplyCache = 2,
        CoolantBurst = 3,
        OverdrivePulse = 4,
        BossDisruptor = 5,
        AirdropBeacon = 6,
        ArcDischarge = 7,
        ShieldGenerator = 8,
        NanoRepair = 9,
        BountyScanner = 10
    }

    public enum StageRule
    {
        Standard = 0,
        SupplyHunt = 1,
        AbilitySurge = 2,
        PrecisionTrial = 3,
        UltimateSurge = 4,
        FinalStand = 5
    }

    public enum SupplyUpgradeKind
    {
        Armor = 0,
        Ammo = 1,
        Salvage = 2
    }

    [Serializable]
    public sealed class LootRewardSpec
    {
        public int Credits;
        public int Alloy;
        public int DataCores;
    }

    [Serializable]
    public sealed class StageSpec
    {
        public int Index;
        public string DisplayName;
        public string SectorCode;
        public string Description;
        public bool BossStage;
        public string BossName;
        public float EnemyHealthMultiplier = 1f;
        public float EnemyDamageMultiplier = 1f;
        public float BossHealthMultiplier = 1f;
        public float BossDamageMultiplier = 1f;
        public BossPattern BossPattern = BossPattern.Standard;
        public StageLayoutVariant LayoutVariant = StageLayoutVariant.Standard;
        public ArenaSkeletonKind Skeleton = ArenaSkeletonKind.LegacyCenter;
        public StageDeviceEffect DeviceEffect = StageDeviceEffect.None;
        public StageRule Rule = StageRule.Standard;
        public float AiDifficulty = 1f;
        public WaveSpec[] Waves;
        public LootRewardSpec ClearReward = new LootRewardSpec();

        public int TotalWaves => Waves != null ? Waves.Length : 0;

        public bool IsBossStage => BossStage && !string.IsNullOrEmpty(BossName);
    }

    [Serializable]
    public sealed class SupplyUpgradeSpec
    {
        public SupplyUpgradeKind Kind;
        public string DisplayName;
        public string Description;
        public int MaxLevel = 5;
        public int BaseCostCredits;
        public int CostStepCredits;
        public int BaseCostAlloy;
        public int CostStepAlloy;
        public int BaseCostDataCores;
        public int CostStepDataCores;
        public float BonusPerLevel;
    }

    [Serializable]
    public sealed class HeavyResearchSpec
    {
        public InitialHeavyWeapon Weapon;
        public string DisplayName;
        public string Description;
        public int RequiredStage;
        public int CostCredits;
        public int CostAlloy;
        public int CostDataCores;
    }

    [Serializable]
    public sealed class CampaignSpec
    {
        public string Id;
        public string DisplayName;
        public int BossInterval = 5;
        public float RepeatClearRewardMultiplier = 0.35f;
        public StageSpec[] Stages;
        public SupplyUpgradeSpec[] SupplyUpgrades;
        public HeavyResearchSpec[] HeavyResearch = Array.Empty<HeavyResearchSpec>();

        public int TotalStages => Stages != null ? Stages.Length : 0;

        public StageSpec GetStage(int oneBasedIndex)
        {
            if (Stages == null || Stages.Length == 0)
                return null;
            for (int i = 0; i < Stages.Length; i++)
                if (Stages[i].Index == oneBasedIndex)
                    return Stages[i];
            int arrayIndex = oneBasedIndex - 1;
            return arrayIndex >= 0 && arrayIndex < Stages.Length ? Stages[arrayIndex] : null;
        }

        public SupplyUpgradeSpec GetUpgrade(SupplyUpgradeKind kind)
        {
            if (SupplyUpgrades == null)
                return null;
            for (int i = 0; i < SupplyUpgrades.Length; i++)
                if (SupplyUpgrades[i].Kind == kind)
                    return SupplyUpgrades[i];
            return null;
        }

        public HeavyResearchSpec GetHeavyResearch(InitialHeavyWeapon weapon)
        {
            weapon = HeavyWeaponLoadoutRules.NormalizeSelection(weapon);
            if (weapon == InitialHeavyWeapon.None || HeavyResearch == null)
                return null;
            for (int i = 0; i < HeavyResearch.Length; i++)
                if (HeavyResearch[i] != null && HeavyResearch[i].Weapon == weapon)
                    return HeavyResearch[i];
            return null;
        }
    }
}
