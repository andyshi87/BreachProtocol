using System;

namespace BreachProtocol.Core
{
    [Serializable]
    public sealed class CampaignProgress
    {
        public int Version = 1;
        public int HighestUnlockedStage = 1;
        public bool[] StageCleared = Array.Empty<bool>();
        public int Credits;
        public int Alloy;
        public int DataCores;
        public int ArmorLevel;
        public int AmmoLevel;
        public int SalvageLevel;
        public int TotalKills;
        public int BossKills;
        public int CompletedRuns;
        public int HeavyS12Level;
        public int HeavyV4Level;
        public int HeavyAWMLevel;
        public InitialHeavyWeapon InitialHeavy = InitialHeavyWeapon.None;
    }

    public static class CampaignRules
    {
        public const int CurrentVersion = 3;
        public const float SalvageBonusPerLevel = 0.10f;
        public const float ArmorShieldPerLevel = 20f;
        public const float AmmoBonusPerLevel = 0.15f;

        public static string StageRuleLabel(StageRule rule)
        {
            switch (rule)
            {
                case StageRule.SupplyHunt: return "补给争夺";
                case StageRule.AbilitySurge: return "超频回响";
                case StageRule.PrecisionTrial: return "精准试炼";
                case StageRule.UltimateSurge: return "终极涌动";
                case StageRule.FinalStand: return "终局突围";
                default: return "标准行动";
            }
        }

        public static string StageRuleSummary(StageRule rule)
        {
            switch (rule)
            {
                case StageRule.SupplyHunt: return "小兵掉落率提高，信用芯片价值翻倍";
                case StageRule.AbilitySurge: return "Q / E 冷却恢复速度提高 35%";
                case StageRule.PrecisionTrial: return "爆头倍率提高 25%";
                case StageRule.UltimateSurge: return "伤害与击杀提供的终极充能提高 30%";
                case StageRule.FinalStand: return "冷却与终极充能提高 20%，小兵掉落率提高";
                default: return "标准战斗规则";
            }
        }

        public static string LayoutLabel(StageLayoutVariant variant)
        {
            switch (variant)
            {
                case StageLayoutVariant.Crossfire: return "交叉火线";
                case StageLayoutVariant.FreightYard: return "货运堆场";
                case StageLayoutVariant.ReactorRing: return "反应堆环廊";
                case StageLayoutVariant.CommandDeck: return "指挥甲板";
                case StageLayoutVariant.BreacherGate: return "破城门闸";
                case StageLayoutVariant.MoltenCore: return "熔核舱";
                case StageLayoutVariant.StormDeck: return "天穹指挥甲板";
                case StageLayoutVariant.SplitBridge: return "双桥分流";
                case StageLayoutVariant.CornerFoundry: return "四角熔铸";
                case StageLayoutVariant.ServiceTrench: return "检修沟";
                case StageLayoutVariant.AegisRing: return "护盾环";
                case StageLayoutVariant.EclipseGate: return "星蚀门廊";
                case StageLayoutVariant.TwinLaneDepot: return "双通道仓库";
                case StageLayoutVariant.CoolingTowerYard: return "冷却塔场";
                case StageLayoutVariant.DockPlatform: return "L 型货运站台";
                case StageLayoutVariant.OperationsHub: return "四臂指挥枢纽";
                case StageLayoutVariant.BrokenRailHub: return "断轨枢纽";
                case StageLayoutVariant.CryoPumpRing: return "低温泵环";
                case StageLayoutVariant.RadarWell: return "雷达井";
                case StageLayoutVariant.OuterCommandGallery: return "外环指挥廊";
                case StageLayoutVariant.StormCorridor: return "天穹走廊";
                default: return "标准训练场";
            }
        }

        /// <summary>
        /// 解析关卡实际使用的空间骨架。显式指定的非 LegacyCenter 骨架优先，保证 Inspector 配表能覆盖；
        /// 旧资产未写入 skeleton 字段时值为 LegacyCenter，回退到按 LayoutVariant 推导的映射。
        /// </summary>
        public static ArenaSkeletonKind ResolveSkeleton(ArenaSkeletonKind explicitSkeleton, StageLayoutVariant variant)
        {
            return explicitSkeleton != ArenaSkeletonKind.LegacyCenter ? explicitSkeleton : SkeletonForLayout(variant);
        }

