using UnityEngine;
using UnityEngine.InputSystem;
using BreachProtocol.Core;

namespace BreachProtocol
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "破阵协议/启动配置")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private WeaponData[] weapons;
        [SerializeField] private HeroData[] heroes;
        [SerializeField] private EnemyData[] enemies;
        [SerializeField] private WaveData[] waves;
        [SerializeField] private CampaignData campaign;

        public InputActionAsset InputActions => inputActions;
        public WeaponData[] Weapons => weapons;
        public HeroData[] Heroes => heroes;
        public EnemyData[] Enemies => enemies;
        public WaveData[] Waves => waves;
        public CampaignData Campaign => campaign;

        public WeaponSpec[] GetWeaponSpecs()
        {
            if (weapons == null || weapons.Length == 0)
                return DefaultCatalog.Weapons();
            WeaponSpec[] result = new WeaponSpec[weapons.Length];
            for (int i = 0; i < weapons.Length; i++)
                result[i] = weapons[i].ToSpec();
            return result;
        }

        public HeroSpec[] GetHeroSpecs()
        {
            if (heroes == null || heroes.Length == 0)
                return DefaultCatalog.Heroes();
            HeroSpec[] result = new HeroSpec[heroes.Length];
            for (int i = 0; i < heroes.Length; i++)
                result[i] = heroes[i].ToSpec();
            return result;
        }

        public EnemySpec[] GetEnemySpecs()
        {
            if (enemies == null || enemies.Length == 0)
                return DefaultCatalog.Enemies();
            EnemySpec[] result = new EnemySpec[enemies.Length];
            for (int i = 0; i < enemies.Length; i++)
                result[i] = enemies[i].ToSpec();
            return result;
        }

        public WaveSpec[] GetWaveSpecs()
        {
            if (waves == null || waves.Length == 0)
                return DefaultCatalog.Waves();
            WaveSpec[] result = new WaveSpec[waves.Length];
            for (int i = 0; i < waves.Length; i++)
                result[i] = waves[i].ToSpec();
            return result;
        }

        public CampaignSpec GetCampaignSpec()
        {
            return campaign ? campaign.ToSpec() : DefaultCatalog.Campaign();
        }

        public Color GetAccentColor(int index)
        {
            if (heroes != null && index >= 0 && index < heroes.Length && heroes[index] != null)
                return heroes[index].AccentColor;
            Color[] fallback =
            {
                new Color(1f, 0.38f, 0.16f),
                new Color(0.20f, 0.80f, 1f),
                new Color(0.55f, 0.65f, 1f),
                new Color(0.30f, 0.92f, 0.62f)
            };
            return fallback[Mathf.Clamp(index, 0, fallback.Length - 1)];
        }
    }
}
