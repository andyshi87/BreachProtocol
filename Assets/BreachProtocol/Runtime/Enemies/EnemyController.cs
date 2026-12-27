using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreachProtocol
{
    public sealed class EnemyController : MonoBehaviour, IDamageable
    {
        private const float HitFlashDuration = 0.18f;
        private const float AttackRevealDuration = 0.55f;
        private EnemySpec _spec;
        private AiDifficultyProfile _aiProfile;
        private ArenaController _arena;
        private readonly HealthState _health = new HealthState();
        private Transform _aimPoint;
        private Transform _muzzle;
        private GameObject _telegraph;
        private bool _dead;
        private bool _deathReported;
        private float _slowFraction;
        private float _slowRemaining;
        private float _slowDuration;
        private string _slowName;
        private float _markedRemaining;
        private float _markedDuration;
        private float _revealedRemaining;
        private float _revealedDuration;
        private float _hitFlash;
        private float _attackRevealRemaining;
        private bool _telegraphVisible;
        private Renderer[] _accentRenderers;
        private MaterialPropertyBlock _accentBlock;
        private bool _accentLit;
        private Vector3 _remoteTargetPosition;
        private float _remoteTargetYaw;
        private Animation _visualAnimation;
        private Animation[] _visualAnimations = new Animation[0];
        private string _activeVisualClip = string.Empty;
        private Vector3 _lastVisualPosition;
        private float _visualSpeed;
        private int _authoredLodLevels;
        private bool _hasAnimatedFarLod;
        private Transform[] _eclipseHalos;
        private GameObject _meleeRangeRing;
        private Transform _meleeRightRig;
        private Transform _meleeLeftRig;
        private Transform _meleeRightArmBone;
        private Transform _meleeLeftArmBone;
        private Transform _meleeRightArmTip;
        private Transform _meleeLeftArmTip;
        private float _meleeSwingPose;
        private float _meleeVisualYaw;
        private bool _usesSkeletonMeleeAnimation;
        private float _meleeFollowThrough;
        private Transform[] _leftGripUpperArms = new Transform[0];
        private Transform[] _leftGripForearms = new Transform[0];
        private Transform[] _leftGripHands = new Transform[0];
        private Transform[] _leftGripTargets = new Transform[0];
        private int _leftGripRigCount;
        private static readonly int BaseColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public Team Team => Team.EnemyTeam;
        public int NetId { get; set; }
        public bool IsRemoteView { get; private set; }
        public bool IsAlive => !_dead && !_health.IsDead;
        public Transform AimTransform => _aimPoint ? _aimPoint : transform;
        public Vector3 TargetPoint => AimTransform.position;
        public Vector3 HeadPoint
        {
            get
            {
                float aimHeight = Mathf.Max(0.6f, AimTransform.position.y - transform.position.y);
                return transform.position + Vector3.up * (aimHeight * 1.14f);
            }
        }
        public EnemySpec Spec => _spec;
        public HealthState Health => _health;
        public EnemyPerception Perception { get; private set; }
        public EnemyBrain Brain { get; private set; }
        public EnemyLocomotion Locomotion { get; private set; }
        public EnemyCombat Combat { get; private set; }
        public AiDifficultyProfile AiProfile => _aiProfile ?? AiTactics.ProfileFor(1f);
        public bool IsPhaseTwo => Combat != null && Combat.IsPhaseTwo;
        public bool HasSkeletalAnimation => _visualAnimations != null && _visualAnimations.Length > 0;
        public bool HasAnimatedFarLod => _hasAnimatedFarLod;
        public int AuthoredLodLevels => _authoredLodLevels;
        public bool UsesAuthoredMeleeWeapons { get; private set; }
        public bool UsesSkeletonMeleeAnimation => _usesSkeletonMeleeAnimation;
        public bool UsesLeftHandGripIk => _leftGripRigCount > 0;
        public int LeftHandGripRigCount => _leftGripRigCount;
        public bool UsesAuthoredEclipseHalo { get; private set; }
        public bool UsesAuthoredMeleeRecognitionRing { get; private set; }
        public bool UsesAuthoredMeleeWarning { get; private set; }
        public float SlowRemaining => _slowRemaining;
        public float SlowFraction => _slowRemaining > 0f ? _slowFraction : 0f;
        public float MovementMultiplier => 1f - SlowFraction;
        public float MarkedRemaining => _markedRemaining;
        public float RevealedRemaining => _revealedRemaining;
        public bool IsMarked => _markedRemaining > 0f;
        public bool IsRevealed => _revealedRemaining > 0f;
        public bool IsBounty { get; private set; }
        public bool IsElite => _spec != null && _spec.IsElite;
        public EliteAffix EliteAffix => _spec != null ? _spec.Elite : EliteAffix.None;
        public bool IsTelegraphing => _telegraphVisible;
        public Vector3 MarkerPosition => transform.position + Vector3.up *
            (_spec != null && _spec.IsBoss ? 3.35f : _spec != null && _spec.IsElite ? 3.05f : 2.35f);
        public float HealthNormalized => _health.MaxHealth <= 0f ? 0f : Mathf.Clamp01(_health.Health / _health.MaxHealth);
        public float HitFlashRemaining => _hitFlash;
        public float AttackRevealRemaining => _attackRevealRemaining;

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            ApplyLeftHandGripIk();
        }

        public void Initialize(ArenaController arena, EnemySpec spec, Vector3 spawnPosition, PlayerController player)
        {
            _arena = arena;
            _spec = spec;
            _aiProfile = arena != null ? arena.AiProfile : AiTactics.ProfileFor(1f);
            _health.Reset(spec.MaxHealth, 0f);
            transform.position = spawnPosition;
            BuildBody();
            if (_spec.IsElite)
                ApplyElitePresentation();
            Vector3 look = player ? player.transform.position - transform.position : Vector3.forward;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);

            Perception = gameObject.AddComponent<EnemyPerception>();
            Brain = gameObject.AddComponent<EnemyBrain>();
            Locomotion = gameObject.AddComponent<EnemyLocomotion>();
            Combat = gameObject.AddComponent<EnemyCombat>();

            Locomotion.Initialize(spec, spawnPosition);
            Perception.Initialize(this, player, spec, _aimPoint, _aiProfile);
            Brain.Initialize(this, spec, Perception, _aiProfile);
            Locomotion.Stuck += Brain.NotifyStuck;
            Combat.Initialize(this, spec, Perception, Brain, arena, player, _muzzle, _aiProfile);
        }

        public void AlertAllies(Vector3 position, float radius)
        {
            if (_arena)
                _arena.AlertEnemies(this, position, radius);
        }

        /// <summary>客户端上的远端敌人视图：保留受击区、外观与标记表现，不运行感知、决策或寻路。</summary>
        public void InitializeRemote(ArenaController arena, EnemySpec spec, int netId, Vector3 position)
        {
            _arena = arena;
            _spec = spec;
            NetId = netId;
            IsRemoteView = true;
            _health.Reset(spec.MaxHealth, 0f);
            transform.position = position;
            _remoteTargetPosition = position;
            BuildBody();
            if (_spec.IsElite)
                ApplyElitePresentation();
        }

        public void ApplyRemoteSnapshot(in LanEnemySnapshot snapshot)
        {
            if (!IsRemoteView)
                return;
            _remoteTargetPosition = snapshot.Position;
            _remoteTargetYaw = snapshot.Yaw;
            float previous = _health.Health;
            _health.RestoreSnapshot(snapshot.MaxHealth, snapshot.Health, 0f, 0f, 0f, 0f, 0f, 0f);
            if (snapshot.Health < previous - 0.01f)
                _hitFlash = HitFlashDuration;
            _slowFraction = Mathf.Clamp01(snapshot.SlowFraction / 100f);
            _slowRemaining = snapshot.SlowRemaining;
            _markedRemaining = (snapshot.Flags & 1) != 0 ? 0.30f : 0f;
            _revealedRemaining = (snapshot.Flags & 2) != 0 ? 0.30f : 0f;
            SetTelegraph((snapshot.Flags & 4) != 0);
        }

        public void TickRemote(float deltaTime)
        {
            if (!IsRemoteView || deltaTime <= 0f)
                return;
            transform.position = Vector3.MoveTowards(transform.position, _remoteTargetPosition, 24f * deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _remoteTargetYaw, 0f),
                Mathf.Clamp01(deltaTime * 14f));
            TickTimers(deltaTime);
        }

        public void SetRemoteHealth(float health, float maxHealth)
        {
            RestoreVisualHealth(health, maxHealth);
        }

        private void RestoreVisualHealth(float health, float maxHealth)
        {
            _health.RestoreSnapshot(maxHealth, health, 0f, 0f, 0f, 0f, 0f, 0f);
        }

        private void BuildBody()
        {
            _visualAnimation = null;
            _visualAnimations = new Animation[0];
            _hasAnimatedFarLod = false;
            _authoredLodLevels = 0;
            UsesAuthoredMeleeWeapons = false;
            UsesAuthoredEclipseHalo = false;
            UsesAuthoredMeleeRecognitionRing = false;
            UsesAuthoredMeleeWarning = false;
            _usesSkeletonMeleeAnimation = false;
            _meleeFollowThrough = 0f;
            _leftGripUpperArms = new Transform[0];
            _leftGripForearms = new Transform[0];
            _leftGripHands = new Transform[0];
            _leftGripTargets = new Transform[0];
            _leftGripRigCount = 0;
            float scale = _spec.Kind == EnemyKind.Boss ? 1.42f :
                _spec.Kind == EnemyKind.Heavy ? 1.15f :
                _spec.Kind == EnemyKind.FrostBruiser ? 1.24f :
                _spec.Kind == EnemyKind.FlameRaider ? 1.0f :
                _spec.Kind == EnemyKind.ShockStalker ? 1.03f :
                _spec.Kind == EnemyKind.Rifleman ? 1.04f : 0.98f;
            GameObject visual = new GameObject("敌人模型");
            visual.transform.SetParent(transform, false);
            visual.transform.localScale = Vector3.one * scale;

            Color baseColor;
            Color dark;
            Color mark;
            Color armor;
            switch (_spec.Kind)
            {
                case EnemyKind.Rifleman:
                    baseColor = new Color(0.55f, 0.22f, 0.10f);
                    dark = new Color(0.26f, 0.10f, 0.06f);
                    mark = new Color(1f, 0.48f, 0.16f);
                    armor = new Color(0.25f, 0.18f, 0.13f);
                    break;
                case EnemyKind.Heavy:
                    baseColor = new Color(0.42f, 0.08f, 0.10f);
                    dark = new Color(0.20f, 0.04f, 0.05f);
                    mark = new Color(1f, 0.12f, 0.10f);
                    armor = new Color(0.15f, 0.15f, 0.18f);
                    break;
                case EnemyKind.Boss:
                    baseColor = new Color(0.34f, 0.055f, 0.075f);
                    dark = new Color(0.11f, 0.025f, 0.035f);
                    mark = new Color(1f, 0.60f, 0.12f);
                    armor = new Color(0.12f, 0.13f, 0.16f);
                    break;
                case EnemyKind.FlameRaider:
                    baseColor = new Color(0.72f, 0.20f, 0.06f);
                    dark = new Color(0.26f, 0.07f, 0.03f);
                    mark = new Color(1f, 0.48f, 0.08f);
                    armor = new Color(0.24f, 0.12f, 0.08f);
                    break;
                case EnemyKind.FrostBruiser:
                    baseColor = new Color(0.16f, 0.46f, 0.62f);
                    dark = new Color(0.06f, 0.18f, 0.28f);
                    mark = new Color(0.34f, 0.88f, 1f);
                    armor = new Color(0.12f, 0.28f, 0.38f);
                    break;
                case EnemyKind.ShockStalker:
                    baseColor = new Color(0.34f, 0.20f, 0.62f);
                    dark = new Color(0.12f, 0.07f, 0.24f);
                    mark = new Color(0.68f, 0.46f, 1f);
                    armor = new Color(0.18f, 0.14f, 0.32f);
                    break;
                default:
                    baseColor = new Color(0.62f, 0.10f, 0.09f);
                    dark = new Color(0.27f, 0.06f, 0.06f);
                    mark = new Color(1f, 0.17f, 0.10f);
                    armor = new Color(0.19f, 0.16f, 0.16f);
                    break;
            }

            Material torsoShell = WorldFactory.Textured("Art/Textures/ArmorPlates",
                new Color(Mathf.Clamp01(baseColor.r * 1.55f + 0.05f), Mathf.Clamp01(baseColor.g * 2.1f + 0.04f),
                    Mathf.Clamp01(baseColor.b * 2.1f + 0.04f)), 0.42f, 0.48f, 0.28f);
            Material headShell = WorldFactory.Textured("Art/Textures/ArmorPlates", new Color(0.92f, 0.30f, 0.21f),
                0.38f, 0.48f, 0.20f);
            Material limbFabric = WorldFactory.Textured("Art/Textures/UndersuitWeave",
                new Color(Mathf.Clamp01(dark.r * 1.55f + 0.07f), Mathf.Clamp01(dark.g * 1.65f + 0.07f),
                    Mathf.Clamp01(dark.b * 1.75f + 0.08f)), 0.14f, 0.30f, 1.28f);

            CreateHitPart(visual.transform, "躯干", LowPolyMeshLibrary.TaperedPrism,
                new Vector3(0f, 1.16f, 0f), new Vector3(0.80f, 1.02f, 0.48f),
                baseColor, HitZoneType.Torso, torsoShell);
            CreateHitPart(visual.transform, "头部", LowPolyMeshLibrary.RoundedShell,
                new Vector3(0f, 1.78f, 0f), new Vector3(0.47f, 0.52f, 0.47f),
                new Color(0.86f, 0.16f, 0.10f), HitZoneType.Head, headShell);
            CreateHitPart(visual.transform, "左臂", LowPolyMeshLibrary.TaperedPrism,
                new Vector3(-0.49f, 1.13f, 0f), new Vector3(0.23f, 0.82f, 0.28f),
                dark, HitZoneType.Limb, limbFabric, Quaternion.Euler(0f, 0f, -7f));
            CreateHitPart(visual.transform, "右臂", LowPolyMeshLibrary.TaperedPrism,
                new Vector3(0.49f, 1.13f, 0f), new Vector3(0.23f, 0.82f, 0.28f),
                dark, HitZoneType.Limb, limbFabric, Quaternion.Euler(0f, 0f, 7f));
            CreateHitPart(visual.transform, "左腿", LowPolyMeshLibrary.TaperedPrism,
                new Vector3(-0.19f, 0.42f, 0f), new Vector3(0.27f, 0.86f, 0.31f),
                dark, HitZoneType.Limb, limbFabric, Quaternion.Euler(0f, 0f, -2.5f));
            CreateHitPart(visual.transform, "右腿", LowPolyMeshLibrary.TaperedPrism,
                new Vector3(0.19f, 0.42f, 0f), new Vector3(0.27f, 0.86f, 0.31f),
                dark, HitZoneType.Limb, limbFabric, Quaternion.Euler(0f, 0f, 2.5f));

            Material armorMaterial = WorldFactory.Textured("Art/Textures/ArmorPlates",
                new Color(Mathf.Clamp01(armor.r * 2.4f + 0.18f), Mathf.Clamp01(armor.g * 2.4f + 0.18f),
                    Mathf.Clamp01(armor.b * 2.4f + 0.18f)), 0.54f, 0.52f, 0.30f);
            Material darkMaterial = WorldFactory.Textured("Art/Textures/GunmetalDetail",
                new Color(Mathf.Clamp01(dark.r * 1.8f + 0.08f), Mathf.Clamp01(dark.g * 1.8f + 0.08f),
                    Mathf.Clamp01(dark.b * 1.8f + 0.08f)), 0.40f, 0.46f, 1.18f);
            Material markMaterial = WorldFactory.Glow(mark, 1.6f);
            Material brightMaterial = WorldFactory.Glow(Color.Lerp(mark, Color.white, 0.35f), 2.0f);

            WorldFactory.RoundedShell("头盔", visual.transform, new Vector3(0f, 2.00f, 0f),
                new Vector3(0.51f, 0.25f, 0.50f), armorMaterial, false, null, Layers.Enemy);
            Renderer visor = WorldFactory.VisualCube("护目镜", visual.transform, new Vector3(0f, 1.80f, 0.222f),
                new Vector3(0.36f, 0.075f, 0.03f), markMaterial, false, null, Layers.Enemy).GetComponent<Renderer>();
            WorldFactory.VisualCube("护目镜侧条", visual.transform, new Vector3(0f, 1.80f, 0.01f),
                new Vector3(0.445f, 0.07f, 0.16f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.TaperedPrism("胸甲", visual.transform, new Vector3(0f, 1.23f, 0.205f),
                new Vector3(0.65f, 0.55f, 0.16f), armorMaterial, false, null, Layers.Enemy);
            Renderer chestGlow = WorldFactory.VisualCube("胸口亮标", visual.transform, new Vector3(0f, 1.35f, 0.248f),
                new Vector3(0.24f, 0.11f, 0.025f), brightMaterial, false, null, Layers.Enemy).GetComponent<Renderer>();
            WorldFactory.VisualCube("腰带", visual.transform, new Vector3(0f, 0.70f, 0f),
                new Vector3(0.76f, 0.09f, 0.44f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.TaperedPrism("背包", visual.transform, new Vector3(0f, 1.18f, -0.28f),
                new Vector3(0.50f, 0.60f, 0.25f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.VisualCube("护颈", visual.transform, new Vector3(0f, 1.55f, 0f),
                new Vector3(0.54f, 0.12f, 0.37f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.VisualCube("面罩", visual.transform, new Vector3(0f, 1.67f, 0.222f),
                new Vector3(0.27f, 0.13f, 0.035f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.TaperedPrism("左大腿甲", visual.transform, new Vector3(-0.19f, 0.55f, 0.155f),
                new Vector3(0.23f, 0.36f, 0.08f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.TaperedPrism("右大腿甲", visual.transform, new Vector3(0.19f, 0.55f, 0.155f),
                new Vector3(0.23f, 0.36f, 0.08f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.TaperedPrism("左胫甲", visual.transform, new Vector3(-0.19f, 0.20f, 0.158f),
                new Vector3(0.22f, 0.32f, 0.08f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.TaperedPrism("右胫甲", visual.transform, new Vector3(0.19f, 0.20f, 0.158f),
                new Vector3(0.22f, 0.32f, 0.08f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.VisualCube("左腰包", visual.transform, new Vector3(-0.405f, 0.76f, 0.04f),
                new Vector3(0.10f, 0.22f, 0.24f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.VisualCube("右腰包", visual.transform, new Vector3(0.405f, 0.76f, 0.04f),
                new Vector3(0.10f, 0.22f, 0.24f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("左护膝", visual.transform, new Vector3(-0.19f, 0.34f, 0.165f),
                new Vector3(0.24f, 0.21f, 0.15f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("右护膝", visual.transform, new Vector3(0.19f, 0.34f, 0.165f),
                new Vector3(0.24f, 0.21f, 0.15f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("左肘甲", visual.transform, new Vector3(-0.51f, 1.12f, -0.01f),
                new Vector3(0.20f, 0.22f, 0.21f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("右肘甲", visual.transform, new Vector3(0.51f, 1.12f, -0.01f),
                new Vector3(0.20f, 0.22f, 0.21f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("左手", visual.transform, new Vector3(-0.40f, 0.96f, 0.28f),
                new Vector3(0.19f, 0.19f, 0.23f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("右手", visual.transform, new Vector3(0.41f, 1.04f, 0.41f),
                new Vector3(0.19f, 0.19f, 0.23f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.BeveledBox("左战靴", visual.transform, new Vector3(-0.19f, 0.07f, 0.07f),
                new Vector3(0.27f, 0.16f, 0.42f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.BeveledBox("右战靴", visual.transform, new Vector3(0.19f, 0.07f, 0.07f),
                new Vector3(0.27f, 0.16f, 0.42f), darkMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("左靴头", visual.transform, new Vector3(-0.19f, 0.105f, 0.25f),
                new Vector3(0.25f, 0.15f, 0.20f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("右靴头", visual.transform, new Vector3(0.19f, 0.105f, 0.25f),
                new Vector3(0.25f, 0.15f, 0.20f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("左髋甲", visual.transform, new Vector3(-0.31f, 0.73f, 0.04f),
                new Vector3(0.22f, 0.26f, 0.34f), armorMaterial, false,
                Quaternion.Euler(0f, 0f, -9f), Layers.Enemy);
            WorldFactory.RoundedShell("右髋甲", visual.transform, new Vector3(0.31f, 0.73f, 0.04f),
                new Vector3(0.22f, 0.26f, 0.34f), armorMaterial, false,
                Quaternion.Euler(0f, 0f, 9f), Layers.Enemy);
            WorldFactory.BeveledBox("腰扣", visual.transform, new Vector3(0f, 0.70f, 0.235f),
                new Vector3(0.16f, 0.12f, 0.055f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.VisualCube("腰扣亮芯", visual.transform, new Vector3(0f, 0.70f, 0.268f),
                new Vector3(0.065f, 0.035f, 0.022f), markMaterial, false, null, Layers.Enemy);
            WorldFactory.TaperedPrism("左腹甲", visual.transform, new Vector3(-0.14f, 0.93f, 0.165f),
                new Vector3(0.21f, 0.25f, 0.10f), armorMaterial, false,
                Quaternion.Euler(0f, 0f, -5f), Layers.Enemy);
            WorldFactory.TaperedPrism("右腹甲", visual.transform, new Vector3(0.14f, 0.93f, 0.165f),
                new Vector3(0.21f, 0.25f, 0.10f), armorMaterial, false,
                Quaternion.Euler(0f, 0f, 5f), Layers.Enemy);
            WorldFactory.RoundedShell("左护臂", visual.transform, new Vector3(-0.49f, 1.01f, 0.16f),
                new Vector3(0.21f, 0.28f, 0.25f), armorMaterial, false,
                Quaternion.Euler(24f, 0f, -7f), Layers.Enemy);
            WorldFactory.RoundedShell("右护臂", visual.transform, new Vector3(0.50f, 1.05f, 0.24f),
                new Vector3(0.21f, 0.28f, 0.25f), armorMaterial, false,
                Quaternion.Euler(24f, 0f, 7f), Layers.Enemy);
            WorldFactory.BeveledBox("左护颈翼", visual.transform, new Vector3(-0.26f, 1.55f, 0.08f),
                new Vector3(0.13f, 0.19f, 0.28f), armorMaterial, false,
                Quaternion.Euler(0f, 0f, -12f), Layers.Enemy);
            WorldFactory.BeveledBox("右护颈翼", visual.transform, new Vector3(0.26f, 1.55f, 0.08f),
                new Vector3(0.13f, 0.19f, 0.28f), armorMaterial, false,
                Quaternion.Euler(0f, 0f, 12f), Layers.Enemy);
            WorldFactory.BeveledBox("头盔眉脊", visual.transform, new Vector3(0f, 1.89f, 0.215f),
                new Vector3(0.36f, 0.055f, 0.075f), armorMaterial, false, null, Layers.Enemy);
            WorldFactory.RoundedShell("下颌护甲", visual.transform, new Vector3(0f, 1.635f, 0.19f),
                new Vector3(0.32f, 0.17f, 0.18f), darkMaterial, false, null, Layers.Enemy);

            bool boss = _spec.Kind == EnemyKind.Boss;
            bool heavy = _spec.Kind == EnemyKind.Heavy || boss;
            float shoulderWidth = boss ? 0.46f : heavy ? 0.38f : 0.32f;
            float shoulderHeight = boss ? 0.34f : heavy ? 0.27f : 0.22f;
            float shoulderDepth = boss ? 0.55f : heavy ? 0.50f : 0.44f;
            WorldFactory.RoundedShell("左肩甲", visual.transform, new Vector3(-0.55f, 1.56f, 0f),
                new Vector3(shoulderWidth, shoulderHeight, shoulderDepth), armorMaterial, false,
                Quaternion.Euler(0f, 0f, -10f), Layers.Enemy);
            WorldFactory.RoundedShell("右肩甲", visual.transform, new Vector3(0.55f, 1.56f, 0f),
                new Vector3(shoulderWidth, shoulderHeight, shoulderDepth), armorMaterial, false,
                Quaternion.Euler(0f, 0f, 10f), Layers.Enemy);
            WorldFactory.BeveledBox("左肩甲灯条", visual.transform, new Vector3(-0.59f, 1.66f, 0.135f),
                new Vector3(0.18f, 0.028f, 0.05f), markMaterial, false,
                Quaternion.Euler(0f, 0f, -10f), Layers.Enemy);
            WorldFactory.BeveledBox("右肩甲灯条", visual.transform, new Vector3(0.59f, 1.66f, 0.135f),
                new Vector3(0.18f, 0.028f, 0.05f), markMaterial, false,
                Quaternion.Euler(0f, 0f, 10f), Layers.Enemy);
            Renderer armStripeLeft = WorldFactory.VisualCube("左臂亮条", visual.transform, new Vector3(-0.50f, 1.22f, 0.142f),
                new Vector3(0.10f, 0.22f, 0.025f), markMaterial, false, null, Layers.Enemy).GetComponent<Renderer>();
            Renderer armStripeRight = WorldFactory.VisualCube("右臂亮条", visual.transform, new Vector3(0.50f, 1.22f, 0.142f),
                new Vector3(0.10f, 0.22f, 0.025f), markMaterial, false, null, Layers.Enemy).GetComponent<Renderer>();
            WorldFactory.BeveledBox("武器轮廓", visual.transform, new Vector3(0.48f, 1.20f, 0.35f),
                new Vector3(0.14f, 0.14f, 0.75f), WorldFactory.Material(new Color(0.10f, 0.10f, 0.12f), 0.6f, 0.4f),
                false, null, Layers.Enemy);
            WorldFactory.VisualCube("枪口饰块", visual.transform, new Vector3(0.48f, 1.20f, 0.75f),
                new Vector3(0.08f, 0.08f, 0.08f), markMaterial, false, null, Layers.Enemy);

            if (_spec.Kind == EnemyKind.Assault)
            {
                WorldFactory.VisualCube("头盔天线", visual.transform, new Vector3(0.18f, 2.14f, -0.05f),
                    new Vector3(0.025f, 0.24f, 0.025f), armorMaterial, false, null, Layers.Enemy);
                WorldFactory.TaperedPrism("轻型肩撑", visual.transform, new Vector3(-0.32f, 1.54f, -0.05f),
                    new Vector3(0.25f, 0.20f, 0.36f), darkMaterial, false, null, Layers.Enemy);
                _accentRenderers = new[] { visor, chestGlow, armStripeLeft, armStripeRight };
            }
            else if (_spec.Kind == EnemyKind.Rifleman)
            {
                WorldFactory.VisualCube("步枪兵瞄镜", visual.transform, new Vector3(0.48f, 1.34f, 0.26f),
                    new Vector3(0.10f, 0.10f, 0.28f), darkMaterial, false, null, Layers.Enemy);
                WorldFactory.TaperedPrism("长枪管", visual.transform, new Vector3(0.48f, 1.20f, 0.68f),
                    new Vector3(0.09f, 0.46f, 0.09f), armorMaterial, false,
                    Quaternion.Euler(90f, 0f, 0f), Layers.Enemy);
                WorldFactory.BeveledBox("步枪兵弹匣", visual.transform, new Vector3(0.48f, 1.05f, 0.38f),
                    new Vector3(0.085f, 0.17f, 0.12f), armorMaterial, false,
                    Quaternion.Euler(-12f, 0f, 0f), Layers.Enemy);
                _accentRenderers = new[] { visor, chestGlow, armStripeLeft, armStripeRight };
            }
            else if (_spec.Kind == EnemyKind.Heavy)
            {
                Renderer backLight = WorldFactory.VisualCube("重装兵背灯", visual.transform,
                    new Vector3(0f, 1.36f, -0.37f), new Vector3(0.20f, 0.08f, 0.03f), brightMaterial, false, null,
                    Layers.Enemy).GetComponent<Renderer>();
                WorldFactory.TaperedPrism("左肩动力筒", visual.transform, new Vector3(-0.62f, 1.39f, -0.24f),
                    new Vector3(0.20f, 0.45f, 0.20f), darkMaterial, false, null, Layers.Enemy);
                WorldFactory.TaperedPrism("右肩动力筒", visual.transform, new Vector3(0.62f, 1.39f, -0.24f),
                    new Vector3(0.20f, 0.45f, 0.20f), darkMaterial, false, null, Layers.Enemy);
                WorldFactory.RoundedShell("左动力筒顶盖", visual.transform, new Vector3(-0.62f, 1.64f, -0.24f),
                    new Vector3(0.23f, 0.14f, 0.23f), armorMaterial, false, null, Layers.Enemy);
                WorldFactory.RoundedShell("右动力筒顶盖", visual.transform, new Vector3(0.62f, 1.64f, -0.24f),
                    new Vector3(0.23f, 0.14f, 0.23f), armorMaterial, false, null, Layers.Enemy);
                WorldFactory.FacetedCylinder("左背罐", visual.transform, new Vector3(-0.17f, 1.20f, -0.43f),
                    new Vector3(0.16f, 0.48f, 0.16f), armorMaterial, false, null, Layers.Enemy);
                WorldFactory.FacetedCylinder("右背罐", visual.transform, new Vector3(0.17f, 1.20f, -0.43f),
                    new Vector3(0.16f, 0.48f, 0.16f), armorMaterial, false, null, Layers.Enemy);
                _accentRenderers = new[] { visor, chestGlow, armStripeLeft, armStripeRight, backLight };
            }
            else
            {
                WorldFactory.BeveledBox("首领转管机炮机匣", visual.transform,
                    new Vector3(0.42f, 0.92f, 0.48f), new Vector3(0.36f, 0.30f, 0.72f),
                    darkMaterial, false, null, Layers.Enemy);
                WorldFactory.BeveledBox("首领机炮弹鼓", visual.transform, new Vector3(0.42f, 0.69f, 0.55f),
                    new Vector3(0.34f, 0.25f, 0.42f), armorMaterial, false, null, Layers.Enemy);
                WorldFactory.BeveledBox("首领供弹槽", visual.transform, new Vector3(0.42f, 0.80f, 0.27f),
                    new Vector3(0.20f, 0.13f, 0.34f), darkMaterial, false,
                    Quaternion.Euler(-18f, 0f, 0f), Layers.Enemy);
                Vector3[] barrelOffsets =
                {
                    new Vector3(-0.085f, 0.065f, 0f),
                    new Vector3(0.085f, 0.065f, 0f),
                    new Vector3(-0.085f, -0.065f, 0f),
                    new Vector3(0.085f, -0.065f, 0f),
                    new Vector3(0f, 0f, 0f)
                };
                for (int barrel = 0; barrel < barrelOffsets.Length; barrel++)
                {
                    Vector3 offset = barrelOffsets[barrel];
                    WorldFactory.FacetedCylinder("首领机炮炮管" + barrel, visual.transform,
                        new Vector3(0.42f + offset.x, 0.92f + offset.y, 0.96f),
                        new Vector3(0.070f, 0.66f, 0.070f), armorMaterial, false,
                        Quaternion.Euler(90f, 0f, 0f), Layers.Enemy);
                }
                WorldFactory.FacetedCylinder("首领机炮炮口箍", visual.transform,
                    new Vector3(0.42f, 0.92f, 1.30f), new Vector3(0.23f, 0.045f, 0.23f),
                    markMaterial, false, Quaternion.Euler(90f, 0f, 0f), Layers.Enemy);
                Renderer heart = WorldFactory.RoundedShell("首领胸部核心", visual.transform,
                    new Vector3(0f, 1.37f, 0.287f), new Vector3(0.24f, 0.24f, 0.10f), brightMaterial,
                    false, null, Layers.Enemy).GetComponent<Renderer>();
                WorldFactory.TaperedPrism("左首领冠角", visual.transform, new Vector3(-0.34f, 2.08f, -0.04f),
                    new Vector3(0.13f, 0.46f, 0.13f), markMaterial, false,
                    Quaternion.Euler(0f, 0f, -32f), Layers.Enemy);
                WorldFactory.TaperedPrism("右首领冠角", visual.transform, new Vector3(0.34f, 2.08f, -0.04f),
                    new Vector3(0.13f, 0.46f, 0.13f), markMaterial, false,
                    Quaternion.Euler(0f, 0f, 32f), Layers.Enemy);
                WorldFactory.RoundedShell("左冠角基座", visual.transform, new Vector3(-0.34f, 1.92f, -0.04f),
                    new Vector3(0.20f, 0.22f, 0.22f), armorMaterial, false, null, Layers.Enemy);
                WorldFactory.RoundedShell("右冠角基座", visual.transform, new Vector3(0.34f, 1.92f, -0.04f),
                    new Vector3(0.20f, 0.22f, 0.22f), armorMaterial, false, null, Layers.Enemy);
                WorldFactory.BeveledBox("首领左胸侧翼", visual.transform, new Vector3(-0.27f, 1.27f, 0.22f),
                    new Vector3(0.18f, 0.36f, 0.11f), armorMaterial, false,
                    Quaternion.Euler(0f, 0f, -11f), Layers.Enemy);
                WorldFactory.BeveledBox("首领右胸侧翼", visual.transform, new Vector3(0.27f, 1.27f, 0.22f),
                    new Vector3(0.18f, 0.36f, 0.11f), armorMaterial, false,
                    Quaternion.Euler(0f, 0f, 11f), Layers.Enemy);
                WorldFactory.TaperedPrism("左肩线圈", visual.transform, new Vector3(-0.66f, 1.35f, -0.20f),
                    new Vector3(0.23f, 0.58f, 0.23f), darkMaterial, false, null, Layers.Enemy);
                WorldFactory.TaperedPrism("右肩线圈", visual.transform, new Vector3(0.66f, 1.35f, -0.20f),
                    new Vector3(0.23f, 0.58f, 0.23f), darkMaterial, false, null, Layers.Enemy);
                Renderer backCore = WorldFactory.RoundedShell("首领背部熔炉", visual.transform,
                    new Vector3(0f, 1.37f, -0.40f), new Vector3(0.30f, 0.30f, 0.16f), brightMaterial,
                    false, null, Layers.Enemy).GetComponent<Renderer>();
                _accentRenderers = new[] { visor, chestGlow, armStripeLeft, armStripeRight, heart, backCore };
            }

            bool authoredModel = false;
            bool authoredMeleeWeapons = false;
            bool stormAvailable = ModelLibrary.Exists("Models/boss_storm_marshal");
            bool eclipseAvailable = ModelLibrary.Exists("Models/boss_eclipse_warden");
            bool stormModel = _spec.IsStormMarshal && stormAvailable;
            bool eclipseModel = _spec.IsEclipseWarden && eclipseAvailable;
            bool eclipseFallback = _spec.IsEclipseWarden && !eclipseModel && stormAvailable;
            bool breacherModel = _spec.BossPattern == BossPattern.Breacher &&
                                 ModelLibrary.Exists("Models/boss_breacher");
            bool moltenModel = _spec.BossPattern == BossPattern.MoltenOverlord &&
                               ModelLibrary.Exists("Models/boss_molten_overlord");
            bool standardBossModel = _spec.IsBoss && _spec.BossPattern == BossPattern.Standard &&
                                     ModelLibrary.Exists("Models/boss_standard");
            bool mw67StandardBossModel = _spec.IsBoss && _spec.BossPattern == BossPattern.Standard &&
                                         ModelLibrary.Exists("Models/mw67_boss_standard");
            bool mw67BreacherModel = _spec.IsBoss && _spec.BossPattern == BossPattern.Breacher &&
                                     ModelLibrary.Exists("Models/mw67_boss_breacher");
            bool mw67MoltenModel = _spec.IsBoss && _spec.BossPattern == BossPattern.MoltenOverlord &&
                                   ModelLibrary.Exists("Models/mw67_boss_molten_overlord");
            bool mw67StormModel = _spec.IsBoss && _spec.IsStormMarshal &&
                                  ModelLibrary.Exists("Models/mw67_boss_storm_marshal");
            bool mw67EclipseModel = _spec.IsBoss && _spec.IsEclipseWarden &&
                                    ModelLibrary.Exists("Models/mw67_boss_eclipse_warden");
            bool dedicatedBossModel = stormModel || eclipseModel || eclipseFallback || breacherModel ||
                                      moltenModel || standardBossModel || mw67StandardBossModel ||
                                      mw67BreacherModel || mw67MoltenModel || mw67StormModel ||
                                      mw67EclipseModel;
            bool riflemanModel = _spec.Kind == EnemyKind.Rifleman &&
                                 ModelLibrary.Exists("Models/enemy_rifleman");
            bool mw67RiflemanModel = _spec.Kind == EnemyKind.Rifleman &&
                                     ModelLibrary.Exists("Models/mw67_enemy_rifleman");
            bool heavyModel = _spec.Kind == EnemyKind.Heavy && ModelLibrary.Exists("Models/enemy_heavy");
            bool mw67HeavyModel = _spec.Kind == EnemyKind.Heavy &&
                                  ModelLibrary.Exists("Models/mw67_enemy_heavy");
            bool mw67AssaultModel = _spec.Kind == EnemyKind.Assault &&
                                    ModelLibrary.Exists("Models/mw67_enemy_assault");
            string mw67MeleePath = _spec.Kind == EnemyKind.FlameRaider
                ? "Models/mw67_enemy_melee_flame"
                : _spec.Kind == EnemyKind.FrostBruiser
                    ? "Models/mw67_enemy_melee_frost"
                    : _spec.Kind == EnemyKind.ShockStalker
                        ? "Models/mw67_enemy_melee_shock"
                        : string.Empty;
            if (!_spec.IsMelee || !ModelLibrary.Exists(mw67MeleePath))
                mw67MeleePath = string.Empty;
            string baseModelPath;
            string baseLodPath;
            if (!string.IsNullOrEmpty(mw67MeleePath))
            {
                authoredMeleeWeapons = true;
                baseModelPath = mw67MeleePath;
                baseLodPath = mw67MeleePath + "_lod1";
            }
            else if (_spec.IsMelee)
            {
                string meleeModelPath = _spec.Kind == EnemyKind.FlameRaider
                    ? "Models/enemy_melee_flame"
                    : _spec.Kind == EnemyKind.FrostBruiser
                        ? "Models/enemy_melee_frost"
                        : "Models/enemy_melee_shock";
                string meleeLodPath = meleeModelPath + "_lod1";
                authoredMeleeWeapons = ModelLibrary.Exists(meleeModelPath);
                baseModelPath = authoredMeleeWeapons
                    ? meleeModelPath
                    : ModelLibrary.Exists("Models/enemy_melee") ? "Models/enemy_melee" : "Models/enemy_assault";
                baseLodPath = authoredMeleeWeapons
                    ? meleeLodPath
                    : baseModelPath == "Models/enemy_melee"
                        ? "Models/enemy_melee_lod1"
                        : "Models/enemy_assault_lod1";
            }
            else
            {
                if (mw67RiflemanModel)
                {
                    baseModelPath = "Models/mw67_enemy_rifleman";
                    baseLodPath = "Models/mw67_enemy_rifleman_lod1";
                }
                else if (mw67HeavyModel)
                {
                    baseModelPath = "Models/mw67_enemy_heavy";
                    baseLodPath = "Models/mw67_enemy_heavy_lod1";
                }
                else if (mw67AssaultModel)
                {
                    baseModelPath = "Models/mw67_enemy_assault";
                    baseLodPath = "Models/mw67_enemy_assault_lod1";
                }
                else if (riflemanModel)
                {
                    baseModelPath = "Models/enemy_rifleman";
                    baseLodPath = "Models/enemy_rifleman_lod1";
                }
                else if (heavyModel)
                {
                    baseModelPath = "Models/enemy_heavy";
                    baseLodPath = "Models/enemy_heavy_lod1";
                }
                else
                {
                    baseModelPath = "Models/enemy_assault";
                    baseLodPath = "Models/enemy_assault_lod1";
                }
            }

            string authoredPath;
            string authoredLodPath;
            if (mw67EclipseModel)
            {
                authoredPath = "Models/mw67_boss_eclipse_warden";
                authoredLodPath = "Models/mw67_boss_eclipse_warden_lod1";
            }
            else if (mw67StormModel)
            {
                authoredPath = "Models/mw67_boss_storm_marshal";
                authoredLodPath = "Models/mw67_boss_storm_marshal_lod1";
            }
            else if (mw67MoltenModel)
            {
                authoredPath = "Models/mw67_boss_molten_overlord";
                authoredLodPath = "Models/mw67_boss_molten_overlord_lod1";
            }
            else if (mw67BreacherModel)
            {
                authoredPath = "Models/mw67_boss_breacher";
                authoredLodPath = "Models/mw67_boss_breacher_lod1";
            }
            else if (mw67StandardBossModel)
            {
                authoredPath = "Models/mw67_boss_standard";
                authoredLodPath = "Models/mw67_boss_standard_lod1";
            }
            else if (eclipseModel)
            {
                authoredPath = "Models/boss_eclipse_warden";
                authoredLodPath = "Models/boss_eclipse_warden_lod1";
            }
            else if (stormModel || eclipseFallback)
            {
                authoredPath = "Models/boss_storm_marshal";
                authoredLodPath = "Models/boss_storm_marshal_lod1";
            }
            else if (breacherModel)
            {
                authoredPath = "Models/boss_breacher";
                authoredLodPath = "Models/boss_breacher_lod1";
            }
            else if (moltenModel)
            {
                authoredPath = "Models/boss_molten_overlord";
                authoredLodPath = "Models/boss_molten_overlord_lod1";
            }
            else if (standardBossModel)
            {
                authoredPath = "Models/boss_standard";
                authoredLodPath = "Models/boss_standard_lod1";
            }
            else
            {
                authoredPath = baseModelPath;
                authoredLodPath = baseLodPath;
            }
            if (ModelLibrary.Exists(authoredPath))
            {
                Renderer[] legacyRenderers = visual.GetComponentsInChildren<Renderer>(true);
                bool bossKind = _spec.Kind == EnemyKind.Boss;
                Renderer[] keptBossRenderers = new Renderer[legacyRenderers.Length];
                int keptBossCount = 0;
                for (int i = 0; i < legacyRenderers.Length; i++)
                {
                    bool keep = bossKind && !dedicatedBossModel && IsBossOverlayRenderer(legacyRenderers[i]);
                    legacyRenderers[i].enabled = keep;
                    if (keep)
                        keptBossRenderers[keptBossCount++] = legacyRenderers[i];
                }
                ModelTheme theme;
                if (_spec.Kind == EnemyKind.Rifleman)
                    theme = ModelTheme.Enemy(new Color(0.42f, 0.27f, 0.16f), new Color(1f, 0.48f, 0.16f),
                        new Color(0.15f, 0.075f, 0.055f));
                else if (_spec.Kind == EnemyKind.Heavy)
                    theme = ModelTheme.Enemy(new Color(0.32f, 0.12f, 0.14f), new Color(1f, 0.14f, 0.10f),
                        new Color(0.11f, 0.055f, 0.065f));
                else if (_spec.IsEclipseWarden)
                    theme = ModelTheme.Enemy(new Color(0.15f, 0.09f, 0.30f), new Color(0.62f, 0.42f, 1f),
                        new Color(0.045f, 0.035f, 0.10f));
                else if (_spec.BossPattern == BossPattern.MoltenOverlord)
                    theme = ModelTheme.Enemy(new Color(0.34f, 0.075f, 0.055f), new Color(1f, 0.24f, 0.055f),
                        new Color(0.10f, 0.032f, 0.020f));
                else if (_spec.BossPattern == BossPattern.Breacher)
                    theme = ModelTheme.Enemy(new Color(0.30f, 0.11f, 0.11f), new Color(1f, 0.58f, 0.14f),
                        new Color(0.085f, 0.048f, 0.052f));
                else if (_spec.Kind == EnemyKind.Boss)
                    theme = ModelTheme.Enemy(new Color(0.26f, 0.10f, 0.13f), new Color(1f, 0.56f, 0.12f),
                        new Color(0.085f, 0.045f, 0.060f));
                else if (_spec.Kind == EnemyKind.FlameRaider)
                    theme = ModelTheme.Enemy(new Color(0.52f, 0.16f, 0.07f), new Color(1f, 0.46f, 0.08f),
                        new Color(0.15f, 0.055f, 0.035f));
                else if (_spec.Kind == EnemyKind.FrostBruiser)
                    theme = ModelTheme.Enemy(new Color(0.16f, 0.36f, 0.48f), new Color(0.34f, 0.88f, 1f),
                        new Color(0.05f, 0.12f, 0.18f));
                else if (_spec.Kind == EnemyKind.ShockStalker)
                    theme = ModelTheme.Enemy(new Color(0.28f, 0.17f, 0.48f), new Color(0.68f, 0.46f, 1f),
                        new Color(0.09f, 0.06f, 0.18f));
                else
                    theme = ModelTheme.Enemy(new Color(0.38f, 0.20f, 0.16f), new Color(1f, 0.24f, 0.10f),
                        new Color(0.13f, 0.060f, 0.050f));
                GameObject authored = ModelLibrary.Spawn(authoredPath, visual.transform,
                    eclipseModel ? "Blender 星蚀典狱长专属外观" :
                    eclipseFallback ? "Blender 星蚀典狱长兼容外观" :
                    stormModel ? "Blender 天穹执政官外观" :
                    breacherModel ? "Blender 破城者专属外观" :
                    moltenModel ? "Blender 熔核主宰专属外观" :
                    standardBossModel ? "Blender 标准首领专属外观" :
                    riflemanModel ? "Blender 步枪兵原创外观" :
                    heavyModel ? "Blender 重装兵原创外观" :
                    authoredMeleeWeapons ? "Blender 近战兵原创外观" : "Blender 敌人外观",
                    Vector3.zero, Quaternion.identity, Vector3.one, Layers.Enemy, theme, true);
                if (authored)
                {
                    authoredModel = true;
                    UsesAuthoredMeleeWeapons = authoredMeleeWeapons;
                    if (ModelLibrary.Exists(authoredLodPath))
                    {
                        GameObject lodObject = ModelLibrary.Spawn(authoredLodPath, visual.transform,
                            "敌人远景 LOD1", Vector3.zero, Quaternion.identity, Vector3.one, Layers.Enemy, theme,
                            true);
                        if (lodObject)
                        {
                            _hasAnimatedFarLod = lodObject.GetComponentInChildren<Animation>(true) != null;
                            Renderer[] nearRenderers = authored.GetComponentsInChildren<Renderer>(true);
                            Renderer[] farRenderers = lodObject.GetComponentsInChildren<Renderer>(true);
                            if (nearRenderers.Length > 0 && farRenderers.Length > 0)
                            {
                                LODGroup group = visual.AddComponent<LODGroup>();
                                group.SetLODs(new[]
                                {
                                    new LOD(0.16f, nearRenderers),
                                    new LOD(0.018f, farRenderers)
                                });
                                group.RecalculateBounds();
                                _authoredLodLevels = 2;
                            }
                        }
                    }
                    Renderer[] authoredGlow = ModelLibrary.CollectGlowRenderers(authored);
                    if (keptBossCount > 0)
                    {
                        Renderer[] combined = new Renderer[authoredGlow.Length + keptBossCount];
                        for (int i = 0; i < authoredGlow.Length; i++)
                            combined[i] = authoredGlow[i];
                        for (int i = 0; i < keptBossCount; i++)
                            combined[authoredGlow.Length + i] = keptBossRenderers[i];
                        _accentRenderers = combined;
                    }
                    else if (authoredGlow.Length > 0)
                    {
                        _accentRenderers = authoredGlow;
                    }
                }
            }

            if (_spec.IsEclipseWarden)
                BuildEclipseHalo(visual.transform);

            if (_spec.IsMelee)
                BuildMeleePresentation(visual.transform, mark, markMaterial, brightMaterial, darkMaterial, armorMaterial,
                    UsesAuthoredMeleeWeapons);

            RegisterVisualAnimations(visual.transform);
            CollectLeftHandGripRigs();
            // 受击闪光覆盖完整身体，而不只点亮眼罩和胸灯；关闭闪光时移除属性块恢复原材质。
            _accentRenderers = visual.GetComponentsInChildren<Renderer>(true);

            GameObject aim = new GameObject("瞄准参考点");
            aim.transform.SetParent(transform, false);
            aim.transform.localPosition = new Vector3(0f, 1.56f * scale, 0f);
            _aimPoint = aim.transform;
            GameObject muzzle = new GameObject("枪口参考点");
            muzzle.transform.SetParent(transform, false);
            muzzle.transform.localPosition = _spec.Kind == EnemyKind.Boss
                ? new Vector3(0.42f * scale, 0.92f * scale, 1.30f * scale)
                : authoredModel
                    ? new Vector3(-0.18f * scale, 1.26f * scale, 0.55f * scale)
                    : new Vector3(0.48f * scale, 1.22f * scale, 0.72f * scale);
            _muzzle = muzzle.transform;

            GameObject ring = new GameObject("蓄力预警标记");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, boss ? 3.55f : 2.45f, 0f);
            Color warning = new Color(1f, 0.78f, 0.12f);
            WorldFactory.Visual(PrimitiveType.Cylinder, "预警外环", ring.transform, Vector3.zero,
                new Vector3(1.35f, 0.045f, 1.35f), WorldFactory.Glow(warning, 1.8f), false, null, Layers.Enemy);
            WorldFactory.Visual(PrimitiveType.Cylinder, "预警内环", ring.transform, new Vector3(0f, 0.07f, 0f),
                new Vector3(0.80f, 0.05f, 0.80f), WorldFactory.Glow(Color.white, 1.9f), false, null, Layers.Enemy);
            WorldFactory.Visual(PrimitiveType.Cylinder, "预警竖标", ring.transform, new Vector3(0f, 0.35f, 0f),
                new Vector3(0.08f, 0.32f, 0.08f), WorldFactory.Glow(warning, 2.0f), false, null, Layers.Enemy);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                WorldFactory.VisualCube("预警翼片", ring.transform,
                    new Vector3(Mathf.Cos(a) * 0.62f, 0.05f, Mathf.Sin(a) * 0.62f),
                    new Vector3(0.24f, 0.04f, 0.08f), WorldFactory.Glow(warning, 2.0f), false,
                    Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), Layers.Enemy);
            }
            Light warningLight = ring.AddComponent<Light>();
            warningLight.type = LightType.Point;
            warningLight.color = warning;
            warningLight.range = 4.2f;
            warningLight.intensity = 1.5f;
            warningLight.shadows = LightShadows.None;
            _telegraph = ring;
            _accentBlock = new MaterialPropertyBlock();
            _telegraph.SetActive(false);
            if (_spec.IsMelee)
            {
                _meleeRangeRing = new GameObject("近战元素攻击预警圈");
                _meleeRangeRing.transform.SetParent(transform, false);
                _meleeRangeRing.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                Color ringColor = ElementIndicatorColor(_spec.Element);
                float radius = Mathf.Max(2f, _spec.MeleeRange);
                float halfAngle = Mathf.Clamp(_spec.MeleeHalfAngle > 5f ? _spec.MeleeHalfAngle : 62f, 15f, 120f);
                if (!TrySpawnAuthoredMeleeWarning(ringColor, radius, halfAngle))
                {
                    Material segmentMat = WorldFactory.Glow(ringColor, 2.2f);
                    // 只画朝前的扇形攻击范围外弧与两侧边界线，与实际近战扇形判定一致，不再铺满脚下全圆。
                    const int arcSegments = 22;
                    for (int i = 0; i <= arcSegments; i++)
                    {
                        float angle = Mathf.Lerp(-halfAngle, halfAngle, i / (float)arcSegments);
                        Vector3 localPos = Quaternion.Euler(0f, angle, 0f) * (Vector3.forward * radius);
                        WorldFactory.VisualCube("元素范围刻度", _meleeRangeRing.transform, localPos,
                            new Vector3(0.12f, 0.035f,
                                (radius * halfAngle * Mathf.Deg2Rad * 2f / arcSegments) * 0.66f),
                            segmentMat, false, Quaternion.Euler(0f, angle, 0f), Layers.Enemy);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Quaternion sideRot = Quaternion.Euler(0f, side * halfAngle, 0f);
                        for (int r = 0; r < 4; r++)
                        {
                            float dist = radius * (0.28f + r * 0.22f);
                            WorldFactory.VisualCube("元素范围边线", _meleeRangeRing.transform,
                                sideRot * new Vector3(0f, 0f, dist), new Vector3(0.08f, 0.03f, radius * 0.14f),
                                segmentMat, false, Quaternion.Euler(0f, side * halfAngle, 0f), Layers.Enemy);
                        }
                    }
                }
                _meleeRangeRing.SetActive(false);
            }
            _lastVisualPosition = transform.position;
            PlayVisualClip("Idle", true);
        }

        /// <summary>在模型 LOD 逻辑之后挂载近战兵器与脚下识别环，避免被旧枪模清理逻辑隐藏。</summary>
        private void BuildMeleePresentation(Transform visual, Color mark, Material markMaterial,
            Material brightMaterial, Material darkMaterial, Material armorMaterial, bool useAuthoredWeapons)
        {
            Color ringColor = ElementIndicatorColor(_spec.Element);
            GameObject authoredRing = ModelLibrary.Exists("Models/melee_recognition_ring")
                ? ModelLibrary.Spawn("Models/melee_recognition_ring", transform, "Blender 近战兵种识别环",
                    Vector3.zero, Quaternion.identity, Vector3.one, Layers.Enemy, GroundIndicatorTheme(ringColor),
                    false)
                : null;
            UsesAuthoredMeleeRecognitionRing = authoredRing != null;
            Material glow = WorldFactory.Glow(ringColor, 2.1f);
            if (!authoredRing)
            {
                // 地面细识别环由细条拼成，不画实心圆饼遮挡视线。
                const int smallSegments = 20;
                for (int i = 0; i < smallSegments; i++)
                {
                    float angle = i * (360f / smallSegments);
                    Vector3 p = Quaternion.Euler(0f, angle, 0f) * (Vector3.forward * 0.68f);
                    p.y = 0.035f;
                    WorldFactory.VisualCube("近战兵种识别环", transform, p,
                        new Vector3(0.10f, 0.03f, 0.16f), glow, false, Quaternion.Euler(0f, angle, 0f), Layers.Enemy);
                }
            }

            // 近战模型手臂是单骨骼刚性蒙皮，在 LateUpdate 中把手臂骨骼和刀柄挂点放到同一握持向量上：
            // 骨骼 shoulder→hand 指向目标方向，武器挂在该向量末端并朝正前方伸展，保证拳柄始终贴合。
            _meleeRightArmBone = FindBoneExact(visual, "Arm.R");
            _meleeLeftArmBone = FindBoneExact(visual, "Arm.L");
            _usesSkeletonMeleeAnimation = useAuthoredWeapons &&
                FindBoneExact(visual, "RightArm") != null &&
                FindBoneExact(visual, "RightForeArm") != null &&
                FindBoneExact(visual, "RightHand") != null;
            _meleeRightArmTip = _meleeRightArmBone ? FindBoneExact(_meleeRightArmBone, "Arm.R_end") : null;
            _meleeLeftArmTip = _meleeLeftArmBone ? FindBoneExact(_meleeLeftArmBone, "Arm.L_end") : null;
            if (!_meleeRightArmTip && _meleeRightArmBone)
                _meleeRightArmTip = _meleeRightArmBone.childCount > 0 ? _meleeRightArmBone.GetChild(0) : null;
            if (!_meleeLeftArmTip && _meleeLeftArmBone)
                _meleeLeftArmTip = _meleeLeftArmBone.childCount > 0 ? _meleeLeftArmBone.GetChild(0) : null;
            Transform rightRig = CreateMount("MeleeRightRig", transform, new Vector3(0.52f, 1.28f, 0.25f), Vector3.one);
            Transform leftRig = CreateMount("MeleeLeftRig", transform, new Vector3(-0.52f, 1.28f, 0.25f), Vector3.one);
            Transform rightMount = CreateMount("MeleeRightMount", rightRig, Vector3.zero, Vector3.one);
            Transform leftMount = CreateMount("MeleeLeftMount", leftRig, Vector3.zero, Vector3.one);
            _meleeRightRig = rightRig;
            _meleeLeftRig = leftRig;
            rightRig.localRotation = Quaternion.Euler(-38f, -12f, 0f);
            leftRig.localRotation = Quaternion.Euler(-28f, 14f, 0f);

            if (!useAuthoredWeapons)
            {
                if (_spec.Kind == EnemyKind.FlameRaider)
                {
                    // 右手炽焰长刃：刀脊朝前、刀刃斜下，远处也能看清轮廓。
                    WorldFactory.BeveledBox("FlameBladeBody", rightMount, new Vector3(0.02f, 0.14f, 0.62f),
                        new Vector3(0.085f, 0.20f, 1.42f), glow, false, Quaternion.Euler(8f, 0f, 0f), Layers.Enemy);
                    WorldFactory.BeveledBox("FlameBladeSpine", rightMount, new Vector3(0.02f, 0.22f, 0.48f),
                        new Vector3(0.12f, 0.06f, 1.10f), darkMaterial, false, Quaternion.Euler(8f, 0f, 0f), Layers.Enemy);
                    WorldFactory.VisualCube("FlameBladeGuard", rightMount, new Vector3(0.02f, 0.02f, 0.06f),
                        new Vector3(0.38f, 0.09f, 0.10f), brightMaterial, false, null, Layers.Enemy);
                    WorldFactory.VisualCube("FlameBladeHilt", rightMount, new Vector3(0.02f, -0.03f, -0.18f),
                        new Vector3(0.07f, 0.08f, 0.36f), darkMaterial, false, null, Layers.Enemy);
                }
                else if (_spec.Kind == EnemyKind.FrostBruiser)
                {
                    WorldFactory.VisualCube("FrostHammerHandle", rightMount, new Vector3(0.02f, 0.04f, 0.44f),
                        new Vector3(0.10f, 0.10f, 1.48f), darkMaterial, false, null, Layers.Enemy);
                    WorldFactory.BeveledBox("FrostHammerHead", rightMount, new Vector3(0.02f, 0.12f, 1.14f),
                        new Vector3(0.88f, 0.42f, 0.42f), armorMaterial, false, null, Layers.Enemy);
                    WorldFactory.VisualCube("FrostHammerCore", rightMount, new Vector3(0.02f, 0.14f, 1.36f),
                        new Vector3(0.56f, 0.18f, 0.06f), glow, false, null, Layers.Enemy);
                    WorldFactory.VisualCube("FrostHammerCap", rightMount, new Vector3(0.02f, 0.36f, 1.14f),
                        new Vector3(0.70f, 0.08f, 0.30f), glow, false, null, Layers.Enemy);
                    WorldFactory.BeveledBox("FrostIceShield", leftMount, new Vector3(-0.22f, 0.12f, 0.24f),
                        new Vector3(0.14f, 1.08f, 0.78f), armorMaterial, false, Quaternion.Euler(0f, -10f, 0f),
                        Layers.Enemy);
                    WorldFactory.VisualCube("FrostIceShieldRidge", leftMount, new Vector3(-0.31f, 0.12f, 0.26f),
                        new Vector3(0.03f, 0.70f, 0.08f), glow, false, null, Layers.Enemy);
                }
                else
                {
                    WorldFactory.BeveledBox("ShockBladeRight", rightMount, new Vector3(0.02f, 0.10f, 0.52f),
                        new Vector3(0.075f, 0.17f, 1.18f), glow, false, Quaternion.Euler(10f, 0f, 0f), Layers.Enemy);
                    WorldFactory.BeveledBox("ShockBladeLeft", leftMount, new Vector3(-0.02f, 0.10f, 0.52f),
                        new Vector3(0.075f, 0.17f, 1.18f), glow, false, Quaternion.Euler(10f, 0f, 0f), Layers.Enemy);
                    WorldFactory.VisualCube("ShockHiltRight", rightMount, new Vector3(0.02f, 0f, -0.06f),
                        new Vector3(0.07f, 0.08f, 0.30f), darkMaterial, false, null, Layers.Enemy);
                    WorldFactory.VisualCube("ShockHiltLeft", leftMount, new Vector3(-0.02f, 0f, -0.06f),
                        new Vector3(0.07f, 0.08f, 0.30f), darkMaterial, false, null, Layers.Enemy);
                    WorldFactory.VisualCube("ShockCrownArc", visual, new Vector3(0f, 2.22f, 0f),
                        new Vector3(0.46f, 0.05f, 0.08f), brightMaterial, false, null, Layers.Enemy);
                }
            }

            // 近战兵不显示挡在头前的实心圆盘预警，地面元素范围圈已在 SetTelegraph 中同步开关。
            if (_telegraph)
                _telegraph.SetActive(false);
        }

        private void LateUpdate()
        {
            ApplyLeftHandGripIk();
            if (_meleeRightRig == null || _spec == null || !_spec.IsMelee)
                return;

            if (IsAlive)
            {
                Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (flatForward.sqrMagnitude > 0.001f)
                    _meleeVisualYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
            }

            if (_usesSkeletonMeleeAnimation)
            {
                if (_meleeRangeRing && _meleeRangeRing.activeSelf)
                    _meleeRangeRing.transform.rotation = Quaternion.Euler(0f, _meleeVisualYaw, 0f);
                return;
            }

            // 非攻击时段也会执行 LateUpdate，保证暂停画面或远端代理同样能看到举刀动作。
            bool windingUp = _telegraphVisible && IsAlive;
            float delta = Time.deltaTime;
            float targetPose = windingUp ? 1f : 0f;
            float speed = _meleeSwingPose < 0f ? 8f : 7f;
            if (delta > 0f)
                _meleeSwingPose = Mathf.MoveTowards(_meleeSwingPose, targetPose, delta * speed);
            else if (windingUp)
                _meleeSwingPose = 1f;
            ApplyMeleePose(_meleeSwingPose);

            if (_meleeRangeRing && _meleeRangeRing.activeSelf)
                _meleeRangeRing.transform.rotation = Quaternion.Euler(0f, _meleeVisualYaw, 0f);
        }

        private void CollectLeftHandGripRigs()
        {
            if (_visualAnimations == null || _visualAnimations.Length == 0)
                return;
            int capacity = _visualAnimations.Length;
            _leftGripUpperArms = new Transform[capacity];
            _leftGripForearms = new Transform[capacity];
            _leftGripHands = new Transform[capacity];
            _leftGripTargets = new Transform[capacity];
            int count = 0;
            for (int i = 0; i < capacity; i++)
            {
                Animation animation = _visualAnimations[i];
                if (!animation)
                    continue;
                Transform root = animation.transform;
                Transform upper = FindBoneExact(root, "LeftArm");
                Transform forearm = upper ? FindBoneExact(upper, "LeftForeArm") : null;
                Transform hand = forearm ? FindBoneExact(forearm, "LeftHand") : null;
                Transform target = FindBoneExact(root, "Weapon_LeftHand_Grip_Joint");
                if (!upper || !forearm || !hand || !target)
                    continue;
                _leftGripUpperArms[count] = upper;
                _leftGripForearms[count] = forearm;
                _leftGripHands[count] = hand;
                _leftGripTargets[count] = target;
                count++;
            }
            _leftGripRigCount = count;
        }

        private void ApplyLeftHandGripIk()
        {
            for (int i = 0; i < _leftGripRigCount; i++)
            {
                SolveTwoBoneArmIk(
                    _leftGripUpperArms[i],
                    _leftGripForearms[i],
                    _leftGripHands[i],
                    _leftGripTargets[i]);
            }
        }

        /// <summary>供编辑器验收与运行时共用同一套两段手臂求解，返回是否找到完整骨架。</summary>
        public static bool ApplyLeftHandGripIk(Transform root)
        {
            if (!root)
                return false;
            Transform upperArm = FindBoneExact(root, "LeftArm");
            Transform forearm = upperArm ? FindBoneExact(upperArm, "LeftForeArm") : null;
            Transform hand = forearm ? FindBoneExact(forearm, "LeftHand") : null;
            Transform target = FindBoneExact(root, "Weapon_LeftHand_Grip_Joint");
            if (!upperArm || !forearm || !hand || !target)
                return false;
            SolveTwoBoneArmIk(upperArm, forearm, hand, target);
            return true;
        }

        /// <summary>动画写入后只旋转上臂与前臂，让左手落到随枪运动的握点；不改手骨缩放和持枪手。</summary>
        private static void SolveTwoBoneArmIk(
            Transform upperArm,
            Transform forearm,
            Transform hand,
            Transform target)
        {
            if (!upperArm || !forearm || !hand || !target)
                return;
            Vector3 shoulder = upperArm.position;
            Vector3 elbow = forearm.position;
            Vector3 wrist = hand.position;
            float upperLength = Vector3.Distance(shoulder, elbow);
            float lowerLength = Vector3.Distance(elbow, wrist);
            if (upperLength < 0.0001f || lowerLength < 0.0001f)
                return;
            Vector3 shoulderToTarget = target.position - shoulder;
            float targetDistance = shoulderToTarget.magnitude;
            if (targetDistance < 0.0001f)
                return;
            Vector3 targetDirection = shoulderToTarget / targetDistance;
            float clampedDistance = Mathf.Clamp(
                targetDistance,
                Mathf.Abs(upperLength - lowerLength) + 0.002f,
                (upperLength + lowerLength) * 0.995f);
            Vector3 clampedTarget = shoulder + targetDirection * clampedDistance;
            float shoulderCosine = Mathf.Clamp(
                (upperLength * upperLength + clampedDistance * clampedDistance - lowerLength * lowerLength) /
                (2f * upperLength * clampedDistance),
                -1f,
                1f);
            float shoulderAngle = Mathf.Acos(shoulderCosine);
            Vector3 bendDirection = Vector3.ProjectOnPlane(elbow - shoulder, targetDirection);
            if (bendDirection.sqrMagnitude < 0.0001f)
            {
                bendDirection = Vector3.ProjectOnPlane(Vector3.down, targetDirection);
                if (bendDirection.sqrMagnitude < 0.0001f)
                    bendDirection = Vector3.ProjectOnPlane(Vector3.right, targetDirection);
            }
            bendDirection.Normalize();
            Vector3 desiredUpperDirection =
                targetDirection * Mathf.Cos(shoulderAngle) + bendDirection * Mathf.Sin(shoulderAngle);
            Vector3 currentUpperDirection = (elbow - shoulder).normalized;
            upperArm.rotation = Quaternion.FromToRotation(currentUpperDirection, desiredUpperDirection.normalized) *
                                upperArm.rotation;

            elbow = forearm.position;
            wrist = hand.position;
            Vector3 currentLowerDirection = (wrist - elbow).normalized;
            Vector3 desiredLowerDirection = (clampedTarget - elbow).normalized;
            if (currentLowerDirection.sqrMagnitude < 0.0001f || desiredLowerDirection.sqrMagnitude < 0.0001f)
                return;
            forearm.rotation = Quaternion.FromToRotation(currentLowerDirection, desiredLowerDirection) *
                               forearm.rotation;
        }

        private static Transform FindBoneExact(Transform root, string exactName)
        {
            if (!root)
                return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i].name == exactName)
                    return all[i];
            return null;
        }

        /// <summary>近战结算瞬间触发一次下劈姿态，随后由 LateUpdate 收回备战角。</summary>
        public void NotifyMeleeSwing()
        {
            if (_usesSkeletonMeleeAnimation)
            {
                _meleeFollowThrough = 0.16f;
                return;
            }
            _meleeSwingPose = -1f;
            ApplyMeleePose(_meleeSwingPose);
        }

        private void ApplyMeleePose(float windupPose)
        {
            if (_meleeRightRig == null || _meleeLeftRig == null)
                return;
            Quaternion facing = Quaternion.Euler(0f, _meleeVisualYaw, 0f);

            // 0 备战：手在肩前下方，刀尖斜向前下；1 前摇：手抬至肩前上方，刀尖指向斜前上方；负值：朝正前方下劈。
            // 注意：Arm.R 在模型局部 -X 侧（正面看是屏幕左臂），所以屏幕左侧的兵刃对应 -X 偏移。
            float readyBlend = windupPose >= 0f ? windupPose : 0f;
            float slashBlend = windupPose < 0f ? Mathf.Clamp01(-windupPose) : 0f;
            Vector3 rightDir = Vector3.Lerp(new Vector3(-0.32f, -0.46f, 0.83f),
                new Vector3(-0.22f, 0.48f, 0.85f), readyBlend);
            if (slashBlend > 0f)
                rightDir = Vector3.Lerp(new Vector3(-0.22f, 0.48f, 0.85f), new Vector3(-0.08f, -0.32f, 0.94f), slashBlend);
            rightDir = facing * rightDir.normalized;
            Vector3 handOffset = rightDir * 0.38f;

            float bladePitch = Mathf.Lerp(22f, -46f, readyBlend);
            if (slashBlend > 0f)
                bladePitch = Mathf.Lerp(-46f, 36f, slashBlend);
            // 武器挂点旋转后局部 +Z 是刀身方向，旋转前把手位置沿刀身前移一小段，让拳头正好包住握把。
            _meleeRightRig.position = ResolveFistWorld(_meleeRightArmBone, _meleeRightArmTip, handOffset, transform.position);
            _meleeRightRig.rotation = Quaternion.Euler(bladePitch, _meleeVisualYaw + (1f - readyBlend) * 6f, -8f);

            // 左手（或霜甲重卫的左盾）与右手对称摆位；霜甲盾始终挡在身前左侧。
            // Arm.L 在模型局部 +X 侧（正面看是屏幕右臂/持盾手），对应 +X 偏移。
            bool dualWield = _spec.Kind != EnemyKind.FrostBruiser;
            Vector3 leftDir = facing * (dualWield
                ? Vector3.Lerp(new Vector3(0.30f, -0.44f, 0.84f), new Vector3(0.24f, 0.44f, 0.87f), readyBlend).normalized
                : new Vector3(0.30f, -0.26f, 0.92f).normalized);
            if (dualWield && slashBlend > 0f)
                leftDir = facing * Vector3.Lerp(new Vector3(0.24f, 0.44f, 0.87f), new Vector3(0.08f, -0.32f, 0.94f), slashBlend).normalized;
            Vector3 leftOffset = leftDir * 0.38f;
            float leftPitch = dualWield ? bladePitch : -12f;
            _meleeLeftRig.rotation = Quaternion.Euler(leftPitch, _meleeVisualYaw - (dualWield ? 6f : 14f), dualWield ? 8f : 0f);

            // 用骨骼真实肩→末端向量做 FromToRotation，不依赖 FBX 骨骼局部轴定义；再把挂点吸附到旋转后的手末端。
            AimArmBone(_meleeRightArmBone, _meleeRightArmTip, rightDir);
            AimArmBone(_meleeLeftArmBone, _meleeLeftArmTip, leftDir);
            // 骨骼末端是手腕骨尖，拳心在其内侧约 0.82 骨长处；刀柄原点直接落在拳心，护手自然贴在拳前。
            _meleeRightRig.position = ResolveFistWorld(_meleeRightArmBone, _meleeRightArmTip, handOffset, transform.position);
            _meleeLeftRig.position = ResolveFistWorld(_meleeLeftArmBone, _meleeLeftArmTip, leftOffset, transform.position);
        }

        private static Vector3 ResolveFistWorld(Transform armBone, Transform armTip, Vector3 fallbackOffset, Vector3 fallbackOrigin)
        {
            if (armTip && armBone)
                return Vector3.Lerp(armBone.position, armTip.position, 0.82f);
            if (armBone)
                return armBone.position + fallbackOffset;
            return fallbackOrigin + fallbackOffset;
        }

        private static void AimArmBone(Transform armBone, Transform armTip, Vector3 desiredWorldDir)
        {
            if (!armBone || !armTip)
                return;
            Vector3 current = armTip.position - armBone.position;
            if (current.sqrMagnitude < 0.0001f || desiredWorldDir.sqrMagnitude < 0.0001f)
                return;
            Quaternion delta = Quaternion.FromToRotation(current.normalized, desiredWorldDir.normalized);
            armBone.rotation = delta * armBone.rotation;
        }

        private static Transform CreateMount(string name, Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            GameObject mount = new GameObject(name);
            mount.transform.SetParent(parent, false);
            mount.transform.localPosition = localPosition;
            mount.transform.localRotation = Quaternion.identity;
            mount.transform.localScale = localScale;
            return mount.transform;
        }

        private static Transform FindBoneBySuffix(Transform root, string boneSuffix)
        {
            if (!root)
                return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            string normalizedSuffix = boneSuffix.Replace(".", string.Empty).Replace("_", string.Empty);
            for (int i = 0; i < all.Length; i++)
            {
                string name = all[i].name.Replace(".", string.Empty).Replace("_", string.Empty);
                if (name.EndsWith(normalizedSuffix, System.StringComparison.OrdinalIgnoreCase))
                    return all[i];
            }
            return null;
        }

        private void ApplyElitePresentation()
        {
            Transform visual = transform.Find("敌人模型");
            if (!visual || _spec == null)
                return;
            Color accent;
            float scale;
            switch (_spec.Elite)
            {
                case EliteAffix.Juggernaut:
                    accent = new Color(1f, 0.28f, 0.10f);
                    scale = 1.17f;
                    break;
                case EliteAffix.Overclocked:
                    accent = new Color(1f, 0.68f, 0.12f);
                    scale = 1.09f;
                    break;
                default:
                    accent = new Color(0.66f, 0.34f, 1f);
                    scale = 1.11f;
                    break;
            }
            visual.localScale *= scale;
            Material glow = WorldFactory.Glow(accent, 2.25f);
            // 脚下双层识别环和头顶冠条在远处也能区分精英事件目标。
            WorldFactory.Visual(PrimitiveType.Cylinder, "精英识别环", visual, new Vector3(0f, 0.05f, 0f),
                new Vector3(1.28f, 0.035f, 1.28f), glow, false, null, Layers.Enemy);
            WorldFactory.Visual(PrimitiveType.Cylinder, "精英识别内环", visual, new Vector3(0f, 0.09f, 0f),
                new Vector3(0.88f, 0.022f, 0.88f), glow, false, null, Layers.Enemy);
            WorldFactory.VisualCube("精英头冠横条", visual, new Vector3(0f, 2.37f, 0f),
                new Vector3(0.62f, 0.055f, 0.16f), glow, false, null, Layers.Enemy);
            if (_spec.Elite == EliteAffix.Juggernaut)
            {
                WorldFactory.VisualCube("精英重装肩甲左", visual, new Vector3(-0.60f, 1.45f, 0f),
                    new Vector3(0.28f, 0.18f, 0.46f), glow, false, null, Layers.Enemy);
                WorldFactory.VisualCube("精英重装肩甲右", visual, new Vector3(0.60f, 1.45f, 0f),
                    new Vector3(0.28f, 0.18f, 0.46f), glow, false, null, Layers.Enemy);
            }
        }

        private static bool IsBossOverlayRenderer(Renderer renderer)
        {
            if (!renderer)
                return false;
            string objectName = renderer.gameObject.name;
            return objectName.StartsWith("首领") || objectName.Contains("冠角") || objectName.Contains("肩线圈");
        }

        private static Color ElementIndicatorColor(ElementEffectKind element)
        {
            return element == ElementEffectKind.Burn ? new Color(1f, 0.36f, 0.08f) :
                element == ElementEffectKind.Chill ? new Color(0.26f, 0.86f, 1f) :
                new Color(0.66f, 0.40f, 1f);
        }

        private static ModelTheme GroundIndicatorTheme(Color accent)
        {
            return ModelTheme.Enemy(Color.Lerp(new Color(0.12f, 0.15f, 0.20f), accent, 0.20f), accent,
                new Color(0.035f, 0.045f, 0.065f));
        }

        private bool TrySpawnAuthoredMeleeWarning(Color ringColor, float radius, float halfAngle)
        {
            string path;
            string displayName;
            float baseRadius;
            float baseHalfAngle;
            switch (_spec.Kind)
            {
                case EnemyKind.FlameRaider:
                    path = "Models/melee_warning_flame";
                    displayName = "Blender 炽刃扇形预警";
                    baseRadius = 2.90f;
                    baseHalfAngle = 62f;
                    break;
                case EnemyKind.FrostBruiser:
                    path = "Models/melee_warning_frost";
                    displayName = "Blender 霜卫扇形预警";
                    baseRadius = 3.40f;
                    baseHalfAngle = 85f;
                    break;
                case EnemyKind.ShockStalker:
                    path = "Models/melee_warning_shock";
                    displayName = "Blender 雷影扇形预警";
                    baseRadius = 2.75f;
                    baseHalfAngle = 70f;
                    break;
                default:
                    return false;
            }
            if (Mathf.Abs(halfAngle - baseHalfAngle) > 0.05f || !ModelLibrary.Exists(path))
                return false;
            float radiusScale = radius / baseRadius;
            GameObject authored = ModelLibrary.Spawn(path, _meleeRangeRing.transform, displayName,
                Vector3.zero, Quaternion.identity, new Vector3(radiusScale, 1f, radiusScale), Layers.Enemy,
                GroundIndicatorTheme(ringColor), false);
            if (!authored)
                return false;
            UsesAuthoredMeleeWarning = true;
            return true;
        }

        private void BuildEclipseHalo(Transform visual)
        {
            GameObject haloRoot = new GameObject("星蚀双环");
            haloRoot.transform.SetParent(visual, false);
            _eclipseHalos = new Transform[2];
            string[] authoredPaths = { "Models/eclipse_halo_outer", "Models/eclipse_halo_inner" };
            string[] authoredNames = { "Blender 星蚀外环", "Blender 星蚀内环" };
            float[] authoredScales = { 0.78f, 0.86f };
            for (int ringIndex = 0; ringIndex < 2; ringIndex++)
            {
                GameObject ring = new GameObject("星蚀环" + ringIndex);
                ring.transform.SetParent(haloRoot.transform, false);
                ring.transform.localPosition = new Vector3(0f, 1.55f, -0.12f);
                ring.transform.localRotation = Quaternion.Euler(ringIndex == 0 ? 64f : -64f,
                    ringIndex == 0 ? 0f : 90f, 0f);
                Color color = ringIndex == 0
                    ? new Color(0.68f, 0.38f, 1f)
                    : new Color(0.34f, 0.82f, 1f);
                ModelTheme theme = ModelTheme.Enemy(
                    ringIndex == 0 ? new Color(0.18f, 0.10f, 0.31f) : new Color(0.08f, 0.20f, 0.30f),
                    color, new Color(0.035f, 0.035f, 0.075f));
                GameObject authored = ModelLibrary.Exists(authoredPaths[ringIndex])
                    ? ModelLibrary.Spawn(authoredPaths[ringIndex], ring.transform, authoredNames[ringIndex],
                        Vector3.zero, Quaternion.identity, Vector3.one * authoredScales[ringIndex], Layers.Enemy,
                        theme, false)
                    : null;
                if (authored)
                {
                    UsesAuthoredEclipseHalo = true;
                    _eclipseHalos[ringIndex] = ring.transform;
                    continue;
                }
                Material material = WorldFactory.Glow(color, 1.65f);
                for (int i = 0; i < 24; i++)
                {
                    float angle = i * 15f;
                    Vector3 point = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 1.62f;
                    WorldFactory.VisualCube("星蚀环片" + ringIndex + "_" + i, ring.transform,
                        point, new Vector3(0.44f, 0.055f, 0.10f), material, false,
                        Quaternion.Euler(0f, angle, 0f), Layers.Enemy);
                }
                _eclipseHalos[ringIndex] = ring.transform;
            }
        }

        private GameObject CreateHitPart(Transform parent, string partName, Mesh mesh, Vector3 position, Vector3 scale,
            Color color, HitZoneType zoneType, Material material = null, Quaternion? rotation = null)
        {
            GameObject part = new GameObject(partName);
            part.layer = Layers.Enemy;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = rotation ?? Quaternion.identity;
            BoxCollider collider = part.AddComponent<BoxCollider>();
            collider.size = Vector3.one;
            WorldFactory.VisualMesh(mesh, "外形", part.transform, Vector3.zero, Vector3.one,
                material ? material : WorldFactory.Material(color, 0.35f, 0.38f), false, null, Layers.Enemy);
            HitZone zone = part.AddComponent<HitZone>();
            zone.Configure(this, zoneType);
            return part;
        }

        public void Tick(float deltaTime)
        {
            if (_dead || deltaTime <= 0f)
                return;
            _health.Tick(deltaTime);
            TickTimers(deltaTime);
            Perception.Tick(deltaTime);
            Brain.Tick(deltaTime);
            Locomotion.Tick(deltaTime, Brain.Destination, Brain.HasDestination, MovementMultiplier);
            Combat.Tick(deltaTime);
            TickVisualPresentation(deltaTime);
        }

        private void TickVisualPresentation(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;
            if (_meleeFollowThrough > 0f)
                _meleeFollowThrough = Mathf.Max(0f, _meleeFollowThrough - deltaTime);
            if (_eclipseHalos != null)
            {
                for (int i = 0; i < _eclipseHalos.Length; i++)
                    if (_eclipseHalos[i])
                        _eclipseHalos[i].Rotate(0f, deltaTime * (i == 0 ? 42f : -34f), 0f, Space.Self);
            }
            float distance = Vector3.Distance(transform.position, _lastVisualPosition);
            _visualSpeed = Mathf.Lerp(_visualSpeed, distance / deltaTime, 1f - Mathf.Exp(-deltaTime * 12f));
            _lastVisualPosition = transform.position;
            if (_hitFlash > 0f)
            {
                PlayVisualClip("Hit");
                return;
            }
            if (_meleeFollowThrough > 0f)
            {
                PlayVisualClip("Fire");
                return;
            }
            if (Combat != null && (Combat.IsBurstActive || Combat.IsWindingUp || Combat.IsSpecialWindingUp))
            {
                PlayVisualClip("Fire");
                return;
            }
            if (Brain != null && Brain.State != EnemyState.Spawn && Brain.State != EnemyState.Controlled &&
                _visualSpeed > 0.22f)
                PlayVisualClip("Run");
            else
                PlayVisualClip("Idle");
        }

        private void RegisterVisualAnimations(Transform visual)
        {
            _visualAnimation = null;
            _visualAnimations = visual.GetComponentsInChildren<Animation>(true);
            if (_visualAnimations == null || _visualAnimations.Length == 0)
                return;
            for (int i = 0; i < _visualAnimations.Length; i++)
            {
                Animation animation = _visualAnimations[i];
                if (!animation)
                    continue;
                ConfigureVisualAnimation(animation);
                if (_visualAnimation == null)
                    _visualAnimation = animation;
            }
        }

        private static void ConfigureVisualAnimation(Animation animation)
        {
            if (!animation)
                return;
            foreach (AnimationState state in animation)
            {
                bool oneShot = state.name.IndexOf("Fire", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                               state.name.IndexOf("Hit", System.StringComparison.OrdinalIgnoreCase) >= 0;
                state.wrapMode = oneShot ? WrapMode.ClampForever : WrapMode.Loop;
            }
        }

        private void PlayVisualClip(string requested, bool force = false)
        {
            if (_visualAnimations == null || _visualAnimations.Length == 0 ||
                (!force && _activeVisualClip == requested))
                return;
            bool played = false;
            for (int i = 0; i < _visualAnimations.Length; i++)
            {
                Animation animation = _visualAnimations[i];
                if (!animation)
                    continue;
                AnimationState chosen = FindVisualState(animation, requested);
                if (chosen == null)
                    continue;
                chosen.time = 0f;
                chosen.speed = _spec != null && _spec.IsMelee &&
                               requested.Equals("Fire", System.StringComparison.OrdinalIgnoreCase)
                    ? chosen.length / Mathf.Max(0.2f, _spec.WindupDuration)
                    : 1f;
                animation.CrossFade(chosen.name, 0.12f);
                played = true;
            }
            if (played)
                _activeVisualClip = requested;
        }

        private static AnimationState FindVisualState(Animation animation, string requested)
        {
            foreach (AnimationState state in animation)
            {
                if (state.name.Equals(requested, System.StringComparison.OrdinalIgnoreCase))
                    return state;
            }
            foreach (AnimationState state in animation)
            {
                if (state.name.IndexOf(requested, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return state;
            }
            return null;
        }

        private void TickTimers(float deltaTime)
        {
            if (_slowRemaining > 0f)
            {
                _slowRemaining = Mathf.Max(0f, _slowRemaining - deltaTime);
                if (_slowRemaining <= 0f)
                {
                    _slowFraction = 0f;
                    _slowName = null;
                }
            }
            _markedRemaining = Mathf.Max(0f, _markedRemaining - deltaTime);
            _revealedRemaining = Mathf.Max(0f, _revealedRemaining - deltaTime);
            _hitFlash = Mathf.Max(0f, _hitFlash - deltaTime);
            _attackRevealRemaining = Mathf.Max(0f, _attackRevealRemaining - deltaTime);
            RefreshHitFlash();
            if (_telegraphVisible && _telegraph)
                _telegraph.transform.Rotate(0f, 150f * deltaTime, 0f, Space.Self);
        }

        private void RefreshHitFlash()
        {
            bool lit = _hitFlash > 0f;
            if (lit == _accentLit || _accentRenderers == null)
                return;
            _accentLit = lit;
            if (_accentBlock == null)
                _accentBlock = new MaterialPropertyBlock();
            if (lit)
            {
                _accentBlock.SetColor(BaseColorId, new Color(1.25f, 1.18f, 1.05f, 1f));
                _accentBlock.SetColor(EmissionColorId, new Color(2.4f, 2.0f, 1.5f, 1f));
            }
            for (int i = 0; i < _accentRenderers.Length; i++)
            {
                Renderer renderer = _accentRenderers[i];
                if (!renderer)
                    continue;
                if (lit)
                    renderer.SetPropertyBlock(_accentBlock);
                else
                    renderer.SetPropertyBlock(null);
            }
        }

        public float ReceiveDamage(in DamageInfo info)
        {
            if (!IsAlive || IsRemoteView)
                return 0f;
            float applied = _health.ApplyDamage(info.Amount);
            if (applied > 0f)
            {
                _hitFlash = HitFlashDuration;
                if (transform.parent)
                {
                    Vector3 normal = info.Direction.sqrMagnitude > 0.001f ? -info.Direction.normalized : Vector3.up;
                    VisualEffects.SpawnImpact(transform.parent, info.Point, normal, new Color(1f, 0.58f, 0.26f));
                }
                if (_health.IsDead)
                    Die();
            }
            return applied;
        }

        /// <summary>开火后短暂暴露来源，便于玩家定位掩体后的射手。</summary>
        public void NotifyAttackReveal(float duration = AttackRevealDuration)
        {
            if (IsAlive && !IsRemoteView)
                _attackRevealRemaining = Mathf.Max(_attackRevealRemaining, Mathf.Clamp(duration, 0.1f, 1.5f));
        }

        public void ApplySlow(float fraction, float duration, string effectName)
        {
            if (!IsAlive || duration <= 0f)
                return;
            if (_slowRemaining > 0f && fraction < _slowFraction && effectName != _slowName)
                return;
            _slowFraction = _slowRemaining > 0f && effectName == _slowName
                ? Mathf.Max(_slowFraction, fraction)
                : fraction;
            _slowDuration = duration;
            _slowRemaining = duration;
            _slowName = effectName;
        }

        public void SetMarked(float duration)
        {
            if (!IsAlive || duration <= 0f)
                return;
            _markedRemaining = Mathf.Max(_markedRemaining, duration);
            _markedDuration = _markedRemaining;
        }

        public void SetRevealed(float duration)
        {
            if (!IsAlive || duration <= 0f)
                return;
            _revealedRemaining = Mathf.Max(_revealedRemaining, duration);
            _revealedDuration = _revealedRemaining;
        }

        /// <summary>把一名普通敌人提升为当前波的悬赏目标，增加生命并挂上可见信标。</summary>
        public void PromoteToBounty()
        {
            if (IsBounty || !IsAlive || IsRemoteView || _spec == null || _spec.IsBoss)
                return;
            IsBounty = true;
            float oldMax = _health.MaxHealth;
            float oldHealth = _health.Health;
            float newMax = oldMax * 1.30f;
            _health.RestoreSnapshot(newMax, oldHealth + (newMax - oldMax), 0f, 0f, 0f, 0f, 0f, 0f);
            Material beacon = WorldFactory.Glow(new Color(1f, 0.56f, 0.12f), 2.4f);
            WorldFactory.Visual(PrimitiveType.Cube, "悬赏目标信标", transform,
                new Vector3(0f, 2.36f, 0f), new Vector3(0.30f, 0.30f, 0.30f), beacon,
                false, Quaternion.Euler(45f, 0f, 45f), Layers.TriggerZone);
            WorldFactory.Visual(PrimitiveType.Cube, "悬赏目标信标内芯", transform,
                new Vector3(0f, 2.36f, 0f), new Vector3(0.14f, 0.14f, 0.14f),
                WorldFactory.Glow(Color.white, 2.8f), false, Quaternion.Euler(45f, 0f, 45f),
                Layers.TriggerZone);
        }

        public void SetTelegraph(bool visible)
        {
            bool wasVisible = _telegraphVisible;
            _telegraphVisible = visible;
            // 近战兵改用地面元素范围圈 + 举刀动作提示前摇，避免头顶实心圆盘挡住面部。
            if (_telegraph && (_spec == null || !_spec.IsMelee))
                _telegraph.SetActive(visible);
            if (_meleeRangeRing)
                _meleeRangeRing.SetActive(visible && _spec != null && _spec.IsMelee);
            if (visible && _spec != null && _spec.IsMelee)
            {
                _meleeSwingPose = 1f;
                Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (flatForward.sqrMagnitude > 0.001f)
                    _meleeVisualYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
                if (_meleeRangeRing)
                    _meleeRangeRing.transform.rotation = Quaternion.Euler(0f, _meleeVisualYaw, 0f);
                if (!_usesSkeletonMeleeAnimation)
                    ApplyMeleePose(1f);
            }
            if (_usesSkeletonMeleeAnimation && visible && !wasVisible)
                PlayVisualClip("Fire", true);
            else if (IsRemoteView && _usesSkeletonMeleeAnimation && wasVisible && !visible)
                PlayVisualClip("Idle", true);
        }

        public void InterruptAttack()
        {
            if (Combat)
                Combat.InterruptAttack();
        }

        private void Die()
        {
            if (_dead)
                return;
            _dead = true;
            SetTelegraph(false);
            if (Combat)
                Combat.Stop();
            if (Brain)
                Brain.SetDead();
            if (Locomotion)
                Locomotion.StopAndDisable();
            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;
            if (transform.parent)
                VisualEffects.SpawnDeathBurst(transform.parent, transform.position + Vector3.up * 1.05f,
                    new Color(1f, 0.26f, 0.12f));
            transform.localScale = new Vector3(1f, 0.28f, 1f);
            transform.position += Vector3.up * 0.08f;
            if (!_deathReported)
            {
                _deathReported = true;
                if (_arena)
                    _arena.OnEnemyKilled(this);
            }
            RuntimeRegistry.Unregister(this);
            Destroy(gameObject, 0.45f);
        }

        private void OnEnable()
        {
            RuntimeRegistry.Register(this);
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RuntimeRegistry.Unregister(this);
        }
    }
}