        public static ArenaSkeletonKind SkeletonForLayout(StageLayoutVariant variant)
        {
            switch (variant)
            {
                case StageLayoutVariant.Crossfire: return ArenaSkeletonKind.CrossFireLanes;
                case StageLayoutVariant.FreightYard: return ArenaSkeletonKind.FreightAisles;
                case StageLayoutVariant.ReactorRing: return ArenaSkeletonKind.RingPipeGallery;
                case StageLayoutVariant.BreacherGate: return ArenaSkeletonKind.GateBastion;
                case StageLayoutVariant.TwinLaneDepot: return ArenaSkeletonKind.PipeTrenchLane;
                case StageLayoutVariant.CoolingTowerYard: return ArenaSkeletonKind.SunkenTrench;
                case StageLayoutVariant.DockPlatform: return ArenaSkeletonKind.LShapeHub;
                case StageLayoutVariant.OperationsHub: return ArenaSkeletonKind.MoltenAntechamber;
                case StageLayoutVariant.MoltenCore: return ArenaSkeletonKind.FoundryPit;
                case StageLayoutVariant.BrokenRailHub: return ArenaSkeletonKind.BrokenRailDepot;
                case StageLayoutVariant.CryoPumpRing: return ArenaSkeletonKind.CryoPumpOctagon;
                case StageLayoutVariant.RadarWell: return ArenaSkeletonKind.HighlandCommand;
                case StageLayoutVariant.OuterCommandGallery: return ArenaSkeletonKind.CommandGalleryBridge;
                case StageLayoutVariant.StormCorridor: return ArenaSkeletonKind.StormGallery;
                default: return ArenaSkeletonKind.LegacyCenter;
            }
        }

        public static string SkeletonLabel(ArenaSkeletonKind skeleton)
        {
            switch (skeleton)
            {
                case ArenaSkeletonKind.CrossFireLanes: return "十字泵廊骨架";
                case ArenaSkeletonKind.FreightAisles: return "集装箱双巷骨架";
                case ArenaSkeletonKind.RingPipeGallery: return "外环管廊骨架";
                case ArenaSkeletonKind.LShapeHub: return "L 型装卸枢纽骨架";
                case ArenaSkeletonKind.SunkenTrench: return "下沉检修槽骨架";
                case ArenaSkeletonKind.HighlandCommand: return "高台指挥阵地骨架";
                case ArenaSkeletonKind.GateBastion: return "双角楼门闸骨架";
                case ArenaSkeletonKind.FoundryPit: return "熔核环岛骨架";
                case ArenaSkeletonKind.StormGallery: return "天穹双子廊骨架";
                case ArenaSkeletonKind.MoltenAntechamber: return "熔核前廊十字井骨架";
                case ArenaSkeletonKind.CommandGalleryBridge: return "外环双廊连桥骨架";
                case ArenaSkeletonKind.PipeTrenchLane: return "深层双管廊骨架";
                case ArenaSkeletonKind.BrokenRailDepot: return "断轨斜列货场骨架";
                case ArenaSkeletonKind.CryoPumpOctagon: return "低温八角泵井骨架";
                default: return "标准接驳平台骨架";
            }
        }

        public static string DeviceEffectLabel(StageDeviceEffect effect)
        {
            switch (effect)
            {
                case StageDeviceEffect.JammerPulse: return "干扰脉冲";
                case StageDeviceEffect.SupplyCache: return "补给缓存";
                case StageDeviceEffect.CoolantBurst: return "冷却泄压";
                case StageDeviceEffect.OverdrivePulse: return "超载脉冲";
                case StageDeviceEffect.BossDisruptor: return "首领干扰器";
                case StageDeviceEffect.AirdropBeacon: return "空投信标";
                case StageDeviceEffect.ArcDischarge: return "电弧放电";
                case StageDeviceEffect.ShieldGenerator: return "护盾发生器";
                case StageDeviceEffect.NanoRepair: return "纳米修复";
                case StageDeviceEffect.BountyScanner: return "赏金扫描";
                default: return "无终端";
            }
        }

