using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    [CreateAssetMenu(fileName = "EnemyData", menuName = "破阵协议/敌人数据")]
    public sealed class EnemyData : ScriptableObject
    {
        [SerializeField] private EnemyKind kind;
        [SerializeField] private string displayName = "敌人";
        [SerializeField] private float maxHealth = 80f;
        [SerializeField] private float moveSpeed = 4.8f;
        [SerializeField] private int burstCount = 3;
        [SerializeField] private float damagePerShot = 8f;
        [SerializeField] private float burstSpacing = 0.1f;
        [SerializeField] private float burstInterval = 1.3f;
        [SerializeField] private float preferredMinRange = 8f;
        [SerializeField] private float preferredMaxRange = 15f;
        [SerializeField] private float windupDuration;
        [SerializeField] private float firstBurstSpreadDegrees = 4.5f;
        [SerializeField] private float regularSpreadDegrees = 2f;
        [SerializeField] private float reactionMin = 0.35f;
        [SerializeField] private float reactionMax = 0.6f;
        [SerializeField] private float visionRange = 45f;
        [SerializeField] private float visionHalfAngle = 70f;
        [SerializeField] private bool isMelee;
        [SerializeField] private ElementEffectKind element;
        [SerializeField] private float meleeRange = 3f;
        [SerializeField] private float meleeHalfAngle = 62f;
        [SerializeField] private float elementDps;
        [SerializeField] private float elementDuration;
        [SerializeField] private float elementSlowFraction;
        [SerializeField] private float lungeSpeed;
        [SerializeField] private float lungeDuration;

        public EnemyKind Kind => kind;
        public string DisplayName => displayName;
        public float MaxHealth => maxHealth;

        public EnemySpec ToSpec()
        {
            return new EnemySpec
            {
                Kind = kind,
                DisplayName = displayName,
                MaxHealth = maxHealth,
                MoveSpeed = moveSpeed,
                BurstCount = burstCount,
                DamagePerShot = damagePerShot,
                BurstSpacing = burstSpacing,
                BurstInterval = burstInterval,
                PreferredMinRange = preferredMinRange,
                PreferredMaxRange = preferredMaxRange,
                WindupDuration = windupDuration,
                FirstBurstSpreadDegrees = firstBurstSpreadDegrees,
                RegularSpreadDegrees = regularSpreadDegrees,
                ReactionMin = reactionMin,
                ReactionMax = reactionMax,
                VisionRange = visionRange,
                VisionHalfAngle = visionHalfAngle,
                IsMelee = isMelee,
                Element = element,
                MeleeRange = meleeRange,
                MeleeHalfAngle = meleeHalfAngle,
                ElementDps = elementDps,
                ElementDuration = elementDuration,
                ElementSlowFraction = elementSlowFraction,
                LungeSpeed = lungeSpeed,
                LungeDuration = lungeDuration
            };
        }
    }
}
