using System;

namespace BreachProtocol.Core
{
    public enum DifficultyMode
    {
        Standard = 0,
        Hard = 1
    }

    public static class DifficultyRules
    {
        public const float HardEnemyHealthMultiplier = 1.20f;
        public const float HardEnemyDamageMultiplier = 1.25f;
        public const float HardRewardMultiplier = 1.30f;

        public static DifficultyMode Normalize(DifficultyMode mode)
        {
            return mode == DifficultyMode.Hard ? DifficultyMode.Hard : DifficultyMode.Standard;
        }

        public static string Label(DifficultyMode mode)
        {
            return Normalize(mode) == DifficultyMode.Hard ? "困难" : "标准";
        }

        public static string Summary(DifficultyMode mode)
        {
            if (Normalize(mode) == DifficultyMode.Standard)
                return "标准：单人模式按原始数值结算，联机固定使用标准强度。";
            return "困难：单人敌方生命 ×1.20 · 敌方伤害 ×1.25 · 战役通关奖励 ×1.30。";
        }

        public static DifficultyMode Next(DifficultyMode mode)
        {
            return Normalize(mode) == DifficultyMode.Hard
                ? DifficultyMode.Standard
                : DifficultyMode.Hard;
        }

        public static float EnemyHealthMultiplier(DifficultyMode mode)
        {
            return Normalize(mode) == DifficultyMode.Hard ? HardEnemyHealthMultiplier : 1f;
        }

        public static float EnemyDamageMultiplier(DifficultyMode mode)
        {
            return Normalize(mode) == DifficultyMode.Hard ? HardEnemyDamageMultiplier : 1f;
        }

        public static float RewardMultiplier(DifficultyMode mode)
        {
            return Normalize(mode) == DifficultyMode.Hard ? HardRewardMultiplier : 1f;
        }

        public static LootRewardSpec ScaleReward(LootRewardSpec source, DifficultyMode mode)
        {
            return ScaleReward(source, RewardMultiplier(mode));
        }

        public static LootRewardSpec ScaleReward(LootRewardSpec source, float multiplier)
        {
            LootRewardSpec scaled = new LootRewardSpec();
            if (source == null)
                return scaled;
            float safeMultiplier = Math.Max(0f, multiplier);
            scaled.Credits = RoundNonNegative(source.Credits * safeMultiplier);
            scaled.Alloy = RoundNonNegative(source.Alloy * safeMultiplier);
            scaled.DataCores = RoundNonNegative(source.DataCores * safeMultiplier);
            return scaled;
        }

        private static int RoundNonNegative(float value)
        {
            return Math.Max(0, (int)Math.Round(value, MidpointRounding.AwayFromZero));
        }
    }
}