        public static string DeviceEffectSummary(StageDeviceEffect effect)
        {
            switch (effect)
            {
                case StageDeviceEffect.JammerPulse: return "减速附近敌人 6 秒";
                case StageDeviceEffect.SupplyCache: return "恢复 25 生命与 35% 备弹";
                case StageDeviceEffect.CoolantBurst: return "冻结、标记并减速附近敌人";
                case StageDeviceEffect.OverdrivePulse: return "全队获得 10 秒超载";
                case StageDeviceEffect.BossDisruptor: return "压制小兵并伤害、打断首领";
                case StageDeviceEffect.AirdropBeacon: return "投放医疗、弹药与信用芯片";
                case StageDeviceEffect.ArcDischarge: return "区域放电并减速敌人";
                case StageDeviceEffect.ShieldGenerator: return "提供 70 点临时护盾";
                case StageDeviceEffect.NanoRepair: return "恢复生命、备弹并补充护盾";
                case StageDeviceEffect.BountyScanner: return "标记敌人并提供 35% 终极充能";
                default: return "本关没有战术终端";
            }
        }

        public static string BossPatternLabel(BossPattern pattern)
        {
            switch (pattern)
            {
                case BossPattern.Breacher: return "破城者";
                case BossPattern.MoltenOverlord: return "熔核主宰";
                case BossPattern.StormMarshal: return "天穹执政官";
                case BossPattern.EclipseWarden: return "星蚀典狱长";
                default: return "常规首领";
            }
        }

        public static void Normalize(CampaignProgress progress, CampaignSpec campaign)
        {
            if (progress == null)
                throw new ArgumentNullException(nameof(progress));
            int stageCount = campaign != null ? campaign.TotalStages : 0;
            if (progress.StageCleared == null)
                progress.StageCleared = new bool[stageCount];
            else if (progress.StageCleared.Length != stageCount)
                Array.Resize(ref progress.StageCleared, stageCount);

            progress.Version = CurrentVersion;
            progress.Credits = Math.Max(0, progress.Credits);
            progress.Alloy = Math.Max(0, progress.Alloy);
            progress.DataCores = Math.Max(0, progress.DataCores);
            progress.TotalKills = Math.Max(0, progress.TotalKills);
            progress.BossKills = Math.Max(0, progress.BossKills);
            progress.CompletedRuns = Math.Max(0, progress.CompletedRuns);
            progress.HeavyS12Level = Math.Max(0, Math.Min(1, progress.HeavyS12Level));
            progress.HeavyV4Level = Math.Max(0, Math.Min(1, progress.HeavyV4Level));
            progress.HeavyAWMLevel = Math.Max(0, Math.Min(1, progress.HeavyAWMLevel));
            progress.InitialHeavy = HeavyWeaponLoadoutRules.NormalizeSelection(progress.InitialHeavy,
                progress.HeavyS12Level, progress.HeavyV4Level, progress.HeavyAWMLevel);

            int highest = stageCount > 0 ? 1 : 0;
            for (int i = 0; i < progress.StageCleared.Length; i++)
            {
                if (!progress.StageCleared[i])
                    continue;
                highest = Math.Max(highest, Math.Min(stageCount, i + 2));
            }
            progress.HighestUnlockedStage = Math.Max(progress.HighestUnlockedStage, highest);
            progress.HighestUnlockedStage = stageCount > 0
                ? Math.Max(1, Math.Min(stageCount, progress.HighestUnlockedStage))
                : 0;

            if (campaign != null && campaign.SupplyUpgrades != null)
            {
                for (int i = 0; i < campaign.SupplyUpgrades.Length; i++)
                {
                    SupplyUpgradeSpec upgrade = campaign.SupplyUpgrades[i];
                    int level = GetUpgradeLevel(progress, upgrade.Kind);
                    level = Math.Max(0, Math.Min(upgrade.MaxLevel, level));
                    SetUpgradeLevel(progress, upgrade.Kind, level);
                }
            }
            else
            {
                progress.ArmorLevel = Math.Max(0, progress.ArmorLevel);
                progress.AmmoLevel = Math.Max(0, progress.AmmoLevel);
                progress.SalvageLevel = Math.Max(0, progress.SalvageLevel);
            }
        }

