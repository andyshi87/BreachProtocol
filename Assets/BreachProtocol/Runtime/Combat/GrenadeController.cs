using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    /// <summary>独立的破片手榴弹槽位，不与英雄 Q/E/X 共用冷却。</summary>
    public sealed class GrenadeController : MonoBehaviour
    {
        public const int MaxCharges = 2;
        public const float BaseRechargeSeconds = 18f;
        public const float BlastRadius = 5.5f;
        public const float CenterDamage = 120f;
        public const float MidDamage = 74f;
        public const float EdgeDamage = 38f;
        public const float FuseSeconds = 1.35f;
        public const float ThrowSpeed = 20f;

        private static readonly AbilitySpec FragmentSpec = new AbilitySpec
        {
            Kind = AbilityKind.FlameGrenade,
            DisplayName = "破片手榴弹",
            Cooldown = BaseRechargeSeconds,
            Speed = ThrowSpeed,
            FuseDuration = FuseSeconds,
            Radius = BlastRadius,
            Amount = CenterDamage,
            SecondaryAmount = MidDamage,
            TertiaryAmount = EdgeDamage
        };

        private PlayerController _player;
        private ArenaController _arena;
        private float _rechargeRemaining;
        private float _lastEmptyToastAt = -10f;

        public int Charges { get; private set; } = MaxCharges;
        public float RechargeRemaining => Charges >= MaxCharges ? 0f : Mathf.Max(0f, _rechargeRemaining);
        public float RechargeDuration => BaseRechargeSeconds /
            Mathf.Max(0.1f, _player != null ? _player.GrenadeCooldownRecoveryMultiplier : 1f);
        public float RechargeNormalized => RechargeDuration <= 0.01f ? 0f :
            Mathf.Clamp01(1f - RechargeRemaining / RechargeDuration);

        public void Initialize(PlayerController player, ArenaController arena)
        {
            _player = player;
            _arena = arena;
            Charges = MaxCharges;
            _rechargeRemaining = RechargeDuration;
        }

        public void Tick(float deltaTime, BreachInput input)
        {
            if (!_player || !_player.IsAlive || deltaTime <= 0f)
                return;
            TickRecharge(deltaTime);
            if (input == null || !input.ThrowGrenadePressedThisFrame)
                return;
            if (!TryThrow(_player.AimRotation * Vector3.forward) && _arena &&
                Time.time - _lastEmptyToastAt > 1.2f)
            {
                _lastEmptyToastAt = Time.time;
                _arena.ShowToast("手榴弹充能中  " + RechargeRemaining.ToString("0.0") + " 秒");
            }
        }

        public void TickProxy(float deltaTime)
        {
            TickRecharge(deltaTime);
        }

        private void TickRecharge(float deltaTime)
        {
            if (Charges >= MaxCharges)
            {
                _rechargeRemaining = 0f;
                return;
            }
            _rechargeRemaining -= deltaTime * _player.GrenadeCooldownRecoveryMultiplier;
            float duration = BaseRechargeSeconds;
            while (_rechargeRemaining <= 0f && Charges < MaxCharges)
            {
                Charges++;
                _rechargeRemaining += duration;
                if (_arena)
                    _arena.ShowToast("破片手榴弹已补充 · 按 G 投掷");
            }
            if (Charges >= MaxCharges)
                _rechargeRemaining = 0f;
        }

        public bool TryThrow(Vector3 direction)
        {
            if (!_player || !_player.IsAlive || Charges <= 0 || !_arena)
                return false;
            Vector3 aim = direction.sqrMagnitude > 0.001f ? direction.normalized : _player.AimRotation * Vector3.forward;
            Vector3 origin = _player.AimOrigin + aim * 0.55f + Vector3.down * 0.10f;
            Projectile.Create(_arena, _player, ProjectileKind.FragmentGrenade, origin, aim, FragmentSpec);
            if (_player.IsClientPrediction && _arena.Game && _arena.Game.Lan)
                _arena.Game.Lan.RequestGrenade(aim);
            bool wasFull = Charges == MaxCharges;
            Charges--;
            if (wasFull)
                _rechargeRemaining = RechargeDuration;
            _arena.Game.Audio.Play(Sfx.Ability, 0.56f, 0.82f);
            return true;
        }

        public void AddCharges(int amount)
        {
            int before = Charges;
            Charges = Mathf.Clamp(Charges + Mathf.Max(0, amount), 0, MaxCharges);
            if (Charges > before && Charges == MaxCharges)
                _rechargeRemaining = 0f;
        }

        public void ApplyNetworkState(int charges, float remaining)
        {
            Charges = Mathf.Clamp(charges, 0, MaxCharges);
            _rechargeRemaining = Charges >= MaxCharges
                ? 0f
                : Mathf.Clamp(remaining, 0f, RechargeDuration);
        }

        public float DiagnosticSetRecharge(int charges, float remaining)
        {
            Charges = Mathf.Clamp(charges, 0, MaxCharges);
            _rechargeRemaining = Charges >= MaxCharges ? 0f : remaining;
            return RechargeRemaining;
        }
    }
}
