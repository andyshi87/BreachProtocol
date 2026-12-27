using System;

namespace BreachProtocol.Core
{
    /// <summary>无尽强化的数值公式集中在这里，卡面说明、战斗结算和测试共用同一份规则。</summary>
    public static class EndlessUpgradeBalanceRules
    {
        public const float WeaponDamagePerStack = 0.18f;
        public const float FireRatePerStack = 0.10f;
        public const float ReloadFactorPerStack = 0.88f;
        public const float ReloadFloor = 0.42f;
        public const float HeadshotPerStack = 0.20f;
        public const float MaxHealthPerStack = 20f;
        public const float ArmorPerStack = 0.06f;
        public const float ArmorCap = 0.45f;
        public const float AbilityRecoveryPerStack = 0.15f;
        public const float MoveSpeedPerStack = 0.05f;
        public const float GrenadeRecoveryPerStack = 0.18f;
        public const float UltimateChargePerStack = 0.18f;

        public const int HeavyFirstWeaponIndex = 2;
        public const int HeavyLastWeaponIndex = 4;
        public const float HeavyDamagePerStack = 0.15f;
        public const float HeavyFireRatePerStack = 0.06f;
        public const int HeavyMagazinePerStack = 1;
        public const int HeavyMagazineCap = 4;
        public const float HeavySpreadReductionPerStack = 0.10f;
        public const float HeavySpreadFloor = 0.50f;

        public const float CloseRangeMeters = 9f;
        public const float LongRangeMeters = 18f;
        public const float CloseQuartersDamagePerStack = 0.08f;
        public const float LongRangeDamagePerStack = 0.08f;
        public const float MarkedDamagePerStack = 0.10f;
        public const float BossDamagePerStack = 0.08f;
        public const float FieldRecoveryDelaySeconds = 5f;
        public const float FieldRecoveryPerStack = 3f;
        public const float ShieldPerWavePerStack = 10f;
        public const float WaveClearShieldSeconds = 30f;
        public const float UltimateDurationPerStack = 0.10f;
        public const float FragmentGrenadeDamagePerStack = 0.18f;
        public const float FragmentGrenadeRadiusPerStack = 0.08f;
        public const float KillHealPerStack = 2f;

        public static bool IsHeavyWeapon(int weaponIndex)
        {
            return weaponIndex >= HeavyFirstWeaponIndex && weaponIndex <= HeavyLastWeaponIndex;
        }

        public static int HeavyMagazineBonus(int stacks)
        {
            return Math.Max(0, Math.Min(HeavyMagazineCap, stacks)) * HeavyMagazinePerStack;
        }

        public static float HeavySpreadMultiplier(int stacks)
        {
            int safeStacks = Math.Max(0, stacks);
            return Math.Max(HeavySpreadFloor, 1f - safeStacks * HeavySpreadReductionPerStack);
        }

        public static float FireRateMultiplier(int globalStacks, int heavyStacks, bool heavyWeapon)
        {
            float bonus = Math.Max(0, globalStacks) * FireRatePerStack;
            if (heavyWeapon)
                bonus += Math.Max(0, heavyStacks) * HeavyFireRatePerStack;
            return 1f + bonus;
        }

        /// <summary>所有武器增伤都在同一个加法池内结算，防止多个百分比乘区连乘失控。</summary>
        public static float WeaponDamageMultiplier(int globalStacks, int heavyStacks, bool heavyWeapon,
            int closeStacks, float distance, int longStacks, int markedStacks, bool marked,
            int bossStacks, bool boss)
        {
            float bonus = Math.Max(0, globalStacks) * WeaponDamagePerStack;
            if (heavyWeapon)
                bonus += Math.Max(0, heavyStacks) * HeavyDamagePerStack;
            if (distance <= CloseRangeMeters)
                bonus += Math.Max(0, closeStacks) * CloseQuartersDamagePerStack;
            if (distance >= LongRangeMeters)
                bonus += Math.Max(0, longStacks) * LongRangeDamagePerStack;
            if (marked)
                bonus += Math.Max(0, markedStacks) * MarkedDamagePerStack;
            if (boss)
                bonus += Math.Max(0, bossStacks) * BossDamagePerStack;
            return Math.Max(0.01f, 1f + bonus);
        }

        public static float FieldRecoveryPerSecond(int stacks)
        {
            return Math.Max(0, stacks) * FieldRecoveryPerStack;
        }

        public static float ShieldOnWaveClear(int stacks)
        {
            return Math.Max(0, stacks) * ShieldPerWavePerStack;
        }

        public static float UltimateDurationMultiplier(int stacks)
        {
            return 1f + Math.Max(0, stacks) * UltimateDurationPerStack;
        }

        public static float FragmentGrenadeDamageMultiplier(int stacks)
        {
            return 1f + Math.Max(0, stacks) * FragmentGrenadeDamagePerStack;
        }

        public static float FragmentGrenadeRadiusMultiplier(int stacks)
        {
            return 1f + Math.Max(0, stacks) * FragmentGrenadeRadiusPerStack;
        }

        public static float KillHealing(int stacks)
        {
            return Math.Max(0, stacks) * KillHealPerStack;
        }
    }
}