        public static bool IsStageUnlocked(CampaignProgress progress, int oneBasedIndex)
        {
            return progress != null && oneBasedIndex >= 1 && oneBasedIndex <= progress.HighestUnlockedStage;
        }

        public static bool IsStageCleared(CampaignProgress progress, int oneBasedIndex)
        {
            if (progress == null || progress.StageCleared == null)
                return false;
            int index = oneBasedIndex - 1;
            return index >= 0 && index < progress.StageCleared.Length && progress.StageCleared[index];
        }

        public static int GetUpgradeLevel(CampaignProgress progress, SupplyUpgradeKind kind)
        {
            if (progress == null)
                return 0;
            switch (kind)
            {
                case SupplyUpgradeKind.Armor:
                    return progress.ArmorLevel;
                case SupplyUpgradeKind.Ammo:
                    return progress.AmmoLevel;
                case SupplyUpgradeKind.Salvage:
                    return progress.SalvageLevel;
                default:
                    return 0;
            }
        }

        public static void SetUpgradeLevel(CampaignProgress progress, SupplyUpgradeKind kind, int level)
        {
            if (progress == null)
                return;
            switch (kind)
            {
                case SupplyUpgradeKind.Armor:
                    progress.ArmorLevel = level;
                    break;
                case SupplyUpgradeKind.Ammo:
                    progress.AmmoLevel = level;
                    break;
                case SupplyUpgradeKind.Salvage:
                    progress.SalvageLevel = level;
                    break;
            }
        }

        public static int GetHeavyResearchLevel(CampaignProgress progress, InitialHeavyWeapon weapon)
        {
            if (progress == null)
                return 0;
            switch (HeavyWeaponLoadoutRules.NormalizeSelection(weapon))
            {
                case InitialHeavyWeapon.S12:
                    return Math.Max(0, Math.Min(1, progress.HeavyS12Level));
                case InitialHeavyWeapon.V4:
                    return Math.Max(0, Math.Min(1, progress.HeavyV4Level));
                case InitialHeavyWeapon.AWM:
                    return Math.Max(0, Math.Min(1, progress.HeavyAWMLevel));
                default:
                    return 0;
            }
        }

        public static void SetHeavyResearchLevel(CampaignProgress progress, InitialHeavyWeapon weapon, int level)
        {
            if (progress == null)
                return;
            int normalized = Math.Max(0, Math.Min(1, level));
            switch (HeavyWeaponLoadoutRules.NormalizeSelection(weapon))
            {
                case InitialHeavyWeapon.S12:
                    progress.HeavyS12Level = normalized;
                    break;
                case InitialHeavyWeapon.V4:
                    progress.HeavyV4Level = normalized;
                    break;
                case InitialHeavyWeapon.AWM:
                    progress.HeavyAWMLevel = normalized;
                    break;
                default:
                    return;
            }
            progress.InitialHeavy = HeavyWeaponLoadoutRules.NormalizeSelection(progress.InitialHeavy,
                progress.HeavyS12Level, progress.HeavyV4Level, progress.HeavyAWMLevel);
        }

        public static bool IsHeavyResearched(CampaignProgress progress, InitialHeavyWeapon weapon)
        {
            return GetHeavyResearchLevel(progress, weapon) > 0;
        }

        public static bool TrySetInitialHeavy(CampaignProgress progress, InitialHeavyWeapon weapon)
        {
            if (progress == null)
                return false;
            weapon = HeavyWeaponLoadoutRules.NormalizeSelection(weapon);
            if (weapon != InitialHeavyWeapon.None && !IsHeavyResearched(progress, weapon))
                return false;
            progress.InitialHeavy = weapon;
            return true;
        }

        public static InitialHeavyWeapon ResolveInitialHeavy(CampaignProgress progress)
        {
            if (progress == null)
                return InitialHeavyWeapon.None;
            return HeavyWeaponLoadoutRules.NormalizeSelection(progress.InitialHeavy,
                progress.HeavyS12Level, progress.HeavyV4Level, progress.HeavyAWMLevel);
        }

        public static void GetHeavyResearchCost(CampaignSpec campaign, InitialHeavyWeapon weapon,
            out int credits, out int alloy, out int dataCores)
        {
            HeavyResearchSpec spec = campaign != null ? campaign.GetHeavyResearch(weapon) : null;
            credits = spec != null ? Math.Max(0, spec.CostCredits) : 0;
            alloy = spec != null ? Math.Max(0, spec.CostAlloy) : 0;
            dataCores = spec != null ? Math.Max(0, spec.CostDataCores) : 0;
        }

