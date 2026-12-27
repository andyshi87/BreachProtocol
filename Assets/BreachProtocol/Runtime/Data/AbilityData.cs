using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    [CreateAssetMenu(fileName = "AbilityData", menuName = "破阵协议/技能数据")]
    public sealed class AbilityData : ScriptableObject
    {
        [SerializeField] private AbilityKind kind;
        [SerializeField] private string displayName = "技能";
        [SerializeField, TextArea] private string description = "";
        [SerializeField] private float cooldown;
        [SerializeField] private float duration;
        [SerializeField] private float radius;
        [SerializeField] private float speed;
        [SerializeField] private float fuseDuration;
        [SerializeField] private float amount;
        [SerializeField] private float secondaryAmount;
        [SerializeField] private float tertiaryAmount;
        [SerializeField] private float secondaryDuration;
        [SerializeField] private float slowFraction;
        [SerializeField] private float reloadMultiplier = 1f;
        [SerializeField] private float damageReduction;
        [SerializeField] private float fireRateMultiplier = 1f;
        [SerializeField] private float cooldownRecoveryMultiplier = 1f;
        [SerializeField] private float flatCooldownRefund;
        [SerializeField] private float headshotBonusMultiplier = 1f;
        [SerializeField] private float adsMoveMultiplier = 1f;
        [SerializeField] private float shieldDurability;
        [SerializeField] private float placementDistance;
        [SerializeField] private float maximumPlacementDistance;
        [SerializeField] private float maximumHeightDifference;

        public AbilityKind Kind => kind;
        public string DisplayName => displayName;
        public string Description => description;

        public AbilitySpec ToSpec()
        {
            return new AbilitySpec
            {
                Kind = kind,
                DisplayName = displayName,
                Description = description,
                Cooldown = cooldown,
                Duration = duration,
                Radius = radius,
                Speed = speed,
                FuseDuration = fuseDuration,
                Amount = amount,
                SecondaryAmount = secondaryAmount,
                TertiaryAmount = tertiaryAmount,
                SecondaryDuration = secondaryDuration,
                SlowFraction = slowFraction,
                ReloadMultiplier = reloadMultiplier,
                DamageReduction = damageReduction,
                FireRateMultiplier = fireRateMultiplier,
                CooldownRecoveryMultiplier = cooldownRecoveryMultiplier,
                FlatCooldownRefund = flatCooldownRefund,
                HeadshotBonusMultiplier = headshotBonusMultiplier,
                AdsMoveMultiplier = adsMoveMultiplier,
                ShieldDurability = shieldDurability,
                PlacementDistance = placementDistance,
                MaximumPlacementDistance = maximumPlacementDistance,
                MaximumHeightDifference = maximumHeightDifference
            };
        }
    }
}
