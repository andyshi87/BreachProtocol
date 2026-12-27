using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    [CreateAssetMenu(fileName = "HeroData", menuName = "破阵协议/角色数据")]
    public sealed class HeroData : ScriptableObject
    {
        [SerializeField] private HeroId id;
        [SerializeField] private string displayName = "角色";
        [SerializeField] private string role = "定位";
        [SerializeField] private float maxHealth = 150f;
        [SerializeField] private float maxShield;
        [SerializeField] private float moveSpeedMultiplier = 1f;
        [SerializeField] private string passiveName = "被动";
        [SerializeField, TextArea] private string passiveDescription = "";
        [SerializeField] private float passiveReloadMultiplier = 1f;
        [SerializeField] private float passiveFlatCooldownRefund;
        [SerializeField] private float passiveKillWindow;
        [SerializeField] private float passiveShieldDelay;
        [SerializeField] private float passiveShieldRegenPerSecond;
        [SerializeField] private float passiveHealthDelay;
        [SerializeField] private float passiveHealthRegenPerSecond;
        [SerializeField] private Color accentColor = Color.white;
        [SerializeField] private AbilityData q;
        [SerializeField] private AbilityData e;
        [SerializeField] private AbilityData x;

        public HeroId Id => id;
        public string DisplayName => displayName;
        public AbilityData QAsset => q;
        public AbilityData EAsset => e;
        public AbilityData XAsset => x;
        public Color AccentColor => accentColor;

        public HeroSpec ToSpec()
        {
            return new HeroSpec
            {
                Id = id,
                DisplayName = displayName,
                Role = role,
                MaxHealth = maxHealth,
                MaxShield = maxShield,
                MoveSpeedMultiplier = moveSpeedMultiplier,
                PassiveName = passiveName,
                PassiveDescription = passiveDescription,
                PassiveReloadMultiplier = passiveReloadMultiplier,
                PassiveFlatCooldownRefund = passiveFlatCooldownRefund,
                PassiveKillWindow = passiveKillWindow,
                PassiveShieldDelay = passiveShieldDelay,
                PassiveShieldRegenPerSecond = passiveShieldRegenPerSecond,
                PassiveHealthDelay = passiveHealthDelay,
                PassiveHealthRegenPerSecond = passiveHealthRegenPerSecond,
                Q = q != null ? q.ToSpec() : new AbilitySpec(),
                E = e != null ? e.ToSpec() : new AbilitySpec(),
                X = x != null ? x.ToSpec() : new AbilitySpec()
            };
        }
    }
}