        public static bool CanResearchHeavy(CampaignProgress progress, CampaignSpec campaign,
            InitialHeavyWeapon weapon, out string reason)
        {
            reason = string.Empty;
            weapon = HeavyWeaponLoadoutRules.NormalizeSelection(weapon);
            HeavyResearchSpec spec = campaign != null ? campaign.GetHeavyResearch(weapon) : null;
            if (progress == null || spec == null)
            {
                reason = "研发配置不可用";
                return false;
            }
            if (IsHeavyResearched(progress, weapon))
            {
                reason = "已完成研发";
                return false;
            }
            if (spec.RequiredStage > 0 && !IsStageCleared(progress, spec.RequiredStage))
            {
                reason = "需先通关第 " + spec.RequiredStage + " 关";
                return false;
            }
            GetHeavyResearchCost(campaign, weapon, out int credits, out int alloy, out int dataCores);
            if (progress.Credits < credits || progress.Alloy < alloy || progress.DataCores < dataCores)
            {
                reason = "资源不足";
                return false;
            }
            return true;
        }

        public static bool TryResearchHeavy(CampaignProgress progress, CampaignSpec campaign,
            InitialHeavyWeapon weapon, out int creditCost, out int alloyCost, out int dataCoreCost)
        {
            GetHeavyResearchCost(campaign, weapon, out creditCost, out alloyCost, out dataCoreCost);
            if (!CanResearchHeavy(progress, campaign, weapon, out _))
                return false;
            progress.Credits -= creditCost;
            progress.Alloy -= alloyCost;
            progress.DataCores -= dataCoreCost;
            SetHeavyResearchLevel(progress, weapon, 1);
            return true;
        }

        public static void GetUpgradeCost(CampaignProgress progress, SupplyUpgradeSpec upgrade,
            out int credits, out int alloy, out int dataCores)
        {
            int level = progress != null && upgrade != null
                ? GetUpgradeLevel(progress, upgrade.Kind)
                : 0;
            int rawCredits = upgrade == null ? 0 : Math.Max(0, upgrade.BaseCostCredits + upgrade.CostStepCredits * level);
            int rawAlloy = upgrade == null ? 0 : Math.Max(0, upgrade.BaseCostAlloy + upgrade.CostStepAlloy * level);
            int rawCores = upgrade == null
                ? 0
                : Math.Max(0, upgrade.BaseCostDataCores + upgrade.CostStepDataCores * level);
            float lateMultiplier = level >= 4 ? 2f : level >= 3 ? 1.6f : 1f;
            credits = ScaleUpgradeCost(rawCredits, lateMultiplier);
            alloy = ScaleUpgradeCost(rawAlloy, lateMultiplier);
            dataCores = ScaleUpgradeCost(rawCores, lateMultiplier);
        }

        private static int ScaleUpgradeCost(int rawCost, float multiplier)
        {
            return (int)Math.Round(Math.Max(0, rawCost) * multiplier, MidpointRounding.AwayFromZero);
        }

        public static bool TryBuyUpgrade(CampaignProgress progress, CampaignSpec campaign, SupplyUpgradeKind kind,
            out int creditCost, out int alloyCost, out int dataCoreCost)
        {
            SupplyUpgradeSpec upgrade = campaign != null ? campaign.GetUpgrade(kind) : null;
            GetUpgradeCost(progress, upgrade, out creditCost, out alloyCost, out dataCoreCost);
            if (progress == null || upgrade == null)
                return false;
            int level = GetUpgradeLevel(progress, kind);
            if (level >= upgrade.MaxLevel || progress.Credits < creditCost ||
                progress.Alloy < alloyCost || progress.DataCores < dataCoreCost)
                return false;
            progress.Credits -= creditCost;
            progress.Alloy -= alloyCost;
            progress.DataCores -= dataCoreCost;
            SetUpgradeLevel(progress, kind, level + 1);
            return true;
        }

