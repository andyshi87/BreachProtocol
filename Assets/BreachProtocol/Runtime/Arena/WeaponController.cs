using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public sealed class WeaponRuntime
    {
        public WeaponSpec Spec;
        public int MagazineCapacity;
        public int Magazine;
        public int Reserve;
        public FireScheduler Scheduler = new FireScheduler();
    }

    public struct ShotOutcome
    {
        public bool Accepted;
        public bool HitEnemy;
        public bool Headshot;
        public bool Killed;
        public float Damage;
        public Vector3 Point;
    }

    public sealed class WeaponController : MonoBehaviour
    {
        public const int DefaultUnlockedMask = HeavyWeaponLoadoutRules.DefaultUnlockedMask;

        private PlayerController _player;
        private ArenaController _arena;
        private WeaponRuntime[] _weapons;
        private bool[] _unlocked;
        private int[] _slotToWeaponIndex;
        private bool _campaignHeavyLoadoutActive;
        private int _currentIndex;
        private float _recoilPitch;
        private float _recoilYaw;
        private float _timeSinceShot = 10f;
        private int _sprayIndex;
        private int _recoilPatternIndex;
        private float _reloadRemaining;
        private float _reloadDuration;
        private bool _reloading;
        private bool _reloadFinishedPending;
        private float _lastReloadRequestAt = -10f;
        private double _shotClock;
        private double _nextSemiShotAt;
        private float _serverNextShotAt;
        private float _lastSpreadDegrees;
        private WeaponViewModel _viewModel;
        private bool _isProxy;
        private bool _clientPrediction;

        public bool IsAiming { get; private set; }
        public float RecoilPitch => _recoilPitch;
        public float RecoilYaw => _recoilYaw;
        public bool IsReloading => _reloading;
        public float ReloadRemaining => _reloadRemaining;
        public float ReloadNormalized => _reloadDuration <= 0f ? 0f : Mathf.Clamp01(_reloadRemaining / _reloadDuration);
        public int CurrentWeaponIndex => _currentIndex;
        public int CurrentWeaponSlot => SlotForWeaponIndex(_currentIndex);
        public int WeaponCount => _weapons != null ? _weapons.Length : 0;
        public bool UsesCampaignHeavyLoadout => _campaignHeavyLoadoutActive;
        public WeaponRuntime CurrentWeapon => _weapons != null && _weapons.Length > 0 ? _weapons[_currentIndex] : null;
        public byte UnlockedMask
        {
            get
            {
                int mask = 0;
                if (_unlocked != null)
                    for (int i = 0; i < _unlocked.Length && i < 8; i++)
                        if (_unlocked[i])
                            mask |= 1 << i;
                return (byte)mask;
            }
        }
        public float CurrentSpreadDegrees => _lastSpreadDegrees;
        public float ReloadDurationMultiplier => _player.ReloadDurationMultiplier;
        public bool IsProxy => _isProxy;
        public bool IsClientPrediction => _clientPrediction;
        public bool InfiniteReserve { get; private set; }
        public bool InfiniteMagazine { get; private set; }

        public void Initialize(PlayerController player, ArenaController arena, WeaponSpec[] weaponSpecs,
            bool createPresentation = true, bool proxy = false, bool clientPrediction = false)
        {
            _player = player;
            _arena = arena;
            _isProxy = proxy;
            _clientPrediction = clientPrediction;
            _weapons = new WeaponRuntime[weaponSpecs.Length];
            _unlocked = new bool[weaponSpecs.Length];
            _slotToWeaponIndex = new int[weaponSpecs.Length];
            for (int i = 0; i < weaponSpecs.Length; i++)
            {
                WeaponSpec spec = weaponSpecs[i];
                _unlocked[i] = i < 2;
                _slotToWeaponIndex[i] = i;
                _weapons[i] = new WeaponRuntime
                {
                    Spec = spec,
                    MagazineCapacity = spec.MagazineSize,
                    Magazine = spec.MagazineSize,
                    Reserve = spec.ReserveAmmo
                };
            }
            _currentIndex = 0;
            if (createPresentation && player && player.PlayerCamera)
                _viewModel = WeaponViewModel.Create(player.PlayerCamera.transform);
        }

        public void ConfigureCampaignInitialHeavy(InitialHeavyWeapon selection)
        {
            if (_weapons == null || _weapons.Length == 0)
                return;
            selection = HeavyWeaponLoadoutRules.NormalizeSelection(selection);
            if (_slotToWeaponIndex == null || _slotToWeaponIndex.Length != _weapons.Length)
                _slotToWeaponIndex = new int[_weapons.Length];
            string[] ordered = HeavyWeaponLoadoutRules.OrderedWeaponIds(selection);
            for (int slot = 0; slot < _slotToWeaponIndex.Length; slot++)
            {
                int index = slot < ordered.Length ? FindWeaponIndex(ordered[slot]) : -1;
                _slotToWeaponIndex[slot] = index >= 0 ? index : slot;
            }
            _campaignHeavyLoadoutActive = selection != InitialHeavyWeapon.None;
            ApplyUnlockedMask(HeavyWeaponLoadoutRules.CanonicalUnlockedMask(selection));
            if (!IsWeaponUnlocked(_currentIndex))
                _currentIndex = 0;
        }

        public int WeaponIndexForSlot(int slot)
        {
            return _slotToWeaponIndex != null && slot >= 0 && slot < _slotToWeaponIndex.Length
                ? _slotToWeaponIndex[slot]
                : -1;
        }

        public int SlotForWeaponIndex(int index)
        {
            if (_slotToWeaponIndex != null)
            {
                for (int slot = 0; slot < _slotToWeaponIndex.Length; slot++)
                    if (_slotToWeaponIndex[slot] == index)
                        return slot;
            }
            return index;
        }

        private int FindWeaponIndex(string weaponId)
        {
            if (_weapons == null || string.IsNullOrEmpty(weaponId))
                return -1;
            for (int i = 0; i < _weapons.Length; i++)
                if (_weapons[i] != null && _weapons[i].Spec != null &&
                    string.Equals(_weapons[i].Spec.Id, weaponId, System.StringComparison.OrdinalIgnoreCase))
                    return i;
            return -1;
        }

        public int MagazineAt(int index)
        {
            return _weapons != null && index >= 0 && index < _weapons.Length ? _weapons[index].Magazine : 0;
        }

        public int ReserveAt(int index)
        {
            return _weapons != null && index >= 0 && index < _weapons.Length ? _weapons[index].Reserve : 0;
        }

        public bool IsWeaponUnlocked(int index)
        {
            return _unlocked != null && index >= 0 && index < _unlocked.Length && _unlocked[index];
        }

        public bool TryUnlockWeapon(int index)
        {
            if (_weapons == null || index < 0 || index >= _weapons.Length || !_player || !_player.IsAlive ||
                IsWeaponUnlocked(index))
                return false;

            _unlocked[index] = true;
            WeaponRuntime unlocked = _weapons[index];
            unlocked.Magazine = unlocked.MagazineCapacity;
            unlocked.Reserve = Mathf.Max(unlocked.Reserve, unlocked.Spec.ReserveAmmo);
            SwitchWeapon(index);
            return true;
        }

        public void UnlockAllWeapons()
        {
            if (_weapons == null || _unlocked == null)
                return;
            for (int i = 0; i < _weapons.Length && i < _unlocked.Length; i++)
            {
                _unlocked[i] = true;
                _weapons[i].Magazine = Mathf.Max(_weapons[i].Magazine, _weapons[i].MagazineCapacity);
                _weapons[i].Reserve = Mathf.Max(_weapons[i].Reserve, _weapons[i].Spec.ReserveAmmo);
            }
        }

        public void SetInfiniteReserve(bool enabled)
        {
            InfiniteReserve = enabled;
            if (enabled)
                RefillReserve();
        }

        public void SetInfiniteMagazine(bool enabled)
        {
            InfiniteMagazine = enabled;
            if (enabled)
            {
                InfiniteReserve = true;
                CancelReload();
                RefillReserve();
                if (_weapons != null)
                    for (int i = 0; i < _weapons.Length; i++)
                        _weapons[i].Magazine = _weapons[i].MagazineCapacity;
            }
        }

        public bool TrySelectWeapon(int index)
        {
            if (_weapons == null || index < 0 || index >= _weapons.Length)
                return false;
            if (!IsWeaponUnlocked(index))
            {
                NotifyLockedWeaponPress(index);
                return false;
            }
            if (_currentIndex == index)
                return true;
            SwitchWeapon(index);
            return true;
        }

        public bool TrySelectSlot(int slot)
        {
            int index = WeaponIndexForSlot(slot);
            return index >= 0 && TrySelectWeapon(index);
        }

        public void AddHeavyMagazineCapacity(int amount)
        {
            if (_weapons == null || amount <= 0)
                return;
            for (int i = EndlessUpgradeBalanceRules.HeavyFirstWeaponIndex;
                 i <= EndlessUpgradeBalanceRules.HeavyLastWeaponIndex && i < _weapons.Length; i++)
            {
                _weapons[i].MagazineCapacity += amount;
                _weapons[i].Magazine = Mathf.Min(_weapons[i].MagazineCapacity,
                    _weapons[i].Magazine + amount);
            }
        }

        private void ApplyUnlockedMask(byte mask)
        {
            if (_unlocked == null || _weapons == null)
                return;
            byte effective = mask == 0 ? (byte)DefaultUnlockedMask : mask;
            for (int i = 0; i < _unlocked.Length; i++)
                _unlocked[i] = (effective & (1 << i)) != 0;
            if (!IsWeaponUnlocked(_currentIndex))
                _currentIndex = 0;
        }

        public void Tick(float deltaTime, BreachInput input)
        {
            if (_weapons == null || _weapons.Length == 0 || deltaTime <= 0f)
                return;

            AdvanceShotClock(deltaTime);
            TickRecoilTimers(deltaTime);
            if (_clientPrediction)
            {
                TickClientPrediction(deltaTime, input);
                return;
            }

            int pressedSlot = PressedWeaponSlot(input);
            int pressedIndex = pressedSlot >= 0 ? WeaponIndexForSlot(pressedSlot) : -1;
            bool switched = false;
            if (pressedIndex >= 0)
            {
                if (!IsWeaponUnlocked(pressedIndex))
                {
                    NotifyLockedWeaponPress(pressedIndex);
                }
                else if (_currentIndex != pressedIndex)
                {
                    SwitchWeapon(pressedIndex);
                    switched = true;
                }
            }

            TickReloadTimer(deltaTime);

            if (!switched && input.ReloadPressedThisFrame)
                TryStartReload();

            IsAiming = input.AimHeld && !_reloading && !_player.IsDashing;
            if (switched)
                return;

            WeaponRuntime weapon = CurrentWeapon;
            bool canFire = !_reloading && (InfiniteMagazine || weapon.Magazine > 0);
            float rate = weapon.Spec.FireRate * _player.WeaponFireRateMultiplierFor(_currentIndex);

            if (weapon.Spec.Automatic)
            {
                if (!canFire)
                {
                    if (input.FireHeld && !InfiniteMagazine && weapon.Magazine <= 0)
                        TryStartReload();
                    weapon.Scheduler.Release();
                    return;
                }
                int shots = weapon.Scheduler.Advance(deltaTime, input.FireHeld, rate, 16);
                for (int i = 0; i < shots && (InfiniteMagazine || weapon.Magazine > 0); i++)
                    FireShot(weapon);
                if (!InfiniteMagazine && weapon.Magazine <= 0 && input.FireHeld)
                    TryStartReload();
            }
            else
            {
                if (input.FirePressedThisFrame)
                {
                    if (!InfiniteMagazine && weapon.Magazine <= 0)
                    {
                        TryStartReload();
                    }
                    else if (!_reloading && _shotClock + 1e-6 >= _nextSemiShotAt)
                    {
                        FireShot(weapon);
                        _nextSemiShotAt = _shotClock + 1.0 / Mathf.Max(0.01f, rate);
                    }
                }
            }
        }

        /// <summary>主机端客户端代理的计时推进入口，不读取本地输入。</summary>
        public void TickProxy(float deltaTime)
        {
            if (_weapons == null || _weapons.Length == 0 || deltaTime <= 0f)
                return;
            AdvanceShotClock(deltaTime);
            TickRecoilTimers(deltaTime);
            TickReloadTimer(deltaTime);
            IsAiming = false;
        }

        private void TickClientPrediction(float deltaTime, BreachInput input)
        {
            int requestedSwitch = -1;
            int pressedSlot = PressedWeaponSlot(input);
            int pressedIndex = pressedSlot >= 0 ? WeaponIndexForSlot(pressedSlot) : -1;
            if (pressedIndex >= 0)
            {
                if (!IsWeaponUnlocked(pressedIndex))
                    NotifyLockedWeaponPress(pressedIndex);
                else if (_currentIndex != pressedIndex)
                    requestedSwitch = pressedIndex;
            }
            if (requestedSwitch >= 0 && _arena && _arena.Game && _arena.Game.Lan != null)
                _arena.Game.Lan.RequestSwitch(requestedSwitch);

            TickReloadTimer(deltaTime);
            if (requestedSwitch >= 0)
            {
                IsAiming = input.AimHeld && !_player.IsDashing;
                return;
            }

            if (input.ReloadPressedThisFrame)
                RequestClientReload();

            IsAiming = input.AimHeld && !_reloading && !_reloadFinishedPending && !_player.IsDashing;
            WeaponRuntime weapon = CurrentWeapon;
            float rate = weapon.Spec.FireRate * _player.WeaponFireRateMultiplierFor(_currentIndex);
            bool blocked = !InfiniteMagazine && (_reloading || _reloadFinishedPending);

            if (weapon.Spec.Automatic)
            {
                if (blocked || (!InfiniteMagazine && weapon.Magazine <= 0))
                {
                    if (input.FireHeld && !InfiniteMagazine && weapon.Magazine <= 0 && !blocked)
                        RequestClientReload();
                    weapon.Scheduler.Release();
                    return;
                }
                int shots = weapon.Scheduler.Advance(deltaTime, input.FireHeld, rate, 16);
                for (int i = 0; i < shots && (InfiniteMagazine || weapon.Magazine > 0); i++)
                    FireShot(weapon);
                if (!InfiniteMagazine && weapon.Magazine <= 0 && input.FireHeld)
                    RequestClientReload();
            }
            else
            {
                if (input.FirePressedThisFrame)
                {
                    if (!InfiniteMagazine && weapon.Magazine <= 0)
                        RequestClientReload();
                    else if (!blocked && _shotClock + 1e-6 >= _nextSemiShotAt)
                    {
                        FireShot(weapon);
                        _nextSemiShotAt = _shotClock + 1.0 / Mathf.Max(0.01f, rate);
                    }
                }
            }
        }

        private int PressedWeaponSlot(BreachInput input)
        {
            if (input == null)
                return -1;
            if (input.Weapon1PressedThisFrame && _weapons.Length > 0)
                return 0;
            if (input.Weapon2PressedThisFrame && _weapons.Length > 1)
                return 1;
            if (input.Weapon3PressedThisFrame && _weapons.Length > 2)
                return 2;
            if (input.Weapon4PressedThisFrame && _weapons.Length > 3)
                return 3;
            if (input.Weapon5PressedThisFrame && _weapons.Length > 4)
                return 4;
            return -1;
        }

        private void NotifyLockedWeaponPress(int index)
        {
            if (!_arena || _weapons == null || index < 0 || index >= _weapons.Length || IsWeaponUnlocked(index))
                return;
            string pickupColor = index == 2 ? "橙色" : index == 4 ? "紫金色" : "青蓝色";
            _arena.ShowToast(_weapons[index].Spec.DisplayName + " 尚未解锁 · 寻找" + pickupColor + "地面拾取物");
        }

        private void RequestClientReload()
        {
            WeaponRuntime weapon = CurrentWeapon;
            if (weapon == null || _reloading || _reloadFinishedPending)
                return;
            if (weapon.Magazine >= weapon.MagazineCapacity || weapon.Reserve <= 0)
                return;
            if (_shotClock - _lastReloadRequestAt < 0.2f)
                return;
            _lastReloadRequestAt = (float)_shotClock;
            if (_arena && _arena.Game && _arena.Game.Lan != null)
                _arena.Game.Lan.RequestReload(_currentIndex);
        }

        private void AdvanceShotClock(float deltaTime)
        {
            _shotClock += deltaTime;
            _timeSinceShot += deltaTime;
        }

        private void TickRecoilTimers(float deltaTime)
        {
            if (_timeSinceShot >= 0.35f)
                _sprayIndex = 0;
            if (_timeSinceShot >= GameRules.RecoilResetDelay)
            {
                _recoilPitch = Mathf.MoveTowards(_recoilPitch, 0f, 16f * deltaTime);
                _recoilYaw = Mathf.MoveTowards(_recoilYaw, 0f, 12f * deltaTime);
                _recoilPatternIndex = 0;
            }
        }

        private void TickReloadTimer(float deltaTime)
        {
            if (!_reloading)
                return;
            _reloadRemaining -= deltaTime;
            if (_reloadRemaining > 0f)
                return;
            _reloadRemaining = 0f;
            if (_clientPrediction)
            {
                // 客户端只负责动画与倒计时，弹匣数字等主机快照下发。
                _reloading = false;
                _reloadFinishedPending = true;
            }
            else
            {
                FinishReload();
            }
        }

        private void SwitchWeapon(int index)
        {
            CancelReload();
            CurrentWeapon.Scheduler.Reset();
            _currentIndex = index;
            _nextSemiShotAt = _shotClock;
            _sprayIndex = 0;
            if (_viewModel)
                _viewModel.PlaySwitch();
        }

        private void TryStartReload()
        {
            if (_clientPrediction)
            {
                RequestClientReload();
                return;
            }
            StartReloadCore();
        }

        private bool StartReloadCore()
        {
            WeaponRuntime weapon = CurrentWeapon;
            if (InfiniteMagazine || weapon == null || _reloading || weapon.Magazine >= weapon.MagazineCapacity ||
                (!InfiniteReserve && weapon.Reserve <= 0))
                return false;
            _reloading = true;
            _reloadDuration = Mathf.Max(0.05f, weapon.Spec.ReloadDuration * _player.ReloadDurationMultiplier);
            _reloadRemaining = _reloadDuration;
            weapon.Scheduler.Release();
            _arena.Game.Audio.Play(Sfx.Reload, 0.7f);
            _arena.ShowToast("换弹中  " + _reloadDuration.ToString("0.00") + " 秒");
            return true;
        }

        private void FinishReload()
        {
            WeaponRuntime weapon = CurrentWeapon;
            int missing = weapon.MagazineCapacity - weapon.Magazine;
            int transfer = InfiniteReserve ? missing : Mathf.Min(missing, weapon.Reserve);
            weapon.Magazine += transfer;
            if (!InfiniteReserve)
                weapon.Reserve -= transfer;
            _reloading = false;
            _reloadRemaining = 0f;
            _nextSemiShotAt = _shotClock;
            weapon.Scheduler.ResetCadence();
        }

        public void CancelReload()
        {
            _reloading = false;
            _reloadFinishedPending = false;
            _reloadRemaining = 0f;
        }

        public bool ServerTryReload(byte weaponIndex)
        {
            if (_weapons == null || weaponIndex != _currentIndex)
                return false;
            return StartReloadCore();
        }

        public bool ServerTrySwitch(byte weaponIndex)
        {
            if (_weapons == null || weaponIndex >= _weapons.Length || weaponIndex == _currentIndex ||
                !IsWeaponUnlocked(weaponIndex))
                return false;
            SwitchWeapon(weaponIndex);
            return true;
        }

        public bool ServerTryFire(byte weaponIndex, Vector3 origin, Vector3 direction, bool aiming, out ShotOutcome outcome)
        {
            outcome = default;
            if (_weapons == null || _weapons.Length == 0 || !_player.IsAlive || _reloading || weaponIndex != _currentIndex ||
                !IsWeaponUnlocked(weaponIndex))
                return false;
            WeaponRuntime weapon = CurrentWeapon;
            if (!InfiniteMagazine && weapon.Magazine <= 0)
                return false;
            float rate = weapon.Spec.FireRate * _player.WeaponFireRateMultiplierFor(_currentIndex);
            if (_shotClock + 0.035 < _serverNextShotAt)
                return false;
            _serverNextShotAt = (float)_shotClock + 1.0f / Mathf.Max(0.01f, rate);
            Vector3 aim = direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : _player.AimRotation * Vector3.forward;
            origin = ResolvePlayerShotOrigin(origin);
            outcome = FireShotCore(weapon, origin, aim, aiming, true, false);
            outcome.Accepted = true;
            return true;
        }

        /// <summary>构建版自动试玩使用：沿用玩家开火的散布、后坐力与权威射线结算。</summary>
        public bool DiagnosticTryFire(bool aiming, out ShotOutcome outcome)
        {
            outcome = default;
            if (_weapons == null || _weapons.Length == 0 || _isProxy || _clientPrediction ||
                !_player.IsAlive || _reloading)
                return false;
            WeaponRuntime weapon = CurrentWeapon;
            if (weapon == null || (!InfiniteMagazine && weapon.Magazine <= 0))
                return false;
            float rate = weapon.Spec.FireRate * _player.WeaponFireRateMultiplierFor(_currentIndex);
            if (_shotClock + 0.035 < _serverNextShotAt)
                return false;
            _serverNextShotAt = (float)_shotClock + 1.0f / Mathf.Max(0.01f, rate);
            outcome = FireShot(weapon, aiming);
            outcome.Accepted = true;
            return true;
        }

        public void ApplyClientSnapshot(in LanWeaponSnapshot snapshot)
        {
            if (!_clientPrediction || _weapons == null || _weapons.Length == 0)
                return;
            InfiniteReserve = snapshot.InfiniteReserve;
            InfiniteMagazine = snapshot.InfiniteMagazine;
            if (InfiniteMagazine)
            {
                _reloading = false;
                _reloadFinishedPending = false;
                _reloadRemaining = 0f;
            }
            ApplyUnlockedMask(snapshot.UnlockedMask);
            int count = Mathf.Min(_weapons.Length, 5);
            int target = Mathf.Clamp(snapshot.CurrentIndex, 0, count - 1);
            if (!IsWeaponUnlocked(target))
                target = 0;
            bool switched = false;
            if (target != _currentIndex)
            {
                _currentIndex = target;
                _nextSemiShotAt = _shotClock;
                _sprayIndex = 0;
                _recoilPatternIndex = 0;
                _reloadFinishedPending = false;
                if (_viewModel)
                    _viewModel.PlaySwitch();
                switched = true;
            }

            if (snapshot.Reloading && !InfiniteMagazine)
            {
                if (!_reloading && !_reloadFinishedPending)
                {
                    WeaponRuntime reloadWeapon = CurrentWeapon;
                    _reloading = true;
                    _reloadDuration = Mathf.Max(0.05f, reloadWeapon.Spec.ReloadDuration * _player.ReloadDurationMultiplier);
                    _reloadRemaining = Mathf.Clamp(snapshot.ReloadRemaining, 0.02f, _reloadDuration);
                    reloadWeapon.Scheduler.Release();
                }
                return;
            }

            bool finishedReload = _reloading || _reloadFinishedPending;
            if (_reloading)
            {
                _reloading = false;
                _reloadRemaining = 0f;
            }
            _reloadFinishedPending = false;
            if (finishedReload)
            {
                _nextSemiShotAt = _shotClock;
                CurrentWeapon.Scheduler.ResetCadence();
            }

            for (int i = 0; i < count; i++)
            {
                WeaponRuntime weapon = _weapons[i];
                int hostMagazine = i == 0 ? snapshot.Magazine0 :
                    i == 1 ? snapshot.Magazine1 :
                    i == 2 ? snapshot.Magazine2 :
                    i == 3 ? snapshot.Magazine3 : snapshot.Magazine4;
                int hostReserve = i == 0 ? snapshot.Reserve0 :
                    i == 1 ? snapshot.Reserve1 :
                    i == 2 ? snapshot.Reserve2 :
                    i == 3 ? snapshot.Reserve3 : snapshot.Reserve4;
                weapon.Reserve = InfiniteReserve ? weapon.Spec.ReserveAmmo : Mathf.Clamp(hostReserve, 0, weapon.Spec.ReserveAmmo);
                if (InfiniteMagazine)
                {
                    weapon.Magazine = weapon.MagazineCapacity;
                    continue;
                }
                bool active = i == _currentIndex;
                if (!active)
                {
                    weapon.Magazine = Mathf.Clamp(hostMagazine, 0, weapon.MagazineCapacity);
                    continue;
                }
                bool adopt = switched || finishedReload || weapon.Magazine <= 0 || hostMagazine < weapon.Magazine ||
                             Mathf.Abs(hostMagazine - weapon.Magazine) > 4;
                if (adopt)
                    weapon.Magazine = Mathf.Clamp(hostMagazine, 0, weapon.MagazineCapacity);
            }
        }

        private ShotOutcome FireShot(WeaponRuntime weapon, bool? aimingOverride = null)
        {
            bool aiming = aimingOverride ?? IsAiming;
            float movementFactor = Mathf.Clamp01(_player.HorizontalSpeed / GameRules.WalkSpeed);
            float sprayT = Mathf.Clamp01(_sprayIndex / 8f);
            float spread = Mathf.Lerp(weapon.Spec.FirstSpreadDegrees, weapon.Spec.MaxSpreadDegrees, sprayT) +
                           weapon.Spec.MovementSpreadDegrees * movementFactor;
            if (aiming)
                spread *= weapon.Spec.AdsSpreadMultiplier;
            _lastSpreadDegrees = spread;
            SpreadOffset offset = CombatMath.SampleDisc(spread, Random.value, Random.value);
            Quaternion aim = _player.AimRotation;
            Vector3 direction = aim * (Quaternion.Euler(-offset.Y, offset.X, 0f) * Vector3.forward);
            Vector3 origin = ResolvePlayerShotOrigin(_player.AimOrigin);
            return FireShotCore(weapon, origin, direction, aiming, !_clientPrediction, false);
        }

        private ShotOutcome FireShotCore(WeaponRuntime weapon, Vector3 origin, Vector3 direction, bool aiming,
            bool authoritative, bool fromServerRequest)
        {
            WeaponSpec spec = weapon.Spec;
            if (!InfiniteMagazine)
                weapon.Magazine = Mathf.Max(0, weapon.Magazine - 1);
            if (authoritative)
                _arena.Stats.ShotsFired++;

            ShotOutcome outcome = default;
            bool hitEnemy = false;
            bool countedHit = false;
            bool spawnedImpact = false;
            bool anyHeadshot = false;
            bool anyKill = false;
            float totalDamage = 0f;
            Vector3 baseDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            int pelletCount = Mathf.Max(1, spec.PelletCount);
            float pelletSpread = spec.FirstSpreadDegrees * (aiming ? spec.AdsSpreadMultiplier : 1f) *
                                 _player.WeaponSpreadMultiplierFor(_currentIndex);
            Vector3 muzzle = Vector3.zero;
            bool spawnTracers = _arena && _arena.DynamicRoot;
            if (spawnTracers)
                muzzle = ComputeMuzzle(origin, baseDirection);
            Color tracerColor = pelletCount > 1
                ? new Color(1f, 0.60f, 0.28f, 0.78f)
                : spec.Automatic
                    ? new Color(1f, 0.72f, 0.32f, 0.85f)
                    : new Color(1f, 0.86f, 0.45f, 0.85f);

            for (int pelletIndex = 0; pelletIndex < pelletCount; pelletIndex++)
            {
                Vector3 pelletDirection = pelletIndex == 0
                    ? baseDirection
                    : ApplySpread(baseDirection, pelletSpread);
                Vector3 tracerEnd = origin + pelletDirection * 60f;
                if (CombatQueries.RaycastForTeam(Team.PlayerTeam, new Ray(origin, pelletDirection), 150f,
                        out RaycastHit hit))
                {
                    tracerEnd = hit.point;
                    EnemyController enemy = null;
                    TrainingTarget trainingTarget = null;
                    HitZoneType zoneType = HitZoneType.Torso;
                    HitZone zone = hit.collider.GetComponent<HitZone>();
                    if (zone && zone.Owner)
                    {
                        enemy = zone.Owner;
                        zoneType = zone.Zone;
                    }
                    else if (zone && zone.Target)
                    {
                        trainingTarget = zone.Target;
                        zoneType = zone.Zone;
                    }
                    else
                    {
                        enemy = hit.collider.GetComponentInParent<EnemyController>();
                        if (!enemy)
                            trainingTarget = hit.collider.GetComponentInParent<TrainingTarget>();
                    }

                    if (enemy && enemy.IsAlive)
                    {
                        if (enemy.IsRemoteView || !authoritative)
                        {
                            if (!spawnedImpact)
                            {
                                _arena.SpawnImpactEffect(hit.point, hit.normal);
                                spawnedImpact = true;
                            }
                        }
                        else
                        {
                            float zoneMultiplier = zoneType == HitZoneType.Head
                                ? spec.HeadMultiplier * _player.HeadshotBonusMultiplier
                                : zoneType == HitZoneType.Limb ? spec.LimbMultiplier : 1f;
                            float damage = CombatMath.DamagePerShot(spec, hit.distance, zoneMultiplier) *
                                           _player.WeaponDamageMultiplierFor(_currentIndex, hit.distance,
                                               enemy.IsMarked, enemy.Spec != null && enemy.Spec.IsBoss);
                            bool wasAlive = enemy.IsAlive;
                            DamageInfo info = new DamageInfo
                            {
                                SourceTeam = Team.PlayerTeam,
                                PlayerSource = _player,
                                Amount = damage,
                                Point = hit.point,
                                Direction = pelletDirection,
                                HitZone = zoneType,
                                SourceName = spec.DisplayName
                            };
                            float applied = DamageSystem.Apply(enemy, in info);
                            if (applied > 0f)
                            {
                                if (!countedHit)
                                {
                                    _arena.Stats.ShotsHit++;
                                    countedHit = true;
                                }
                                hitEnemy = true;
                                totalDamage += applied;
                                anyHeadshot |= zoneType == HitZoneType.Head;
                                anyKill |= wasAlive && !enemy.IsAlive;
                                outcome.HitEnemy = true;
                                outcome.Point = hit.point;
                            }
                        }
                    }
                    else
                    {
                        if (trainingTarget && trainingTarget.IsAlive)
                        {
                            if (authoritative)
                            {
                                float zoneMultiplier = zoneType == HitZoneType.Head
                                    ? spec.HeadMultiplier * _player.HeadshotBonusMultiplier
                                    : zoneType == HitZoneType.Limb ? spec.LimbMultiplier : 1f;
                                float damage = CombatMath.DamagePerShot(spec, hit.distance, zoneMultiplier) *
                                               _player.WeaponDamageMultiplierFor(_currentIndex, hit.distance,
                                                   false, false);
                                DamageInfo targetInfo = new DamageInfo
                                {
                                    SourceTeam = Team.PlayerTeam,
                                    PlayerSource = _player,
                                    Amount = damage,
                                    Point = hit.point,
                                    Direction = pelletDirection,
                                    HitZone = zoneType,
                                    SourceName = spec.DisplayName
                                };
                                float applied = DamageSystem.Apply(trainingTarget, in targetInfo);
                                if (applied > 0f)
                                {
                                    if (!countedHit)
                                    {
                                        _arena.Stats.ShotsHit++;
                                        countedHit = true;
                                    }
                                    hitEnemy = true;
                                    totalDamage += applied;
                                    anyHeadshot |= zoneType == HitZoneType.Head;
                                    outcome.HitEnemy = true;
                                    outcome.Point = hit.point;
                                }
                            }
                            if (!spawnedImpact)
                            {
                                _arena.SpawnImpactEffect(hit.point, hit.normal);
                                spawnedImpact = true;
                            }
                        }
                        else
                        {
                            StageInteractable device = hit.collider.GetComponentInParent<StageInteractable>();
                            if (authoritative && device && device.IsAlive)
                            {
                                float deviceDamage = CombatMath.DamagePerShot(spec, hit.distance, 1f) *
                                                     _player.DamageDealtMultiplier;
                                DamageInfo deviceInfo = new DamageInfo
                                {
                                    SourceTeam = Team.PlayerTeam,
                                    PlayerSource = _player,
                                    Amount = deviceDamage,
                                    Point = hit.point,
                                    Direction = pelletDirection,
                                    HitZone = HitZoneType.Torso,
                                    SourceName = spec.DisplayName
                                };
                                float applied = DamageSystem.Apply(device, in deviceInfo);
                                if (applied > 0f)
                                {
                                    if (!countedHit)
                                    {
                                        _arena.Stats.ShotsHit++;
                                        countedHit = true;
                                    }
                                    hitEnemy = true;
                                    totalDamage += applied;
                                    outcome.HitEnemy = true;
                                    outcome.Point = hit.point;
                                }
                            }
                            EnergyWall wall = hit.collider.GetComponentInParent<EnergyWall>();
                            if (authoritative && wall && wall.Team != Team.PlayerTeam)
                            {
                                DamageInfo wallInfo = new DamageInfo
                                {
                                    SourceTeam = Team.PlayerTeam,
                                    Amount = spec.BaseDamage * CombatMath.FalloffMultiplier(spec, hit.distance) *
                                             _player.DamageDealtMultiplier,
                                    Point = hit.point,
                                    Direction = pelletDirection,
                                    SourceName = spec.DisplayName
                                };
                                DamageSystem.Apply(wall, in wallInfo);
                            }
                            if (!spawnedImpact)
                            {
                                _arena.SpawnImpactEffect(hit.point, hit.normal);
                                spawnedImpact = true;
                            }
                        }
                    }
                }
                if (spawnTracers)
                    VisualEffects.SpawnTracer(_arena.DynamicRoot, muzzle, tracerEnd, tracerColor);
            }

            outcome.Headshot = anyHeadshot;
            outcome.Killed = anyKill;
            outcome.Damage = totalDamage;
            if (authoritative && !_isProxy && hitEnemy)
            {
                _arena.NotifyHit(anyHeadshot, anyKill, totalDamage, false, outcome.Point);
                _arena.Game.Audio.Play(anyHeadshot ? Sfx.Headshot : Sfx.Hit, 0.8f, Random.Range(0.95f, 1.06f));
            }
            if (authoritative && !_isProxy && !hitEnemy)
                _arena.NotifyMiss();

            float recoilMultiplier = _player.RecoilMultiplier;
            _recoilPitch = Mathf.Min(15f, _recoilPitch + spec.RecoilPitchAt(_recoilPatternIndex) * recoilMultiplier);
            _recoilYaw = Mathf.Clamp(_recoilYaw + spec.RecoilYawAt(_recoilPatternIndex) * recoilMultiplier, -7f, 7f);
            _recoilPatternIndex++;
            _sprayIndex++;
            _timeSinceShot = 0f;
            if (_viewModel)
                _viewModel.PlayFire();
            if (!_isProxy)
            {
                Sfx fireSfx = spec.Id == "s12" ? Sfx.ShotgunShot :
                    spec.Id == "v4" || spec.Id == "awm" ? Sfx.RailShot :
                    spec.Id == "p9" ? Sfx.PistolShot : Sfx.RifleShot;
                float volume = pelletCount > 1 || spec.Id == "v4" || spec.Id == "awm" ? 0.78f : 0.64f;
                float pitchMin = spec.Id == "awm" ? 0.78f : 0.97f;
                float pitchMax = spec.Id == "awm" ? 0.84f : 1.03f;
                _arena.Game.Audio.Play(fireSfx, volume, Random.Range(pitchMin, pitchMax));
            }
            if (_arena)
                _arena.NotifyGunshot(origin, pelletCount > 1 ? 1.35f : spec.Automatic ? 1f : 0.85f);

            if (_clientPrediction && !fromServerRequest && _arena && _arena.Game && _arena.Game.Lan != null)
                _arena.Game.Lan.RequestFire(_currentIndex, origin, direction, aiming);
            return outcome;
        }

        private static Vector3 ApplySpread(Vector3 direction, float spreadDegrees)
        {
            if (spreadDegrees <= 0.0001f)
                return direction;
            SpreadOffset offset = CombatMath.SampleDisc(spreadDegrees, Random.value, Random.value);
            Quaternion aim = Quaternion.LookRotation(direction, Vector3.up);
            return aim * (Quaternion.Euler(-offset.Y, offset.X, 0f) * Vector3.forward);
        }

        private Vector3 ComputeMuzzle(Vector3 origin, Vector3 direction)
        {
            if (_player && _player.PlayerCamera)
            {
                Transform cameraTransform = _player.PlayerCamera.transform;
                return origin + cameraTransform.forward * 0.7f + cameraTransform.right * 0.17f -
                       cameraTransform.up * 0.15f;
            }
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            right = right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
            return origin + direction * 0.8f + right * 0.17f - Vector3.up * 0.15f;
        }

        /// <summary>
        /// 贴掩体边缘时，第一人称相机在头部前方，很容易探过掩体侧边或顶沿，
        /// 而角色胸口仍在墙后。若胸口到相机这段被 World 掩体挡住，把射击起点退回胸口外侧，
        /// 后续射线就会撞上掩体而不是从掩体侧面穿出去。
        /// </summary>
        private Vector3 ResolvePlayerShotOrigin(Vector3 eyeOrigin)
        {
            if (!_player)
                return eyeOrigin;
            Vector3 chest = _player.transform.position + Vector3.up * Mathf.Min(_player.BodyHeight * 0.64f, 1.15f);
            Vector3 toEye = eyeOrigin - chest;
            float length = toEye.magnitude;
            if (length > 0.05f && Physics.Raycast(chest, toEye / length, out RaycastHit block, length + 0.15f,
                    Layers.GroundMask, QueryTriggerInteraction.Ignore))
                return block.point - (toEye / length) * 0.08f;
            // 侧移也校验一次：横向探出掩体侧棱时，胸口到枪口横向连线被墙挡住同样收回墙后。
            Vector3 muzzle = ComputeMuzzle(eyeOrigin, _player.AimRotation * Vector3.forward);
            Vector3 toMuzzle = muzzle - chest;
            if (toMuzzle.magnitude > 0.05f && Physics.Raycast(chest, toMuzzle.normalized, out RaycastHit muzzleBlock,
                    toMuzzle.magnitude + 0.10f, Layers.GroundMask, QueryTriggerInteraction.Ignore))
                return chest + toMuzzle.normalized * Mathf.Max(0f, muzzleBlock.distance - 0.10f);
            return eyeOrigin;
        }

        public void TickViewModel(float deltaTime, bool sprintHeld)
        {
            if (!_viewModel)
                return;
            float speedNormalized = _player ? Mathf.Clamp01(_player.HorizontalSpeed / GameRules.WalkSpeed) : 0f;
            _viewModel.Tick(deltaTime, IsAiming, _reloading, _reloadRemaining, _reloadDuration, sprintHeld,
                speedNormalized, _currentIndex);
        }

        public void DiagnosticSetAiming(bool aiming)
        {
            IsAiming = aiming;
        }

        public void RefillReserve()
        {
            if (_weapons == null)
                return;
            for (int i = 0; i < _weapons.Length; i++)
                _weapons[i].Reserve = _weapons[i].Spec.ReserveAmmo;
        }

        public void AddReserveFraction(float fraction)
        {
            if (_weapons == null || fraction <= 0f)
                return;
            for (int i = 0; i < _weapons.Length; i++)
            {
                int capacity = _weapons[i].Spec.ReserveAmmo * 2;
                int amount = Mathf.CeilToInt(_weapons[i].Spec.ReserveAmmo * fraction);
                _weapons[i].Reserve = Mathf.Min(capacity, _weapons[i].Reserve + amount);
            }
        }

        public void GrantStartingReserveBonus(float fraction)
        {
            if (_weapons == null || fraction <= 0f)
                return;
            for (int i = 0; i < _weapons.Length; i++)
            {
                int bonus = Mathf.RoundToInt(_weapons[i].Spec.ReserveAmmo * fraction);
                _weapons[i].Reserve = Mathf.Min(_weapons[i].Spec.ReserveAmmo * 2, _weapons[i].Reserve + bonus);
            }
        }

        public void ResetForCleanup()
        {
            CancelReload();
            IsAiming = false;
            _recoilPitch = 0f;
            _recoilYaw = 0f;
            _timeSinceShot = 10f;
            _sprayIndex = 0;
            _recoilPatternIndex = 0;
            _reloadDuration = 0f;
            _shotClock = 0d;
            _nextSemiShotAt = 0d;
            _serverNextShotAt = 0f;
            _lastReloadRequestAt = -10f;
            _lastSpreadDegrees = 0f;
            if (_viewModel)
                _viewModel.ResetView();
            if (_weapons != null)
                for (int i = 0; i < _weapons.Length; i++)
                    _weapons[i].Scheduler.Reset();
        }
    }
}
