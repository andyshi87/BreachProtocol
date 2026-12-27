using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    /// <summary>关卡内可射击的战术终端，破坏后触发一次区域效果。</summary>
    public sealed class StageInteractable : MonoBehaviour, IDamageable
    {
        private ArenaController _arena;
        private StageDeviceEffect _effect;
        private readonly HealthState _health = new HealthState();
        private Transform _aim;
        private Renderer _screen;
        private Material _activeMaterial;
        private bool _triggered;
        private float _screenFlashTimer;

        public Team Team => Team.EnemyTeam;
        public bool IsAlive => !_triggered && !_health.IsDead;
        public Transform AimTransform => _aim ? _aim : transform;
        public StageDeviceEffect Effect => _effect;
        public string DisplayLabel => EffectLabel(_effect);
        public float HealthNormalized => _health.MaxHealth <= 0f ? 0f : _health.Health / _health.MaxHealth;

        public static StageInteractable Create(ArenaController arena, Transform parent, Vector3 position,
            StageDeviceEffect effect, float maxHealth = 120f)
        {
            if (!arena || effect == StageDeviceEffect.None)
                return null;
            GameObject root = new GameObject("战术终端_" + EffectLabel(effect));
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.layer = Layers.Enemy;
            StageInteractable device = root.AddComponent<StageInteractable>();
            device.Initialize(arena, effect, maxHealth);
            return device;
        }

        private void Initialize(ArenaController arena, StageDeviceEffect effect, float maxHealth)
        {
            _arena = arena;
            _effect = effect;
            _health.Reset(Mathf.Max(20f, maxHealth), 0f);

            BoxCollider body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.72f, 0f);
            body.size = new Vector3(1.25f, 1.44f, 0.92f);

            Material steel = WorldFactory.Industrial("Art/Textures/WallDetail", new Color(0.24f, 0.29f, 0.38f),
                0.15f, 0.58f, 0.46f, 0.95f);
            Material dark = WorldFactory.Material(new Color(0.045f, 0.055f, 0.075f), 0.65f, 0.42f);
            Color accent = EffectColor(effect);
            _activeMaterial = WorldFactory.Glow(accent, 1.8f);

            WorldFactory.Visual(PrimitiveType.Cube, "终端基座", transform, new Vector3(0f, 0.22f, 0f),
                new Vector3(1.35f, 0.44f, 1.0f), steel, true, null, Layers.Enemy);
            WorldFactory.Visual(PrimitiveType.Cube, "终端机身", transform, new Vector3(0f, 0.88f, 0f),
                new Vector3(1.05f, 0.92f, 0.72f), dark, true, null, Layers.Enemy);
            WorldFactory.Visual(PrimitiveType.Cube, "终端顶罩", transform, new Vector3(0f, 1.40f, 0.02f),
                new Vector3(1.22f, 0.12f, 0.86f), steel, true, null, Layers.Enemy);
            GameObject screen = WorldFactory.Visual(PrimitiveType.Cube, "终端状态屏", transform,
                new Vector3(0f, 0.96f, 0.375f), new Vector3(0.72f, 0.38f, 0.045f), _activeMaterial, false, null,
                Layers.Enemy);
            _screen = screen.GetComponent<Renderer>();
            WorldFactory.Visual(PrimitiveType.Cube, "终端侧灯左", transform, new Vector3(-0.56f, 0.92f, 0.31f),
                new Vector3(0.06f, 0.52f, 0.06f), _activeMaterial, false, null, Layers.Enemy);
            WorldFactory.Visual(PrimitiveType.Cube, "终端侧灯右", transform, new Vector3(0.56f, 0.92f, 0.31f),
                new Vector3(0.06f, 0.52f, 0.06f), _activeMaterial, false, null, Layers.Enemy);
            for (int i = 0; i < 3; i++)
                WorldFactory.Visual(PrimitiveType.Cube, "终端散热槽" + i, transform,
                    new Vector3(-0.28f + i * 0.28f, 0.48f, 0.515f), new Vector3(0.16f, 0.05f, 0.025f), steel,
                    false, null, Layers.Enemy);

            GameObject aim = new GameObject("终端命中参考点");
            aim.transform.SetParent(transform, false);
            aim.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            _aim = aim.transform;
        }

        public float ReceiveDamage(in DamageInfo info)
        {
            if (!IsAlive)
                return 0f;
            float applied = _health.ApplyDamage(info.Amount);
            if (applied <= 0f)
                return 0f;
            if (_screen && !_health.IsDead)
            {
                _screen.enabled = false;
                _screenFlashTimer = 0.12f;
            }
            if (_health.IsDead)
                Activate();
            return applied;
        }

        private void Update()
        {
            if (_triggered || _screenFlashTimer <= 0f)
                return;
            _screenFlashTimer -= Time.deltaTime;
            if (_screenFlashTimer <= 0f && _screen && !_screen.enabled)
                _screen.enabled = true;
        }

        private void Activate()
        {
            if (_triggered)
                return;
            _triggered = true;
            Collider[] colliders = GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;
            if (_arena)
                _arena.ActivateStageDevice(_effect, transform.position);
            Destroy(gameObject, 0.08f);
        }

        private static Color EffectColor(StageDeviceEffect effect)
        {
            switch (effect)
            {
                case StageDeviceEffect.SupplyCache: return new Color(0.20f, 0.92f, 0.58f);
                case StageDeviceEffect.OverdrivePulse: return new Color(1f, 0.38f, 0.10f);
                case StageDeviceEffect.CoolantBurst: return new Color(0.20f, 0.72f, 1f);
                case StageDeviceEffect.BossDisruptor: return new Color(1f, 0.72f, 0.16f);
                case StageDeviceEffect.AirdropBeacon: return new Color(0.24f, 0.95f, 0.68f);
                case StageDeviceEffect.ArcDischarge: return new Color(0.56f, 0.66f, 1f);
                case StageDeviceEffect.ShieldGenerator: return new Color(0.26f, 0.84f, 1f);
                case StageDeviceEffect.NanoRepair: return new Color(0.42f, 0.98f, 0.56f);
                case StageDeviceEffect.BountyScanner: return new Color(1f, 0.56f, 0.24f);
                default: return new Color(0.62f, 0.42f, 1f);
            }
        }

        private static string EffectLabel(StageDeviceEffect effect)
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
                default: return "未配置";
            }
        }
    }
}