        public static LootRewardSpec CalculateStageReward(StageSpec stage, bool firstClear,
            float repeatMultiplier, int salvageLevel)
        {
            LootRewardSpec reward = new LootRewardSpec();
            if (stage == null || stage.ClearReward == null)
                return reward;
            float repeat = firstClear ? 1f : Math.Max(0f, Math.Min(1f, repeatMultiplier));
            float salvage = 1f + Math.Max(0, salvageLevel) * SalvageBonusPerLevel;
            float multiplier = repeat * salvage;
            reward.Credits = RoundNonNegative(stage.ClearReward.Credits * multiplier);
            reward.Alloy = RoundNonNegative(stage.ClearReward.Alloy * multiplier);
            reward.DataCores = RoundNonNegative(stage.ClearReward.DataCores * multiplier);
            return reward;
        }

        public static int CalculateFailureSalvageCredits(int kills, float damageDealt, int waveReached)
        {
            int safeKills = Math.Max(0, kills);
            int damageUnits = Math.Max(0, (int)Math.Floor(Math.Max(0f, damageDealt) / 50f));
            int waveBonus = Math.Max(0, waveReached - 1) * 10;
            int score = safeKills * 3 + damageUnits * 2 + waveBonus;
            if (score <= 0)
                return 0;
            return Math.Min(45, Math.Max(5, score));
        }

        public static int ApplyFailureSalvage(CampaignProgress progress, CampaignSpec campaign, int kills,
            float damageDealt, int waveReached)
        {
            int credits = CalculateFailureSalvageCredits(kills, damageDealt, waveReached);
            if (progress == null || credits <= 0)
                return 0;
            Normalize(progress, campaign);
            progress.Credits += credits;
            return credits;
        }

        public static bool ApplyStageClear(CampaignProgress progress, CampaignSpec campaign, StageSpec stage,
            out LootRewardSpec grantedReward, out bool firstClear)
        {
            return ApplyStageClear(progress, campaign, stage, 1f, out grantedReward, out firstClear);
        }

        public static bool ApplyStageClear(CampaignProgress progress, CampaignSpec campaign, StageSpec stage,
            float rewardMultiplier, out LootRewardSpec grantedReward, out bool firstClear)
        {
            return ApplyStageClearForMode(progress, campaign, stage, rewardMultiplier, AmmoMode.Standard,
                out grantedReward, out firstClear, out _);
        }

        public static bool ApplyStageClearForMode(CampaignProgress progress, CampaignSpec campaign, StageSpec stage,
            float rewardMultiplier, AmmoMode ammoMode, out LootRewardSpec grantedReward, out bool firstClear,
            out bool formalClear)
        {
            grantedReward = new LootRewardSpec();
            firstClear = false;
            formalClear = false;
            if (progress == null || campaign == null || stage == null)
                return false;
            Normalize(progress, campaign);
            int index = stage.Index - 1;
            if (index < 0 || index >= progress.StageCleared.Length)
                return false;
            formalClear = AmmoEligibilityRules.AllowsCampaignClear(ammoMode);
            firstClear = formalClear && AmmoEligibilityRules.AllowsFirstClearReward(ammoMode) &&
                         !progress.StageCleared[index];
            grantedReward = CalculateStageReward(stage, firstClear, campaign.RepeatClearRewardMultiplier,
                progress.SalvageLevel);
            grantedReward = DifficultyRules.ScaleReward(grantedReward, rewardMultiplier);
            progress.Credits += grantedReward.Credits;
            progress.Alloy += grantedReward.Alloy;
            progress.DataCores += grantedReward.DataCores;
            if (!formalClear)
                return true;
            progress.StageCleared[index] = true;
            progress.HighestUnlockedStage = Math.Max(progress.HighestUnlockedStage,
                Math.Min(campaign.TotalStages, stage.Index + 1));
            if (AmmoEligibilityRules.AllowsCampaignCounters(ammoMode) && stage.IsBossStage)
                progress.BossKills++;
            if (AmmoEligibilityRules.AllowsCampaignCounters(ammoMode) &&
                stage.Index >= campaign.TotalStages)
                progress.CompletedRuns++;
            return true;
        }

        private static int RoundNonNegative(float value)
        {
            return Math.Max(0, (int)Math.Round(value, MidpointRounding.AwayFromZero));
        }
    }
}
