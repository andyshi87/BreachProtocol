using System;
using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    [Serializable]
    public sealed class StageRewardData
    {
        [SerializeField, Min(0)] private int credits;
        [SerializeField, Min(0)] private int alloy;
        [SerializeField, Min(0)] private int dataCores;

        public LootRewardSpec ToSpec()
        {
            return new LootRewardSpec { Credits = credits, Alloy = alloy, DataCores = dataCores };
        }
    }

    [Serializable]
    public sealed class CampaignStageData
    {
        [SerializeField, Min(1)] private int index = 1;
        [SerializeField] private string displayName = "未命名关卡";
        [SerializeField] private string sectorCode = "A-00";
        [SerializeField, TextArea] private string description;
        [SerializeField] private bool bossStage;
        [SerializeField] private string bossName;
        [SerializeField, Min(0.1f)] private float enemyHealthMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float enemyDamageMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float bossHealthMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float bossDamageMultiplier = 1f;
        [SerializeField] private BossPattern bossPattern = BossPattern.Standard;
        [SerializeField] private StageLayoutVariant layoutVariant = StageLayoutVariant.Standard;
        [SerializeField] private ArenaSkeletonKind skeleton = ArenaSkeletonKind.LegacyCenter;
        [SerializeField] private StageDeviceEffect deviceEffect = StageDeviceEffect.None;
        [SerializeField] private StageRule rule = StageRule.Standard;
        [SerializeField, Range(0.5f, 1.5f)] private float aiDifficulty = 1f;
        [SerializeField] private WaveData[] waves = Array.Empty<WaveData>();
        [SerializeField] private StageRewardData clearReward = new StageRewardData();

        public int Index => index;
        public string DisplayName => displayName;
        public bool BossStage => bossStage;
        public string BossName => bossName;
        public float EnemyHealthMultiplier => enemyHealthMultiplier;
        public float EnemyDamageMultiplier => enemyDamageMultiplier;
        public float BossHealthMultiplier => bossHealthMultiplier;
        public float BossDamageMultiplier => bossDamageMultiplier;
        public BossPattern BossPattern => bossPattern;
        public StageLayoutVariant LayoutVariant => layoutVariant;
        public ArenaSkeletonKind Skeleton => skeleton;
        public StageDeviceEffect DeviceEffect => deviceEffect;
        public StageRule Rule => rule;
        public float AiDifficulty => aiDifficulty;
        public WaveData[] Waves => waves;
        public StageRewardData ClearReward => clearReward;

        public StageSpec ToSpec(WaveSpec[] resolvedWaves)
        {
            return new StageSpec
            {
                Index = index,
                DisplayName = displayName,
                SectorCode = sectorCode,
                Description = description,
                BossStage = bossStage,
                BossName = bossName,
                EnemyHealthMultiplier = enemyHealthMultiplier,
                EnemyDamageMultiplier = enemyDamageMultiplier,
                BossHealthMultiplier = bossHealthMultiplier,
                BossDamageMultiplier = bossDamageMultiplier,
                BossPattern = bossPattern,
                LayoutVariant = layoutVariant,
                Skeleton = skeleton,
                DeviceEffect = deviceEffect,
                Rule = rule,
                AiDifficulty = aiDifficulty,
                Waves = resolvedWaves ?? Array.Empty<WaveSpec>(),
                ClearReward = clearReward != null ? clearReward.ToSpec() : new LootRewardSpec()
            };
        }
    }

    [Serializable]
    public sealed class SupplyUpgradeData
    {
        [SerializeField] private SupplyUpgradeKind kind;
        [SerializeField] private string displayName = "补给强化";
        [SerializeField, TextArea] private string description;
        [SerializeField, Min(1)] private int maxLevel = 5;
        [SerializeField, Min(0)] private int baseCostCredits;
        [SerializeField, Min(0)] private int costStepCredits;
        [SerializeField, Min(0)] private int baseCostAlloy;
        [SerializeField, Min(0)] private int costStepAlloy;
        [SerializeField, Min(0)] private int baseCostDataCores;
        [SerializeField, Min(0)] private int costStepDataCores;
        [SerializeField, Min(0f)] private float bonusPerLevel;

        public SupplyUpgradeSpec ToSpec()
        {
            return new SupplyUpgradeSpec
            {
                Kind = kind,
                DisplayName = displayName,
                Description = description,
                MaxLevel = maxLevel,
                BaseCostCredits = baseCostCredits,
                CostStepCredits = costStepCredits,
                BaseCostAlloy = baseCostAlloy,
                CostStepAlloy = costStepAlloy,
                BaseCostDataCores = baseCostDataCores,
                CostStepDataCores = costStepDataCores,
                BonusPerLevel = bonusPerLevel
            };
        }
    }

    [Serializable]
    public sealed class HeavyResearchData
    {
        [SerializeField] private InitialHeavyWeapon weapon;
        [SerializeField] private string displayName = "重武器研发";
        [SerializeField, TextArea] private string description;
        [SerializeField, Min(0)] private int requiredStage;
        [SerializeField, Min(0)] private int costCredits;
        [SerializeField, Min(0)] private int costAlloy;
        [SerializeField, Min(0)] private int costDataCores;

        public HeavyResearchSpec ToSpec()
        {
            return new HeavyResearchSpec
            {
                Weapon = weapon,
                DisplayName = displayName,
                Description = description,
                RequiredStage = requiredStage,
                CostCredits = costCredits,
                CostAlloy = costAlloy,
                CostDataCores = costDataCores
            };
        }
    }

    [CreateAssetMenu(fileName = "CampaignData", menuName = "破阵协议/战役配置")]
    public sealed class CampaignData : ScriptableObject
    {
        [SerializeField] private string id = "outer_ring_campaign";
        [SerializeField] private string displayName = "外环破阵行动";
        [SerializeField, Min(1)] private int bossInterval = 5;
        [SerializeField, Range(0f, 1f)] private float repeatClearRewardMultiplier = 0.35f;
        [SerializeField] private CampaignStageData[] stages = Array.Empty<CampaignStageData>();
        [SerializeField] private SupplyUpgradeData[] supplyUpgrades = Array.Empty<SupplyUpgradeData>();
        [SerializeField] private HeavyResearchData[] heavyResearch = Array.Empty<HeavyResearchData>();

        public CampaignSpec ToSpec()
        {
            StageSpec[] stageSpecs = new StageSpec[stages != null ? stages.Length : 0];
            for (int i = 0; i < stageSpecs.Length; i++)
            {
                CampaignStageData stage = stages[i];
                WaveData[] waveAssets = stage != null ? stage.Waves : null;
                WaveSpec[] waves = new WaveSpec[waveAssets != null ? waveAssets.Length : 0];
                for (int w = 0; w < waves.Length; w++)
                    waves[w] = waveAssets[w] != null ? waveAssets[w].ToSpec() : new WaveSpec();
                stageSpecs[i] = stage != null
                    ? stage.ToSpec(waves)
                    : new StageSpec { Index = i + 1, Waves = waves };
            }

            SupplyUpgradeSpec[] upgradeSpecs = new SupplyUpgradeSpec[supplyUpgrades != null ? supplyUpgrades.Length : 0];
            for (int i = 0; i < upgradeSpecs.Length; i++)
                upgradeSpecs[i] = supplyUpgrades[i] != null ? supplyUpgrades[i].ToSpec() : new SupplyUpgradeSpec();

            HeavyResearchSpec[] researchSpecs =
                new HeavyResearchSpec[heavyResearch != null ? heavyResearch.Length : 0];
            for (int i = 0; i < researchSpecs.Length; i++)
                researchSpecs[i] = heavyResearch[i] != null ? heavyResearch[i].ToSpec() : new HeavyResearchSpec();

            return new CampaignSpec
            {
                Id = id,
                DisplayName = displayName,
                BossInterval = bossInterval,
                RepeatClearRewardMultiplier = repeatClearRewardMultiplier,
                Stages = stageSpecs,
                SupplyUpgrades = upgradeSpecs,
                HeavyResearch = researchSpecs
            };
        }
    }
}
