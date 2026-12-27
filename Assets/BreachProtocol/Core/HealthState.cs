using System;

namespace BreachProtocol.Core
{
    public sealed class HealthState
    {
        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public float MaxShield { get; private set; }
        public float Shield { get; private set; }
        public float TemporaryShield { get; private set; }
        public float TemporaryShieldRemaining { get; private set; }
        public float TemporaryHealth { get; private set; }
        public float TemporaryHealthRemaining { get; private set; }
        public bool IsDead => Health <= 0.0001f;

        public void Reset(float maxHealth, float maxShield)
        {
            MaxHealth = Math.Max(1f, maxHealth);
            Health = MaxHealth;
            MaxShield = Math.Max(0f, maxShield);
            Shield = MaxShield;
            TemporaryShield = 0f;
            TemporaryShieldRemaining = 0f;
            TemporaryHealth = 0f;
            TemporaryHealthRemaining = 0f;
        }

        /// <summary>提高生命上限并补充新增的部分；无尽强化只改本局状态，不写战役档案。</summary>
        public void RaiseMaxHealth(float amount, bool healAdded = true)
        {
            if (amount <= 0f)
                return;
            MaxHealth += amount;
            if (healAdded && !IsDead)
                Health = Math.Min(MaxHealth, Health + amount);
        }

        public void RestoreSnapshot(float maxHealth, float health, float maxShield, float shield,
            float temporaryShield, float temporaryShieldRemaining, float temporaryHealth, float temporaryHealthRemaining)
        {
            MaxHealth = Math.Max(1f, maxHealth);
            Health = Math.Max(0f, Math.Min(MaxHealth, health));
            MaxShield = Math.Max(0f, maxShield);
            Shield = Math.Max(0f, Math.Min(MaxShield, shield));
            TemporaryShield = Math.Max(0f, temporaryShield);
            TemporaryShieldRemaining = TemporaryShield > 0f ? Math.Max(0f, temporaryShieldRemaining) : 0f;
            TemporaryHealth = Math.Max(0f, temporaryHealth);
            TemporaryHealthRemaining = TemporaryHealth > 0f ? Math.Max(0f, temporaryHealthRemaining) : 0f;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            if (TemporaryShieldRemaining > 0f)
            {
                TemporaryShieldRemaining = Math.Max(0f, TemporaryShieldRemaining - deltaTime);
                if (TemporaryShieldRemaining <= 0f)
                    TemporaryShield = 0f;
            }

            if (TemporaryHealthRemaining > 0f)
            {
                TemporaryHealthRemaining = Math.Max(0f, TemporaryHealthRemaining - deltaTime);
                if (TemporaryHealthRemaining <= 0f)
                    TemporaryHealth = 0f;
            }
        }

        public void AddTemporaryShield(float amount, float duration)
        {
            if (amount <= 0f || duration <= 0f)
                return;
            TemporaryShield = TemporaryShieldRemaining > 0f
                ? Math.Max(TemporaryShield, amount)
                : amount;
            TemporaryShieldRemaining = duration;
        }

        public void AddTemporaryHealth(float amount, float duration)
        {
            if (amount <= 0f || duration <= 0f)
                return;
            TemporaryHealth = TemporaryHealthRemaining > 0f
                ? Math.Max(TemporaryHealth, amount)
                : amount;
            TemporaryHealthRemaining = duration;
        }

        // 扣减顺序：临时护盾、临时生命、普通护盾、生命值。返回实际扣掉的数值。
        public float ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDead)
                return 0f;

            float remaining = amount;
            remaining = Consume(remaining, TemporaryShield, out float nextTempShield);
            TemporaryShield = nextTempShield;
            if (TemporaryShield <= 0f)
                TemporaryShieldRemaining = 0f;

            remaining = Consume(remaining, TemporaryHealth, out float nextTempHealth);
            TemporaryHealth = nextTempHealth;
            if (TemporaryHealth <= 0f)
                TemporaryHealthRemaining = 0f;

            remaining = Consume(remaining, Shield, out float nextShield);
            Shield = nextShield;

            remaining = Consume(remaining, Health, out float nextHealth);
            Health = nextHealth;
            return amount - remaining;
        }

        private static float Consume(float remaining, float pool, out float nextPool)
        {
            float taken = Math.Min(remaining, Math.Max(0f, pool));
            remaining -= taken;
            nextPool = Math.Max(0f, pool - taken);
            return remaining;
        }

        public float Heal(float amount)
        {
            if (amount <= 0f || IsDead)
                return 0f;
            float applied = Math.Min(amount, Math.Max(0f, MaxHealth - Health));
            Health += applied;
            return applied;
        }

        public float RestoreShield(float amount)
        {
            if (amount <= 0f || MaxShield <= 0f)
                return 0f;
            float applied = Math.Min(amount, Math.Max(0f, MaxShield - Shield));
            Shield += applied;
            return applied;
        }

        public void ClearTemporaryEffects()
        {
            TemporaryShield = 0f;
            TemporaryShieldRemaining = 0f;
            TemporaryHealth = 0f;
            TemporaryHealthRemaining = 0f;
        }
    }
}
