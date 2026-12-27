using System;
using BreachProtocol.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BreachProtocol
{
    public sealed class PlayerController : MonoBehaviour, IDamageable
    {
        private ArenaController _arena;
        private CharacterController _controller;
        private Camera _camera;
        private BreachInput _input;
        private GameSettings _settings;
        private HeroSpec _hero;
        private readonly HealthState _health = new HealthState();
        private float _yaw;
        private float _pitch;
        private float _verticalVelocity;
        private float _cameraHeight = 1.62f;
        private float _standHeight = 1.8f;
        private float _crouchHeight = 1.1f;
        private float _targetCameraHeight = 1.62f;
        private float _gameTime;
        private float _lastDamageAt = -999f;
        private float _killPassiveRemaining;
        private float _overloadRemaining;
        private float _hunterVisionRemaining;
        private float _fortressFormRemaining;
        private float _lifeOverloadRemaining;
        private float _comboOverdriveRemaining;
        private float _healPulseRemaining;
        private float _healPulsePerSecond;
        private Vector3 _dashDirection;
        private Vector3 _dashRemainingVector;
        private float _dashDuration;
        private float _dashRemaining;
        private float _shake;
        private bool _crouching;
        private bool _dead;
        private Vector3 _lastMoveWorld;
        private Vector3 _dashIntent;
        private Vector3 _lastDamageSource;
        private bool _lastDamageValid;
        private Quaternion _aimRotation = Quaternion.identity;
        private ScreenPostFx _postFx;
        private Transform _aimAnchor;
        private bool _isProxy;
        private bool _clientPrediction;
        private bool _diagnosticInvulnerable;
        private int _playerSlot;
        private int _heroIndex;
        private float _lanStateTimer;
        private StageRule _stageRule = StageRule.Standard;
        private Vector3 _spawnPosition;
        private Vector3 _safePosition;
        private bool _hasSafePosition;
        private float _endlessDamageMultiplier = 1f;
        private float _endlessFireRateMultiplier = 1f;
        private float _endlessReloadMultiplier = 1f;
        private float _endlessHeadshotMultiplier = 1f;
        private float _endlessDamageReduction;
        private float _endlessAbilityRecoveryMultiplier = 1f;
        private float _endlessMoveSpeedMultiplier = 1f;
        private float _endlessGrenadeRecoveryMultiplier = 1f;
        private float _endlessUltimateChargeMultiplier = 1f;
        private readonly int[] _endlessLocalStacks = new int[EndlessProgressionRules.UpgradeCount];
        private float _eliteSuppressionMultiplier = 1f;
        private readonly ElementStatusModel _elementStatus = new ElementStatusModel();
        private byte _clientElementFlags;

        public Team Team => Team.PlayerTeam;
        public bool IsAlive => !_dead && !_health.IsDead;
        public Transform AimTransform => _camera ? _camera.transform : _aimAnchor ? _aimAnchor : transform;
        public float BodyHeight => _controller ? _controller.height : (_crouching ? _crouchHeight : _standHeight);
        public float TargetHeight => BodyHeight * 0.64f;
        public float HeadHeight => Mathf.Max(0.72f, BodyHeight - 0.20f);
        public Vector3 TargetPoint => transform.position + Vector3.up * TargetHeight;
        public Vector3 HeadPoint => transform.position + Vector3.up * HeadHeight;
        public Vector3 AimOrigin => _camera ? _camera.transform.position :
            transform.position + Vector3.up * (_crouching ? 0.94f : 1.62f);
        public bool IsProxy => _isProxy;
        public bool IsClientPrediction => _clientPrediction;
        public int PlayerSlot => _playerSlot;
        public int HeroIndex => _heroIndex;
        public float ViewYaw => _yaw;
        public float ViewPitch => _pitch;
        public Vector3 DashIntent => _dashIntent;
        public Vector3 LastDamageSource => _lastDamageSource;
        public bool HasDamageSource => _lastDamageValid;
        public HealthState Health => _health;
        public HeroSpec Hero => _hero;
        public CharacterController Controller => _controller;
        public Camera PlayerCamera => _camera;
        public WeaponController Weapons { get; private set; }
        public MeleeController Melee { get; private set; }
        public RescueController Rescue { get; private set; }
        public AbilityController Abilities { get; private set; }
        public GrenadeController Grenades { get; private set; }
        public float DamageDealtMultiplier => _endlessDamageMultiplier;
        public float GrenadeCooldownRecoveryMultiplier => _endlessGrenadeRecoveryMultiplier;
        public float UltimateDurationMultiplier =>
            EndlessUpgradeBalanceRules.UltimateDurationMultiplier(GetEndlessStacks(EndlessUpgradeId.UltimateDuration));
        public float FragmentGrenadeDamageMultiplier =>
            EndlessUpgradeBalanceRules.FragmentGrenadeDamageMultiplier(GetEndlessStacks(EndlessUpgradeId.GrenadeDamage));
        public float FragmentGrenadeRadiusMultiplier =>
            EndlessUpgradeBalanceRules.FragmentGrenadeRadiusMultiplier(GetEndlessStacks(EndlessUpgradeId.GrenadeRadius));
        public int EndlessUpgradesApplied { get; private set; }
        public float HorizontalSpeed { get; private set; }
        public bool IsCrouching => _crouching;
        public bool IsDashing => _dashRemaining > 0f;
        public ElementStatusModel ElementStatus => _elementStatus;
        public string ActiveElementHudText
        {
            get
            {
                if (!_clientPrediction)
                    return _elementStatus.HudSummary();
                string text = "";
                if ((_clientElementFlags & 32) != 0)
                    text = "灼烧";
                if ((_clientElementFlags & 64) != 0)
                    text += (text.Length > 0 ? " · " : "") + "寒霜";
                if ((_clientElementFlags & 128) != 0)
                    text += (text.Length > 0 ? " · " : "") + "感电";
                return text;
            }
        }
        public bool HasKillPassive => _killPassiveRemaining > 0f;
        public bool OverloadActive => _overloadRemaining > 0f;
        public bool HunterVisionActive => _hunterVisionRemaining > 0f;
        public bool FortressFormActive => _fortressFormRemaining > 0f;
        public bool LifeOverloadActive => _lifeOverloadRemaining > 0f;
        public bool ComboOverdriveActive => _comboOverdriveRemaining > 0f;
        public float KillPassiveRemaining => _killPassiveRemaining;
        public float OverloadRemaining => _overloadRemaining;
        public float HunterVisionRemaining => _hunterVisionRemaining;
        public float FortressFormRemaining => _fortressFormRemaining;
        public float LifeOverloadRemaining => _lifeOverloadRemaining;
        public float ComboOverdriveRemaining => _comboOverdriveRemaining;
        public float UltimateChargeMultiplier =>
            (_stageRule == StageRule.UltimateSurge ? 1.30f :
                _stageRule == StageRule.FinalStand ? 1.20f : 1f) * _endlessUltimateChargeMultiplier;
        public Vector3 LastMoveWorld => _lastMoveWorld;
        public Quaternion AimRotation => _aimRotation;
        public float DamageReduction
        {
            get
            {
                float reduction = 0f;
                if (IsDashing)
                    reduction = 1f - (1f - reduction) * (1f - _hero.E.DamageReduction);
                if (FortressFormActive)
                    reduction = 1f - (1f - reduction) * (1f - _hero.X.DamageReduction);
                reduction = 1f - (1f - reduction) * (1f - _endlessDamageReduction);
                return reduction;
            }
        }

        public float ReloadDurationMultiplier
        {
            get
            {
                float multiplier = 1f;
                if (HasKillPassive)
                    multiplier *= _hero.PassiveReloadMultiplier;
                if (OverloadActive)
                    multiplier *= _hero.X.ReloadMultiplier;
                if (LifeOverloadActive)
                    multiplier *= _hero.X.ReloadMultiplier;
                if (ComboOverdriveActive)
                    multiplier *= 0.80f;
                return multiplier * _endlessReloadMultiplier;
            }
        }

        public float FireRateMultiplier
        {
            get
            {
                float multiplier = OverloadActive ? _hero.X.FireRateMultiplier : 1f;
                if (ComboOverdriveActive)
                    multiplier *= 1.20f;
                return multiplier * _endlessFireRateMultiplier;
            }
        }
        public float WeaponFireRateMultiplierFor(int weaponIndex)
        {
            float multiplier = OverloadActive ? _hero.X.FireRateMultiplier : 1f;
            if (ComboOverdriveActive)
                multiplier *= 1.20f;
            return multiplier * EndlessUpgradeBalanceRules.FireRateMultiplier(
                GetEndlessStacks(EndlessUpgradeId.FireRate),
                GetEndlessStacks(EndlessUpgradeId.HeavyFireRate),
                EndlessUpgradeBalanceRules.IsHeavyWeapon(weaponIndex));
        }
        public float WeaponSpreadMultiplierFor(int weaponIndex)
        {
            return EndlessUpgradeBalanceRules.IsHeavyWeapon(weaponIndex)
                ? EndlessUpgradeBalanceRules.HeavySpreadMultiplier(
                    GetEndlessStacks(EndlessUpgradeId.HeavyStability))
                : 1f;
        }
        public float WeaponDamageMultiplierFor(int weaponIndex, float distance, bool marked, bool boss)
        {
            return EndlessUpgradeBalanceRules.WeaponDamageMultiplier(
                GetEndlessStacks(EndlessUpgradeId.WeaponDamage),
                GetEndlessStacks(EndlessUpgradeId.HeavyDamage),
                EndlessUpgradeBalanceRules.IsHeavyWeapon(weaponIndex),
                GetEndlessStacks(EndlessUpgradeId.CloseQuarters),
                distance,
                GetEndlessStacks(EndlessUpgradeId.LongRange),
                GetEndlessStacks(EndlessUpgradeId.MarkedHunter),
                marked,
                GetEndlessStacks(EndlessUpgradeId.BossBreaker),
                boss);
        }
        public float RecoilMultiplier => OverloadActive ? 1f - _hero.X.Amount : 1f;
        public float HeadshotBonusMultiplier
        {
            get
            {
                float multiplier = HunterVisionActive ? _hero.X.HeadshotBonusMultiplier : 1f;
                if (_stageRule == StageRule.PrecisionTrial)
                    multiplier *= 1.25f;
                return multiplier * _endlessHeadshotMultiplier;
            }
        }
        public float QCooldownRecoveryMultiplier
        {
            get
            {
                float multiplier = 1f;
                if (FortressFormActive)
                    multiplier *= _hero.X.CooldownRecoveryMultiplier;
                if (LifeOverloadActive)
                    multiplier *= _hero.X.CooldownRecoveryMultiplier;
                if (_stageRule == StageRule.AbilitySurge)
                    multiplier *= 1.35f;
                else if (_stageRule == StageRule.FinalStand)
                    multiplier *= 1.20f;
                return multiplier * _endlessAbilityRecoveryMultiplier * _eliteSuppressionMultiplier;
            }
        }

        public int GetEndlessStacks(EndlessUpgradeId id)
        {
            int index = (int)id;
            return index >= 0 && index < _endlessLocalStacks.Length ? _endlessLocalStacks[index] : 0;
        }

        /// <summary>把一次无尽三选一强化写入本地玩家；超过叠加上限时忽略，只影响本局。</summary>
        public bool ApplyEndlessUpgrade(EndlessUpgradeId id)
        {
            int index = (int)id;
            if (index < 0 || index >= _endlessLocalStacks.Length ||
                !EndlessProgressionRules.CanApplyUpgrade(id, _endlessLocalStacks[index]))
                return false;
            _endlessLocalStacks[index]++;
            switch (id)
            {
                case EndlessUpgradeId.WeaponDamage:
                    _endlessDamageMultiplier += EndlessUpgradeBalanceRules.WeaponDamagePerStack;
                    break;
                case EndlessUpgradeId.FireRate:
                    _endlessFireRateMultiplier += EndlessUpgradeBalanceRules.FireRatePerStack;
                    break;
                case EndlessUpgradeId.FastReload:
                    _endlessReloadMultiplier = Mathf.Max(EndlessUpgradeBalanceRules.ReloadFloor,
                        _endlessReloadMultiplier * EndlessUpgradeBalanceRules.ReloadFactorPerStack);
                    break;
                case EndlessUpgradeId.Headshot:
                    _endlessHeadshotMultiplier += EndlessUpgradeBalanceRules.HeadshotPerStack;
                    break;
                case EndlessUpgradeId.MaxHealth:
                    _health.RaiseMaxHealth(EndlessUpgradeBalanceRules.MaxHealthPerStack);
                    break;
                case EndlessUpgradeId.Armor:
                    _endlessDamageReduction = Mathf.Min(EndlessUpgradeBalanceRules.ArmorCap,
                        _endlessDamageReduction + EndlessUpgradeBalanceRules.ArmorPerStack);
                    break;
                case EndlessUpgradeId.AbilityRecovery:
                    _endlessAbilityRecoveryMultiplier += EndlessUpgradeBalanceRules.AbilityRecoveryPerStack;
                    break;
                case EndlessUpgradeId.MoveSpeed:
                    _endlessMoveSpeedMultiplier += EndlessUpgradeBalanceRules.MoveSpeedPerStack;
                    break;
                case EndlessUpgradeId.GrenadeRecovery:
                    _endlessGrenadeRecoveryMultiplier += EndlessUpgradeBalanceRules.GrenadeRecoveryPerStack;
                    break;
                case EndlessUpgradeId.UltimateCharge:
                    _endlessUltimateChargeMultiplier += EndlessUpgradeBalanceRules.UltimateChargePerStack;
                    break;
                case EndlessUpgradeId.HeavyMagazine:
                    if (Weapons)
                        Weapons.AddHeavyMagazineCapacity(EndlessUpgradeBalanceRules.HeavyMagazinePerStack);
                    break;
            }
            EndlessUpgradesApplied++;
            return true;
        }

        public void Initialize(ArenaController arena, HeroSpec hero, Vector3 position)
        {
            int heroIndex = arena && arena.Game ? arena.Game.SelectedHeroIndex : 0;
            bool clientPrediction = arena && arena.Game && arena.Game.Lan != null && arena.Game.Lan.IsClient;
            InitializeInternal(arena, hero, position, 0, heroIndex, true, false, clientPrediction);
        }

        public void InitializeProxy(ArenaController arena, HeroSpec hero, Vector3 position, int slot, int heroIndex)
        {
            InitializeInternal(arena, hero, position, slot, heroIndex, false, true, false);
            if (arena && arena.Game)
                RemoteAvatar.Build(transform, heroIndex, arena.Game.Config.GetAccentColor(heroIndex));
        }

        public void InitializeClientLocal(ArenaController arena, HeroSpec hero, Vector3 position, int slot, int heroIndex)
        {
            InitializeInternal(arena, hero, position, slot, heroIndex, true, false, true);
        }

        public void ApplyCampaignSupplies(int armorLevel, int ammoLevel)
        {
            int armor = Mathf.Max(0, armorLevel);
            if (armor > 0)
                _health.AddTemporaryShield(armor * CampaignRules.ArmorShieldPerLevel, 3600f);
            int ammo = Mathf.Max(0, ammoLevel);
            if (ammo > 0 && Weapons)
                Weapons.GrantStartingReserveBonus(ammo * CampaignRules.AmmoBonusPerLevel);
        }

        public void GrantStageOverdrive(float duration)
        {
            if (!IsAlive || duration <= 0f)
                return;
            _overloadRemaining = Mathf.Max(_overloadRemaining, duration);
        }

        public void GrantStageShield(float amount, float duration)
        {
            if (!IsAlive || amount <= 0f || duration <= 0f)
                return;
            _health.AddTemporaryShield(amount, duration);
        }

        public void GrantComboOverdrive(float duration)
        {
            if (!IsAlive || duration <= 0f)
                return;
            _comboOverdriveRemaining = Mathf.Max(_comboOverdriveRemaining, duration);
        }

        public void ApplyStageRule(StageRule rule)
        {
            _stageRule = rule;
        }

        public float RestoreStageSupply(float reserveFraction, float health)
        {
            if (!IsAlive)
                return 0f;
            float healed = ReceiveHealing(health);
            if (Weapons)
                Weapons.AddReserveFraction(reserveFraction);
            return healed;
        }

        private void InitializeInternal(ArenaController arena, HeroSpec hero, Vector3 position, int slot, int heroIndex,
            bool withPresentation, bool proxy, bool clientPrediction)
        {
            _arena = arena;
            _hero = hero;
            _settings = arena.Game.Settings;
            _input = arena.Game.Input;
            _playerSlot = slot;
            _heroIndex = heroIndex;
            _isProxy = proxy;
            _clientPrediction = clientPrediction;
            _lanStateTimer = 0f;
            _controller = GetComponent<CharacterController>();
            gameObject.layer = Layers.Player;
            transform.position = position;
            _spawnPosition = position;
            _safePosition = position;
            _hasSafePosition = true;
            transform.rotation = Quaternion.identity;
            _health.Reset(hero.MaxHealth, hero.MaxShield);

            _controller.height = _standHeight;
            _controller.radius = 0.38f;
            _controller.center = new Vector3(0f, _standHeight * 0.5f, 0f);
            _controller.stepOffset = 0.35f;
            _controller.slopeLimit = 48f;
            _controller.skinWidth = 0.03f;
            _controller.minMoveDistance = 0f;

            GameObject aimAnchor = new GameObject("瞄准参考点");
            aimAnchor.transform.SetParent(transform, false);
            aimAnchor.transform.localPosition = new Vector3(0f, TargetHeight, 0f);
            _aimAnchor = aimAnchor.transform;

            if (withPresentation)
            {
                GameObject cameraObject = new GameObject("第一人称相机");
                cameraObject.transform.SetParent(transform, false);
                cameraObject.transform.localPosition = new Vector3(0f, _cameraHeight, 0f);
                _camera = cameraObject.AddComponent<Camera>();
                _camera.nearClipPlane = 0.04f;
                _camera.farClipPlane = 180f;
                _camera.clearFlags = CameraClearFlags.Skybox;
                _camera.backgroundColor = new Color(0.025f, 0.04f, 0.065f);
                _camera.fieldOfView = HipVerticalFov();
                cameraObject.AddComponent<AudioListener>();
                _postFx = cameraObject.AddComponent<ScreenPostFx>();
            }

            Weapons = gameObject.AddComponent<WeaponController>();
            Weapons.Initialize(this, arena, arena.Game.Config.GetWeaponSpecs(), withPresentation, proxy, clientPrediction);
            Melee = gameObject.AddComponent<MeleeController>();
            Melee.Initialize(this, arena, withPresentation, proxy, clientPrediction);
            Abilities = gameObject.AddComponent<AbilityController>();
            Abilities.Initialize(this, arena, hero, arena.Game.Config.GetWeaponSpecs());
            Grenades = gameObject.AddComponent<GrenadeController>();
            Grenades.Initialize(this, arena);
            Rescue = gameObject.AddComponent<RescueController>();
            Rescue.Initialize(this, arena, proxy, clientPrediction);
        }

        public void Tick(float deltaTime)
        {
            if (_dead || deltaTime <= 0f)
                return;
            if (_isProxy)
            {
                TickProxy(deltaTime);
                return;
            }
            _gameTime += deltaTime;
            if (!_clientPrediction)
                _health.Tick(deltaTime);
            TickLook();
            _aimRotation = Quaternion.Euler(CurrentViewPitch(), _yaw + Weapons.RecoilYaw, 0f);
            TickTimersAndRegen(deltaTime);
            TickMovement(deltaTime);
            Weapons.Tick(deltaTime, _input);
            Weapons.TickViewModel(deltaTime, _input.SprintHeld);
            if (Melee)
                Melee.Tick(deltaTime, _input);
            _aimRotation = Quaternion.Euler(CurrentViewPitch(), _yaw + Weapons.RecoilYaw, 0f);
            Abilities.Tick(deltaTime, _input);
            if (Grenades)
                Grenades.Tick(deltaTime, _input);
            if (Rescue)
                Rescue.Tick(deltaTime, _input);
            UpdateCameraFov(deltaTime);
            _shake = Mathf.MoveTowards(_shake, 0f, deltaTime * 2.8f);
            if (_postFx)
            {
                float healthRatio = _health.MaxHealth <= 0f ? 0f : _health.Health / _health.MaxHealth;
                _postFx.SetLowHealth(healthRatio < 0.35f ? 1f - healthRatio / 0.35f : 0f);
            }
            if (_clientPrediction)
                TickClientState(deltaTime);
        }

        private void TickClientState(float deltaTime)
        {
            _lanStateTimer -= deltaTime;
            if (_lanStateTimer > 0f)
                return;
            _lanStateTimer = 0.05f;
            if (_arena && _arena.Game && _arena.Game.Lan != null && _arena.Game.Lan.IsClient)
                _arena.Game.Lan.SendPlayerState(transform.position, _yaw, _pitch,
                    new Vector3(_lastMoveWorld.x, 0f, _lastMoveWorld.z), _crouching);
        }

        public void SnapToNetworkPosition(Vector3 position)
        {
            if (!_clientPrediction || !_controller)
                return;
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.position = new Vector3(
                Mathf.Clamp(position.x, -GameRules.PlayableHalfExtentX, GameRules.PlayableHalfExtentX),
                Mathf.Clamp(position.y, -0.25f, GameRules.MaxPlayableHeight),
                Mathf.Clamp(position.z, -GameRules.PlayableHalfExtentZ, GameRules.PlayableHalfExtentZ));
            _controller.enabled = wasEnabled;
        }

        /// <summary>把本地玩家送回最近一次稳定落地的位置；没有记录时回到出生点。</summary>
        public void RecoverToSafePosition()
        {
            Vector3 target = _hasSafePosition ? _safePosition : _spawnPosition;
            RecoverToPosition(target);
        }

        /// <summary>把本地玩家送回本局出生点，用于暂停菜单脱离卡点。</summary>
        public void RecoverToSpawn()
        {
            RecoverToPosition(_spawnPosition);
        }

        private void RecoverToPosition(Vector3 position)
        {
            if (_isProxy || _dead || !_controller)
                return;
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.position = new Vector3(
                Mathf.Clamp(position.x, -GameRules.PlayableHalfExtentX, GameRules.PlayableHalfExtentX),
                Mathf.Clamp(position.y + 0.05f, -0.25f, GameRules.MaxPlayableHeight),
                Mathf.Clamp(position.z, -GameRules.PlayableHalfExtentZ, GameRules.PlayableHalfExtentZ));
            _controller.enabled = wasEnabled;
            _safePosition = transform.position;
            _hasSafePosition = true;
            _verticalVelocity = 0f;
            _dashRemaining = 0f;
            _dashRemainingVector = Vector3.zero;
            HorizontalSpeed = 0f;
            Physics.SyncTransforms();
        }

        /// <summary>无尽跨区传送：保留武器、无尽叠层与生命状态，只迁移落点、复位安全点与朝向并清掉冲刺余量。</summary>
        public void TeleportToArenaSpawn(Vector3 position)
        {
            if (_isProxy || _dead || !_controller)
                return;
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.position = new Vector3(
                Mathf.Clamp(position.x, -GameRules.PlayableHalfExtentX, GameRules.PlayableHalfExtentX),
                Mathf.Clamp(position.y + 0.05f, -0.25f, GameRules.MaxPlayableHeight),
                Mathf.Clamp(position.z, -GameRules.PlayableHalfExtentZ, GameRules.PlayableHalfExtentZ));
            transform.rotation = Quaternion.identity;
            _yaw = 0f;
            _pitch = 0f;
            _aimRotation = Quaternion.identity;
            _controller.enabled = wasEnabled;
            _spawnPosition = transform.position;
            _safePosition = transform.position;
            _hasSafePosition = true;
            _verticalVelocity = 0f;
            _dashRemaining = 0f;
            _dashRemainingVector = Vector3.zero;
            HorizontalSpeed = 0f;
            Physics.SyncTransforms();
        }

        private bool IsOutsideSafeVolume()
        {
            Vector3 position = transform.position;
            return position.y < -2.5f
                || position.y > GameRules.MaxPlayableHeight + 2f
                || Mathf.Abs(position.x) > GameRules.PlayableHalfExtentX + 0.8f
                || Mathf.Abs(position.z) > GameRules.PlayableHalfExtentZ + 0.8f;
        }

        private void UpdateSafePositionAndRecover()
        {
            if (IsOutsideSafeVolume())
            {
                RecoverToSafePosition();
                return;
            }
            if (_controller && _controller.isGrounded
                && transform.position.y >= -0.25f
                && transform.position.y <= GameRules.MaxPlayableHeight)
            {
                _safePosition = transform.position;
                _hasSafePosition = true;
            }
        }

        private void TickProxy(float deltaTime)
        {
            _gameTime += deltaTime;
            _health.Tick(deltaTime);
            if (_dashRemaining > 0f)
            {
                _dashRemaining = Mathf.Max(0f, _dashRemaining - deltaTime);
                if (_dashRemaining <= 0f)
                    _dashRemainingVector = Vector3.zero;
            }
            TickTimersAndRegen(deltaTime);
            Weapons.TickProxy(deltaTime);
            Abilities.TickProxy(deltaTime);
            if (Grenades)
                Grenades.TickProxy(deltaTime);
            _aimRotation = Quaternion.Euler(_pitch, _yaw, 0f);
            _shake = Mathf.MoveTowards(_shake, 0f, deltaTime * 2.8f);
        }

        /// <summary>客户端用主机快照校准自身增益状态，供射速、移速与冷却恢复判断使用。</summary>
        public void ApplyNetworkStatuses(byte flags, float killPassive, float overload, float hunterVision,
            float fortressForm, float lifeOverload)
        {
            if (!_clientPrediction)
                return;
            _clientElementFlags = (byte)(flags & (32 | 64 | 128));
            _killPassiveRemaining = (flags & 1) != 0 ? Mathf.Max(0f, killPassive) : 0f;
            _overloadRemaining = (flags & 2) != 0 ? Mathf.Max(0f, overload) : 0f;
            _hunterVisionRemaining = (flags & 4) != 0 ? Mathf.Max(0f, hunterVision) : 0f;
            _fortressFormRemaining = (flags & 8) != 0 ? Mathf.Max(0f, fortressForm) : 0f;
            _lifeOverloadRemaining = (flags & 16) != 0 ? Mathf.Max(0f, lifeOverload) : 0f;
        }

        public byte BuildStatusFlags()
        {
            byte flags = 0;
            if (_killPassiveRemaining > 0f)
                flags |= 1;
            if (_overloadRemaining > 0f)
                flags |= 2;
            if (_hunterVisionRemaining > 0f)
                flags |= 4;
            if (_fortressFormRemaining > 0f)
                flags |= 8;
            if (_lifeOverloadRemaining > 0f)
                flags |= 16;
            if (_elementStatus.BurnRemaining > 0f)
                flags |= 32;
            if (_elementStatus.ChillRemaining > 0f)
                flags |= 64;
            if (_elementStatus.ShockRemaining > 0f)
                flags |= 128;
            return flags;
        }

        public void ApplyElementStatus(ElementEffectKind kind, float dps, float duration, float slowFraction)
        {
            if (!IsAlive || _clientPrediction || kind == ElementEffectKind.None || duration <= 0f)
                return;
            _elementStatus.Apply(kind, dps, duration, slowFraction, 1f);
            _lastDamageAt = _gameTime;
            if (!_isProxy && _postFx)
                _postFx.PulseDamage(kind == ElementEffectKind.Burn ? 0.30f : 0.20f);
        }

        public void ClearElementStatuses()
        {
            _elementStatus.Clear();
            _clientElementFlags = 0;
        }

        public float RecoverBetweenWaves(float healFraction)
        {
            ClearElementStatuses();
            if (!IsAlive)
                return 0f;
            float healed = ReceiveHealing(Health.MaxHealth * Mathf.Clamp01(healFraction));
            _health.RestoreShield(Health.MaxShield);
            float waveShield = EndlessUpgradeBalanceRules.ShieldOnWaveClear(
                GetEndlessStacks(EndlessUpgradeId.ShieldRecycle));
            if (waveShield > 0f)
                _health.AddTemporaryShield(waveShield, EndlessUpgradeBalanceRules.WaveClearShieldSeconds);
            _lastDamageAt = _gameTime - Mathf.Max(_hero.PassiveHealthDelay, _hero.PassiveShieldDelay) - 0.1f;
            return healed;
        }

        public void ApplyNetworkPose(Vector3 position, float yaw, float pitch, Vector3 moveDirection)
        {
            if (!_isProxy)
                return;
            Vector3 clamped = new Vector3(
                Mathf.Clamp(position.x, -GameRules.PlayableHalfExtentX, GameRules.PlayableHalfExtentX),
                Mathf.Clamp(position.y, -0.25f, GameRules.MaxPlayableHeight),
                Mathf.Clamp(position.z, -GameRules.PlayableHalfExtentZ, GameRules.PlayableHalfExtentZ));
            Vector3 delta = clamped - transform.position;
            delta.y = Mathf.Clamp(delta.y, -0.35f, 0.35f);
            const float maxStep = 2.2f;
            if (delta.sqrMagnitude > maxStep * maxStep)
                delta = delta.normalized * maxStep;
            if (_controller && _controller.enabled && delta.sqrMagnitude > 1e-7f)
                _controller.Move(delta);
            _yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
            _pitch = Mathf.Clamp(pitch, -GameRules.PitchLimit, GameRules.PitchLimit);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _lastMoveWorld = new Vector3(moveDirection.x, 0f, moveDirection.z);
            if (_lastMoveWorld.sqrMagnitude > 1f)
                _lastMoveWorld.Normalize();
            _dashIntent = _lastMoveWorld;
            _aimRotation = Quaternion.Euler(_pitch, _yaw + (Weapons ? Weapons.RecoilYaw : 0f), 0f);
        }

        public void SetNetworkCrouching(bool crouching)
        {
            if (!_isProxy || _crouching == crouching)
                return;
            _crouching = crouching;
            ApplyBodyHeight(crouching);
        }

        public void SetNetworkDashIntent(Vector3 direction)
        {
            Vector3 planar = new Vector3(direction.x, 0f, direction.z);
            _dashIntent = planar.sqrMagnitude > 0.001f ? planar.normalized : Vector3.zero;
        }

        public void NotifyNetworkDamage(float applied, Vector3 source)
        {
            if (_dead || applied <= 0f)
                return;
            _lastDamageAt = _gameTime;
            _shake = Mathf.Min(1f, _shake + Mathf.Clamp(applied / 45f, 0.18f, 0.9f));
            if (_postFx)
                _postFx.PulseDamage(Mathf.Clamp(applied / 40f, 0.25f, 0.9f));
            if (_arena)
            {
                _arena.NotifyPlayerDamaged(this, source);
                _arena.Game.Audio.Play(Sfx.Hurt, 0.7f, Random.Range(0.94f, 1.06f));
            }
        }

        public void MarkDeadFromNetwork()
        {
            if (_dead)
                return;
            _dead = true;
            _dashRemaining = 0f;
            if (Abilities)
                Abilities.ResetUltimateFlag();
        }

        /// <summary>仅供构建版多随机种子 AI 浸泡测试使用，避免玩家在自动走位前被击杀。</summary>
        public void SetDiagnosticInvulnerable(bool enabled)
        {
            _diagnosticInvulnerable = enabled;
        }

        /// <summary>构建版武器试玩使用：把视角对准世界坐标，并补偿当前后坐力。</summary>
        public void SetDiagnosticAimPoint(Vector3 worldPoint)
        {
            Vector3 delta = worldPoint - AimOrigin;
            if (delta.sqrMagnitude < 0.000001f)
                return;
            float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            float horizontal = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
            float pitch = -Mathf.Atan2(delta.y, horizontal) * Mathf.Rad2Deg;
            float recoilPitch = Weapons ? Weapons.RecoilPitch : 0f;
            float recoilYaw = Weapons ? Weapons.RecoilYaw : 0f;
            _yaw = Mathf.Repeat(yaw - recoilYaw + 180f, 360f) - 180f;
            _pitch = Mathf.Clamp(pitch + recoilPitch, -GameRules.PitchLimit, GameRules.PitchLimit);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _aimRotation = Quaternion.Euler(CurrentViewPitch(), _yaw + recoilYaw, 0f);
        }

        /// <summary>仅供自动试玩调整射击观察位，不改变正常移动、碰撞和边界规则。</summary>
        public void SetDiagnosticPosition(Vector3 worldPosition)
        {
            if (_isProxy || _clientPrediction)
                return;
            bool wasEnabled = _controller && _controller.enabled;
            if (_controller)
                _controller.enabled = false;
            transform.position = new Vector3(
                Mathf.Clamp(worldPosition.x, -GameRules.PlayableHalfExtentX, GameRules.PlayableHalfExtentX),
                worldPosition.y,
                Mathf.Clamp(worldPosition.z, -GameRules.PlayableHalfExtentZ, GameRules.PlayableHalfExtentZ));
            if (_controller)
                _controller.enabled = wasEnabled;
            Physics.SyncTransforms();
            if (worldPosition.y >= -0.25f && worldPosition.y <= GameRules.MaxPlayableHeight)
            {
                _safePosition = transform.position;
                _hasSafePosition = true;
            }
        }

        /// <summary>仅供回归测试切换本地玩家蹲姿，碰撞高度与瞄准点沿用正式更新路径。</summary>
        public void SetDiagnosticCrouching(bool crouching)
        {
            if (_isProxy || _clientPrediction)
                return;
            _crouching = crouching;
            ApplyBodyHeight(crouching);
            _targetCameraHeight = crouching ? 0.94f : 1.62f;
        }

        private void TickLook()
        {
            Vector2 look = _input.Look;
            float adsRatio = Weapons && Weapons.IsAiming
                ? CombatMath.AdsSensitivityRatio(_settings.HorizontalFov * CurrentAdsFovScale(), _settings.HorizontalFov)
                : 1f;
            float sensitivity = _settings.MouseSensitivity * adsRatio * GameRules.AdsSensitivityScale;
            _yaw += look.x * sensitivity;
            _pitch = Mathf.Clamp(_pitch - look.y * sensitivity, -GameRules.PitchLimit, GameRules.PitchLimit);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        private void TickTimersAndRegen(float deltaTime)
        {
            UpdateEliteSuppression();
            _killPassiveRemaining = Mathf.Max(0f, _killPassiveRemaining - deltaTime);
            _overloadRemaining = Countdown(_overloadRemaining, deltaTime, "超载结束");
            _hunterVisionRemaining = Countdown(_hunterVisionRemaining, deltaTime, "猎杀视界结束");
            _fortressFormRemaining = Countdown(_fortressFormRemaining, deltaTime, "堡垒形态结束");
            _lifeOverloadRemaining = Countdown(_lifeOverloadRemaining, deltaTime, "生命超载结束");
            if (_comboOverdriveRemaining > 0f)
            {
                _comboOverdriveRemaining = Mathf.Max(0f, _comboOverdriveRemaining - deltaTime);
                if (_comboOverdriveRemaining <= 0f && !_isProxy && _arena)
                    _arena.ShowToast("连杀超频结束");
            }

            if (_healPulseRemaining > 0f)
            {
                float step = Mathf.Min(_healPulseRemaining, deltaTime);
                if (!_clientPrediction)
                    _health.Heal(_healPulsePerSecond * step);
                _healPulseRemaining -= step;
            }

            if (!_clientPrediction)
            {
                float burnDamage = _elementStatus.Tick(deltaTime);
                if (burnDamage > 0f)
                {
                    float burnApplied = _health.ApplyDamage(burnDamage);
                    if (burnApplied > 0f && !_isProxy)
                    {
                        _shake = Mathf.Min(1f, _shake + burnApplied * 0.01f);
                        if (_postFx)
                            _postFx.PulseDamage(Mathf.Clamp(burnApplied / 18f, 0.08f, 0.35f));
                    }
                    if (_health.IsDead)
                    {
                        Die();
                        return;
                    }
                }
                if (_hero.PassiveShieldRegenPerSecond > 0f && _gameTime - _lastDamageAt >= _hero.PassiveShieldDelay)
                    _health.RestoreShield(_hero.PassiveShieldRegenPerSecond * deltaTime);
                if (_hero.PassiveHealthRegenPerSecond > 0f && _gameTime - _lastDamageAt >= _hero.PassiveHealthDelay)
                    _health.Heal(_hero.PassiveHealthRegenPerSecond * deltaTime);
                float fieldRecovery = EndlessUpgradeBalanceRules.FieldRecoveryPerSecond(
                    GetEndlessStacks(EndlessUpgradeId.FieldRecovery));
                if (fieldRecovery > 0f &&
                    _gameTime - _lastDamageAt >= EndlessUpgradeBalanceRules.FieldRecoveryDelaySeconds)
                    _health.Heal(fieldRecovery * deltaTime);
            }
        }

        private void UpdateEliteSuppression()
        {
            _eliteSuppressionMultiplier = 1f;
            Vector3 origin = transform.position;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || enemy.IsRemoteView || !enemy.IsElite ||
                    enemy.EliteAffix != EliteAffix.Suppressor)
                    continue;
                Vector3 delta = enemy.transform.position - origin;
                if (delta.x * delta.x + delta.z * delta.z <= 100f && Mathf.Abs(delta.y) <= 6f)
                {
                    _eliteSuppressionMultiplier = 0.75f;
                    break;
                }
            }
        }

        private float Countdown(float value, float deltaTime, string toast)
        {
            if (value <= 0f)
                return 0f;
            value -= deltaTime;
            if (value <= 0f)
            {
                value = 0f;
                if (_arena && !_isProxy)
                    _arena.ShowToast(toast);
            }
            return value;
        }

        private void TickMovement(float deltaTime)
        {
            Vector2 input = _input.Move;
            Vector3 wish = transform.right * input.x + transform.forward * input.y;
            if (wish.sqrMagnitude > 1f)
                wish.Normalize();
            _lastMoveWorld = wish;
            Vector3 planarInput = new Vector3(wish.x, 0f, wish.z);
            _dashIntent = planarInput.sqrMagnitude > 0.001f ? planarInput.normalized : Vector3.zero;

            if (_dashRemaining > 0f)
            {
                float step = Mathf.Min(deltaTime, _dashRemaining);
                Vector3 dashMove = _dashDirection * (_dashRemainingVector.magnitude / Mathf.Max(0.01f, _dashDuration)) * step;
                _controller.Move(dashMove);
                _dashRemaining -= step;
                HorizontalSpeed = dashMove.magnitude / Mathf.Max(0.0001f, step);
                UpdateSafePositionAndRecover();
                return;
            }

            bool wantsCrouch = _input.CrouchHeld;
            if (!wantsCrouch && _crouching && !CanStandUp())
                wantsCrouch = true;
            _crouching = wantsCrouch;
            ApplyBodyHeight(_crouching);
            _targetCameraHeight = _crouching ? 0.94f : 1.62f;
            _cameraHeight = Mathf.MoveTowards(_cameraHeight, _targetCameraHeight, deltaTime * 4.5f);

            bool movingForward = input.y > 0.1f;
            float speed;
            if (_crouching)
                speed = GameRules.CrouchSpeed;
            else if (Weapons && Weapons.IsAiming)
                speed = GameRules.AdsSpeed * (HunterVisionActive ? _hero.X.AdsMoveMultiplier : 1f);
            else if (_input.SprintHeld && movingForward)
                speed = GameRules.SprintSpeed;
            else
                speed = GameRules.WalkSpeed;
            speed *= _hero.MoveSpeedMultiplier * _endlessMoveSpeedMultiplier;
            if (!_clientPrediction)
                speed *= _elementStatus.MoveSpeedMultiplier();
            else if (_clientElementFlags != 0)
            {
                float clientSlow = 1f;
                if ((_clientElementFlags & 64) != 0)
                    clientSlow *= 0.62f;
                if ((_clientElementFlags & 128) != 0)
                    clientSlow *= 0.78f;
                speed *= Mathf.Max(0.35f, clientSlow);
            }

            if (_controller.isGrounded)
            {
                if (_verticalVelocity < 0f)
                    _verticalVelocity = -2f;
                if (_input.JumpPressedThisFrame && !_crouching)
                    _verticalVelocity = Mathf.Sqrt(2f * GameRules.Gravity * GameRules.JumpHeight);
            }
            _verticalVelocity -= GameRules.Gravity * deltaTime;
            Vector3 planar = wish * speed;
            HorizontalSpeed = planar.magnitude;
            _controller.Move((planar + Vector3.up * _verticalVelocity) * deltaTime);
            UpdateSafePositionAndRecover();
        }

        private bool CanStandUp()
        {
            float halfHeight = (_standHeight - _crouchHeight) * 0.5f;
            float centerY = (_standHeight + _crouchHeight) * 0.5f;
            float radius = _controller ? _controller.radius * 0.88f : 0.33f;
            Vector3 center = transform.position + Vector3.up * centerY;
            Vector3 halfExtents = new Vector3(radius, halfHeight, radius);
            return !Physics.CheckBox(center, halfExtents, transform.rotation, Layers.GroundMask,
                QueryTriggerInteraction.Ignore);
        }

        private void ApplyBodyHeight(bool crouching)
        {
            float height = crouching ? _crouchHeight : _standHeight;
            if (_controller)
            {
                _controller.height = height;
                _controller.center = new Vector3(0f, height * 0.5f, 0f);
            }
            if (_aimAnchor)
                _aimAnchor.localPosition = new Vector3(0f, TargetHeight, 0f);
        }

        private void UpdateCameraFov(float deltaTime)
        {
            if (!_camera)
                return;
            float target = Weapons && Weapons.IsAiming ? AdsVerticalFov() : HipVerticalFov();
            _camera.fieldOfView = Mathf.MoveTowards(_camera.fieldOfView, target, deltaTime * 150f);
        }

        private float HipVerticalFov()
        {
            float aspect = _camera && _camera.aspect > 0.01f ? _camera.aspect : CombatMath.ReferenceAspect;
            return CombatMath.VerticalFovFromHorizontal(_settings.HorizontalFov, aspect);
        }

        private float AdsVerticalFov()
        {
            float aspect = _camera && _camera.aspect > 0.01f ? _camera.aspect : CombatMath.ReferenceAspect;
            return CombatMath.VerticalFovFromHorizontal(_settings.HorizontalFov * CurrentAdsFovScale(), aspect);
        }

        public float CurrentAdsSensitivityRatio()
        {
            return CombatMath.AdsSensitivityRatio(_settings.HorizontalFov * CurrentAdsFovScale(), _settings.HorizontalFov);
        }

        private float CurrentAdsFovScale()
        {
            WeaponSpec spec = Weapons && Weapons.CurrentWeapon != null ? Weapons.CurrentWeapon.Spec : null;
            return spec != null && spec.AdsFovScale > 0.05f ? spec.AdsFovScale : GameRules.AdsFovScale;
        }

        private float CurrentViewPitch()
        {
            return Mathf.Clamp(_pitch - Weapons.RecoilPitch, -GameRules.PitchLimit, GameRules.PitchLimit);
        }

        private void LateUpdate()
        {
            if (!_camera)
                return;
            float shakePitch = 0f;
            float shakeYaw = 0f;
            if (_settings != null && _settings.CameraShake && _shake > 0.001f)
            {
                float t = Time.unscaledTime * 46f;
                shakePitch = Mathf.Sin(t) * _shake * 0.75f;
                shakeYaw = Mathf.Sin(t * 1.73f + 1.3f) * _shake * 0.6f;
            }
            _camera.transform.localPosition = new Vector3(0f, _cameraHeight, 0f);
            float viewPitch = Mathf.Clamp(CurrentViewPitch() + shakePitch, -GameRules.PitchLimit, GameRules.PitchLimit);
            _camera.transform.localRotation = Quaternion.Euler(
                viewPitch,
                Weapons.RecoilYaw + shakeYaw,
                0f);
        }

        public float ReceiveDamage(in DamageInfo info)
        {
            if (!IsAlive || _clientPrediction || _diagnosticInvulnerable)
                return 0f;
            float reduced = info.Amount * (1f - DamageReduction);
            float applied = _health.ApplyDamage(reduced);
            if (applied <= 0f)
                return 0f;
            _lastDamageAt = _gameTime;
            _shake = Mathf.Min(1f, _shake + Mathf.Clamp(applied / 45f, 0.18f, 0.9f));
            if (_postFx)
                _postFx.PulseDamage(Mathf.Clamp(applied / 40f, 0.25f, 0.9f));
            Vector3 source = info.Point - (info.Direction.sqrMagnitude > 0.0001f ? info.Direction.normalized : Vector3.forward) * 2f;
            _lastDamageSource = source;
            _lastDamageValid = true;
            if (_arena)
            {
                if (!_isProxy)
                {
                    _arena.NotifyPlayerDamaged(this, source);
                    _arena.Game.Audio.Play(Sfx.Hurt, 0.7f, Random.Range(0.94f, 1.06f));
                }
            }
            if (_health.IsDead)
                Die();
            return applied;
        }

        private void Die()
        {
            if (_dead)
                return;
            _dead = true;
            if (Abilities)
                Abilities.ResetUltimateFlag();
            if (_arena)
                _arena.OnPlayerDied(this);
        }

        public float ReceiveHealing(float amount)
        {
            if (_clientPrediction)
                return 0f;
            return IsAlive ? _health.Heal(amount) : 0f;
        }

        public void BeginDash(Vector3 worldDirection, float duration, float distance)
        {
            _dashDirection = worldDirection.sqrMagnitude > 0.001f ? worldDirection.normalized : transform.forward;
            _dashDuration = Mathf.Max(0.01f, duration);
            _dashRemaining = duration;
            _dashRemainingVector = _dashDirection * distance;
        }

        public void ActivateStatuses(AbilityKind kind, AbilitySpec ability)
        {
            switch (kind)
            {
                case AbilityKind.Overload:
                    _overloadRemaining = ability.Duration * UltimateDurationMultiplier;
                    break;
                case AbilityKind.HuntVision:
                    _hunterVisionRemaining = ability.Duration * UltimateDurationMultiplier;
                    break;
                case AbilityKind.FortressForm:
                    _fortressFormRemaining = ability.Duration * UltimateDurationMultiplier;
                    if (!_clientPrediction)
                        _health.AddTemporaryShield(ability.Amount, ability.Duration * UltimateDurationMultiplier);
                    break;
                case AbilityKind.RegenPulse:
                    _healPulseRemaining = ability.Duration;
                    _healPulsePerSecond = ability.SecondaryAmount / Mathf.Max(0.01f, ability.Duration);
                    if (!_clientPrediction)
                        _health.Heal(ability.Amount);
                    break;
                case AbilityKind.LifeOverload:
                    _lifeOverloadRemaining = ability.Duration * UltimateDurationMultiplier;
                    if (_clientPrediction)
                        break;
                    _health.AddTemporaryHealth(ability.Amount, ability.Duration * UltimateDurationMultiplier);
                    for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
                    {
                        PlayerController ally = RuntimeRegistry.Players[i];
                        if (ally && ally != this && ally.Team == Team && Vector3.Distance(ally.transform.position, transform.position) <= ability.Radius)
                            ally.Health.AddTemporaryHealth(ability.SecondaryAmount, ability.Duration * UltimateDurationMultiplier);
                    }
                    break;
            }
        }

        public void OnDealtDamage(IDamageable target, float applied, in DamageInfo info)
        {
            if (!(target is EnemyController))
                return;
            SessionStats stats = _arena.Stats;
            stats.DamageDealt += applied;
            if (info.FromAbility)
            {
                stats.AbilityDamage += applied;
            }
            else if (Weapons != null && stats.WeaponDamage != null && stats.WeaponDamage.Length > 0)
            {
                int weaponIndex = Mathf.Clamp(Weapons.CurrentWeaponIndex, 0, stats.WeaponDamage.Length - 1);
                stats.WeaponDamage[weaponIndex] += applied;
            }
            if (info.HitZone == HitZoneType.Head)
                stats.HeadshotHits++;
            Abilities.OnDealtDamage(applied);
            if (info.FromAbility && applied >= 1f &&
                !string.Equals(info.SourceName, "救援队友支援射击", StringComparison.Ordinal))
            {
                _arena.NotifyHit(info.HitZone == HitZoneType.Head, !target.IsAlive, applied, true, info.Point);
            }
        }

        public void OnKilledTarget(IDamageable target, in DamageInfo info)
        {
            if (!(target is EnemyController))
                return;
            _arena.Stats.Kills++;
            if (info.FromAbility)
                _arena.Stats.AbilityKills++;
            Abilities.OnKill();
            if (_hero.PassiveKillWindow > 0f)
                _killPassiveRemaining = _hero.PassiveKillWindow;
            if (_hero.PassiveFlatCooldownRefund > 0f)
                Abilities.ReduceCooldowns(_hero.PassiveFlatCooldownRefund);
            if (_hero.Id == HeroId.Pozhen && IsAlive)
                ReceiveHealing(14f);
            float killHealing = EndlessUpgradeBalanceRules.KillHealing(
                GetEndlessStacks(EndlessUpgradeId.KillHeal));
            if (killHealing > 0f && IsAlive)
                ReceiveHealing(killHealing);
            if (!_isProxy)
                _arena.ShowToast("击杀  ·  " + _hero.PassiveName);
        }

        public void ResetForCleanup()
        {
            _dead = true;
            _killPassiveRemaining = 0f;
            _overloadRemaining = 0f;
            _hunterVisionRemaining = 0f;
            _fortressFormRemaining = 0f;
            _lifeOverloadRemaining = 0f;
            _comboOverdriveRemaining = 0f;
            _healPulseRemaining = 0f;
            _dashRemaining = 0f;
            _dashDuration = 0f;
            _dashRemainingVector = Vector3.zero;
            _dashIntent = Vector3.zero;
            _lastDamageValid = false;
            _lastDamageSource = Vector3.zero;
            _health.ClearTemporaryEffects();
            _elementStatus.Clear();
            _clientElementFlags = 0;
            _lastDamageAt = -999f;
            _lanStateTimer = 0f;
            if (_postFx)
                _postFx.ResetEffect();
        }

        private void OnEnable()
        {
            RuntimeRegistry.Register(this);
        }

        private void OnDisable()
        {
            RuntimeRegistry.Unregister(this);
        }
    }
}
