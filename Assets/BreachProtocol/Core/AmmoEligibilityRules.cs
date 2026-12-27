namespace BreachProtocol.Core
{
    /// <summary>三档弹药对战役进度和最佳纪录的统一资格判定，界面和结算入口共用这一份规则。</summary>
    public static class AmmoEligibilityRules
    {
        public static bool AllowsCampaignClear(AmmoMode mode)
        {
            return AmmoModeRules.Normalize(mode) != AmmoMode.InfiniteMagazine;
        }

        public static bool AllowsFirstClearReward(AmmoMode mode)
        {
            return AllowsCampaignClear(mode);
        }

        public static bool AllowsRepeatClearReward(AmmoMode mode)
        {
            return AmmoModeRules.Normalize(mode) >= AmmoMode.Standard &&
                   AmmoModeRules.Normalize(mode) <= AmmoMode.InfiniteMagazine;
        }

        public static bool AllowsFailureSalvage(AmmoMode mode)
        {
            return AllowsRepeatClearReward(mode);
        }

        public static bool AllowsCampaignCounters(AmmoMode mode)
        {
            return AllowsCampaignClear(mode);
        }

        public static bool AllowsEndlessRecord(AmmoMode mode)
        {
            return AmmoModeRules.Normalize(mode) == AmmoMode.Standard;
        }

        public static bool AllowsBossRushRecord(AmmoMode mode)
        {
            return AmmoModeRules.Normalize(mode) == AmmoMode.Standard;
        }
    }
}
