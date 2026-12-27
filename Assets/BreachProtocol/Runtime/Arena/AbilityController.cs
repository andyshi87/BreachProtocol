using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    public sealed class AbilityController : MonoBehaviour
    {
        public const float InitialUltimateCharge = 30f;
        private static readonly Collider[] OverlapBuffer = new Collider[64];
        private readonly HashSet<EnemyController> _uniqueEnemies = new HashSet<EnemyController>();
        private PlayerController _player;
        private ArenaController _arena;
        private HeroSpec _hero;
        private WeaponSpec[] _weaponSpecs;
        private readonly AbilityClock _clock = new AbilityClock();
        private float _ultimateRemaining;

        public AbilitySpec QAbility => _hero != null ? _hero.Q : null;
        public AbilitySpec EAbility => _hero != null ? _hero.E : null;
        public AbilitySpec XAbility => _hero != null ? _hero.X : null;
        public float QCooldownRemaining => _clock.Q.Remaining;
        public float QCooldownDuration => _clock.Q.Duration;
        public float ECooldownRemaining => _clock.E.Remaining;
        public float ECooldownDuration => _clock.E.Duration;
        public float UltimateCharge => _clock.UltimateCharge;
        public bool UltimateActive => _clock.UltimateActive;
        public float UltimateRemaining => _ultimateRemaining;

        public void Initialize(PlayerController player, ArenaController arena, HeroSpec hero, WeaponSpec[] weaponSpecs)
        {
            _player = player;
            _arena = arena;
            _hero = hero;
            _weaponSpecs = weaponSpecs;
            _clock.Reset();
            _clock.SetUltimateCharge(InitialUltimateCharge);
        }

        public void Tick(float deltaTime, BreachInput input)
        {
            if (_hero == null || !_player.IsAlive || deltaTime <= 0f)
                return;

            if (_player.IsClientPrediction)
            {
                TickClientRequests(input);
                return;
            }

            _clock.Tick(deltaTime, _player.QCooldownRecoveryMultiplier, 1f, true);
            if (_clock.UltimateActive)
            {
                _ultimateRemaining -= deltaTime;
                if (_ultimateRemaining <= 0f)
                {
                    _ultimateRemaining = 0f;
                    _clock.EndUltimate();
                    _arena.ShowToast(_hero.X.DisplayName + "结束");
                }
            }

            if (input.UltimatePressedThisFrame)
                TryActivateUltimate();
            if (input.AbilityQPressedThisFrame)
                TryActivateQ();
            if (input.AbilityEPressedThisFrame)
                TryActivateE();
        }

        private void TickClientRequests(BreachInput input)
        {
            if (_arena == null || _arena.Game == null || _arena.Game.Lan == null || !_arena.Game.Lan.IsClient)
                return;
            if (input.UltimatePressedThisFrame)
                RequestClientAbility(2);
            if (input.AbilityQPressedThisFrame)
                RequestClientAbility(0);
            if (input.AbilityEPressedThisFrame)
                RequestClientAbility(1);
        }

        private void RequestClientAbility(byte slot)
        {
            Vector3 dashDirection = slot == 1
                ? _player.DashIntent
                : Vector3.zero;
            _arena.Game.Lan.RequestAbility(slot, dashDirection);
        }

        /// <summary>主机端客户端代理的计时入口，不读取本地输入。</summary>
        public void TickProxy(float deltaTime)
        {
            if (_hero == null || !_player.IsAlive || deltaTime <= 0f)
                return;
            _clock.Tick(deltaTime, _player.QCooldownRecoveryMultiplier, 1f, true);
            if (_clock.UltimateActive)
            {
                _ultimateRemaining -= deltaTime;
                if (_ultimateRemaining <= 0f)
                {
                    _ultimateRemaining = 0f;
                    _clock.EndUltimate();
                    if (!_player.IsProxy && _arena)
                        _arena.ShowToast(_hero.X.DisplayName + "结束");
                }
            }
        }

        /// <summary>主机校验客户端技能请求后，在代理身上走同一套冷却与生效逻辑。</summary>
        public bool TryActivateFromNetwork(byte slot, Vector3 dashDirection)
        {
            if (_hero == null || _player == null || !_player.IsAlive)
                return false;
            _player.SetNetworkDashIntent(dashDirection);
            switch (slot)
            {
                case 0:
                    return TryActivateQ();
                case 1:
                    return TryActivateE();
                case 2:
                    return TryActivateUltimate();
                default:
                    return false;
            }
        }

        /// <summary>客户端用主机快照覆盖冷却与充能，避免本地预测与权威值长期漂移。</summary>
        public void ApplySnapshot(in LanAbilitySnapshot snapshot)
        {
            _clock.Q.SetRemaining(snapshot.QRemaining, snapshot.QDuration);
            _clock.E.SetRemaining(snapshot.ERemaining, snapshot.EDuration);
            if (snapshot.UltimateActive)
            {
                _clock.ForceUltimateActive();
                _ultimateRemaining = Mathf.Max(0f, snapshot.UltimateRemaining);
            }
            else
            {
                if (_clock.UltimateActive)
                    _clock.EndUltimate();
                _clock.SetUltimateCharge(snapshot.UltimateCharge);
                _ultimateRemaining = 0f;
            }
        }

        public bool TryActivateQ()
        {
            return TryUseNormalAbility(_hero != null ? _hero.Q : null, true);
        }

        public bool TryActivateE()
        {
            return TryUseNormalAbility(_hero != null ? _hero.E : null, false);
        }

        private bool TryUseNormalAbility(AbilitySpec ability, bool isQ)
        {
            if (ability == null || _hero == null || !_player.IsAlive)
                return false;
            CooldownTimer timer = isQ ? _clock.Q : _clock.E;
            if (!timer.Ready)
            {
                string key = isQ ? "Q" : "E";
                _arena.ShowToast(key + " 冷却中  " + timer.Remaining.ToString("0.0") + " 秒");
                return false;
            }
            if (!ExecuteAbility(ability, false))
                return false;
            timer.Start(ability.Cooldown);
            if (ability.Kind != AbilityKind.GroundSlam && ability.Kind != AbilityKind.PulseScan)
                _arena.ShowToast((isQ ? "Q" : "E") + "「" + ability.DisplayName + "」已释放");
            _arena.Game.Audio.Play(Sfx.Ability, 0.8f);
            return true;
        }

        public bool TryActivateUltimate()
        {
            if (!_clock.TryUseUltimate())
            {
                _arena.ShowToast(_clock.UltimateActive
                    ? "终极技能正在持续"
                    : "终极充能 " + Mathf.FloorToInt(_clock.UltimateCharge) + "% · 伤害、击杀与存活可充能");
                return false;
            }
            _ultimateRemaining = _hero.X.Duration * _player.UltimateDurationMultiplier;
            ExecuteAbility(_hero.X, true);
            _arena.ShowToast("X「" + _hero.X.DisplayName + "」启动");
            _arena.Game.Audio.Play(Sfx.Ability, 1f, 0.8f);
            return true;
        }

        private bool ExecuteAbility(AbilitySpec ability, bool ultimate)
        {
            switch (ability.Kind)
            {
                case AbilityKind.FlameGrenade:
                case AbilityKind.ShockGrenade:
                {
                    Vector3 direction = _player.AimRotation * Vector3.forward;
                    Vector3 right = _player.AimRotation * Vector3.right;
                    Vector3 origin = _player.AimOrigin + direction * 0.65f + right * 0.22f - Vector3.up * 0.12f;
                    ProjectileKind kind = ability.Kind == AbilityKind.FlameGrenade
                        ? ProjectileKind.FlameGrenade
                        : ProjectileKind.ShockGrenade;
                    Projectile.Create(_arena, _player, kind, origin, direction, ability);
                    return true;
                }
                case AbilityKind.TacticalDash:
                {
                    Vector3 direction = _player.IsProxy
                        ? _player.DashIntent
                        : new Vector3(_player.LastMoveWorld.x, 0f, _player.LastMoveWorld.z);
                    if (direction.sqrMagnitude < 0.01f)
                        direction = _player.transform.forward;
                    _player.BeginDash(direction, ability.Duration, ability.Amount);
                    _arena.SpawnExplosionEffect(_player.transform.position, 1.6f, new Color(1f, 0.35f, 0.12f, 0.45f));
                    return true;
                }
                case AbilityKind.Overload:
                case AbilityKind.HuntVision:
                case AbilityKind.FortressForm:
                case AbilityKind.RegenPulse:
                case AbilityKind.LifeOverload:
                    _player.ActivateStatuses(ability.Kind, ability);
                    if (ability.Kind == AbilityKind.HuntVision)
                        MarkNearby(ability.Radius, ability.Duration, true);
                    if (ability.Kind == AbilityKind.FortressForm)
                        _arena.SpawnExplosionEffect(_player.transform.position, 3f, new Color(0.34f, 0.56f, 1f, 0.42f));
                    if (ability.Kind == AbilityKind.LifeOverload)
                        _arena.SpawnExplosionEffect(_player.transform.position, 6f, new Color(0.20f, 1f, 0.58f, 0.40f));
                    return true;
                case AbilityKind.PulseScan:
                {
                    int count = MarkNearby(ability.Radius, ability.Duration, false);
                    _arena.SpawnExplosionEffect(_player.transform.position, ability.Radius, new Color(0.14f, 0.82f, 1f, 0.22f));
                    _arena.ShowToast("脉冲扫描标记 " + count + " 名敌人");
                    return true;
                }
                case AbilityKind.DeployShield:
                {
                    if (!TryFindGround(ability.PlacementDistance, out Vector3 point))
                    {
                        _arena.ShowToast("前方 " + ability.PlacementDistance.ToString("0.0") + "m 没有合法地面");
                        return false;
                    }
                    Vector3 forward = _player.transform.forward;
                    Vector3 center = point + Vector3.up * (ability.SecondaryAmount * 0.5f + 0.08f);
                    EnergyWall.Create(_arena, Team.PlayerTeam, center, Quaternion.LookRotation(forward, Vector3.up),
                        ability.Amount, ability.SecondaryAmount, ability.Duration, ability.ShieldDurability);
                    _arena.SpawnExplosionEffect(point, 2.2f, new Color(0.26f, 0.72f, 1f, 0.45f));
                    return true;
                }
                case AbilityKind.GroundSlam:
                    return GroundSlam(ability);
                case AbilityKind.HealingBeacon:
                {
                    float[] distances = { 4f, 3f, 2f, 5f, 6f };
                    Vector3 point = default;
                    bool found = false;
                    for (int i = 0; i < distances.Length && !found; i++)
                        found = TryFindGround(distances[i], out point);
                    if (!found)
                    {
                        _arena.ShowToast("前方 2 到 6m 没有合法地面");
                        return false;
                    }
                    _arena.ExpireBeacon(Team.PlayerTeam);
                    HealBeacon.Create(_arena, Team.PlayerTeam, point + Vector3.up * 0.04f, ability.Duration,
                        ability.Radius, ability.Amount);
                    _arena.SpawnExplosionEffect(point, ability.Radius, new Color(0.20f, 1f, 0.58f, 0.35f));
                    return true;
                }
                default:
                    return false;
            }
        }

        private int MarkNearby(float radius, float duration, bool revealed)
        {
            int count = 0;
            float radiusSquared = radius * radius;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive)
                    continue;
                if ((enemy.transform.position - _player.transform.position).sqrMagnitude > radiusSquared)
                    continue;
                if (revealed)
                    enemy.SetRevealed(duration);
                else
                    enemy.SetMarked(duration);
                count++;
            }
            return count;
        }

        private bool GroundSlam(AbilitySpec ability)
        {
            _uniqueEnemies.Clear();
            int affected = 0;
            int count = Physics.OverlapSphereNonAlloc(_player.transform.position, ability.Radius, OverlapBuffer,
                Layers.EnemyMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider col = OverlapBuffer[i];
                HitZone zone = col ? col.GetComponent<HitZone>() : null;
                EnemyController enemy = zone ? zone.Owner : col ? col.GetComponentInParent<EnemyController>() : null;
                if (!enemy || !enemy.IsAlive || !_uniqueEnemies.Add(enemy))
                    continue;
                if (Mathf.Abs(enemy.transform.position.y - _player.transform.position.y) > ability.MaximumHeightDifference)
                    continue;
                Vector3 direction = (enemy.transform.position - _player.transform.position).normalized;
                DamageInfo info = new DamageInfo
                {
                    SourceTeam = Team.PlayerTeam,
                    PlayerSource = _player,
                    Amount = ability.Amount,
                    Point = enemy.AimTransform.position,
                    Direction = direction,
                    HitZone = HitZoneType.Torso,
                    SourceName = ability.DisplayName,
                    FromAbility = true
                };
                float applied = DamageSystem.Apply(enemy, in info);
                if (applied > 0f)
                    affected++;
                if (enemy.IsAlive)
                    enemy.ApplySlow(ability.SlowFraction, ability.SecondaryDuration, ability.DisplayName);
            }
            _arena.SpawnGroundSlamEffect(_player.transform.position, ability.Radius,
                new Color(0.62f, 0.62f, 1f, 0.72f));
            _arena.ShowToast(affected > 0
                ? "震地重踏命中 " + affected + " 名敌人"
                : "震地重踏范围内没有敌人");
            return true;
        }

        private bool TryFindGround(float distance, out Vector3 point)
        {
            Vector3 basePosition = _player.transform.position + _player.transform.forward * distance;
            Vector3 origin = basePosition + Vector3.up * 3.0f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 7f, Layers.GroundMask,
                    QueryTriggerInteraction.Ignore) && hit.normal.y >= 0.72f)
            {
                if (Mathf.Abs(hit.point.y - _player.transform.position.y) > 2.2f)
                {
                    point = default;
                    return false;
                }
                if (Physics.CheckSphere(hit.point + Vector3.up * 0.45f, 0.28f, Layers.GroundMask,
                        QueryTriggerInteraction.Ignore))
                {
                    point = default;
                    return false;
                }
                if (!NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, 0.35f, NavMesh.AllAreas) ||
                    Mathf.Abs(navHit.position.y - hit.point.y) > 0.25f)
                {
                    point = default;
                    return false;
                }
                point = hit.point;
                return true;
            }
            point = default;
            return false;
        }

        public void OnDealtDamage(float applied)
        {
            float multiplier = _player ? _player.UltimateChargeMultiplier : 1f;
            _clock.AddEffectiveDamage(applied * multiplier);
        }

        public void OnKill()
        {
            _clock.AddKill();
            if (_player && !_clock.UltimateActive && _player.UltimateChargeMultiplier > 1f)
            {
                float bonus = AbilityClock.ChargePerKill * (_player.UltimateChargeMultiplier - 1f);
                _clock.SetUltimateCharge(_clock.UltimateCharge + bonus);
            }
        }

        public void GrantUltimateCharge(float amount)
        {
            if (amount <= 0f || _clock.UltimateActive)
                return;
            _clock.SetUltimateCharge(_clock.UltimateCharge + amount);
        }

        public void ReduceCooldowns(float seconds)
        {
            _clock.Q.Reduce(seconds);
            _clock.E.Reduce(seconds);
        }

        public void ResetUltimateFlag()
        {
            _ultimateRemaining = 0f;
            _clock.EndUltimate();
        }

        public void ResetForCleanup()
        {
            _ultimateRemaining = 0f;
            _clock.Reset();
        }
    }
}
