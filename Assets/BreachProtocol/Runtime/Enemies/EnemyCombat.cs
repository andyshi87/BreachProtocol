using BreachProtocol.Core;
using UnityEngine;

namespace BreachProtocol
{
    public sealed class EnemyCombat : MonoBehaviour
    {
        private EnemyController _owner;
        private EnemySpec _spec;
        private AiDifficultyProfile _profile;
        private EnemyPerception _perception;
        private EnemyBrain _brain;
        private ArenaController _arena;
        private PlayerController _player;
        private PlayerController _activeTarget;
        private float _reactionRemaining;
        private bool _reacting;
        private float _attackCooldown;
        private float _windupRemaining;
        private bool _windingUp;
        private float _burstSpacingRemaining;
        private int _shotsRemaining;
        private bool _burstActive;
        private bool _firstBurstDone;
        private Transform _muzzle;
        private bool _phaseTwo;
        private bool _specialWindingUp;
        private float _specialWindupRemaining;
        private float _specialCooldown;
        private float _specialShotSpacing;
        private int _specialShotsRemaining;
        private int _specialAttackCount;
        private int _specialCursor;
        private string _activeSpecialName = string.Empty;
        private bool _escortsSummoned;
        private int _meleeSwingCount;
        private int _lastMeleeHits;
        private float _highGroundExposure;
        private bool _highGroundStrikeWindingUp;
        private float _highGroundStrikeRemaining;
        private float _highGroundStrikeCooldown;
        private Vector3 _highGroundStrikePoint;
        private int _highGroundStrikeCount;
        private GameObject _highGroundStrikeWarning;
        private LineRenderer _highGroundStrikeOuterRing;
        private LineRenderer _highGroundStrikeInnerRing;

        public bool IsWindingUp => _windingUp;
        public int MeleeSwingCount => _meleeSwingCount;
        public int LastMeleeHits => _lastMeleeHits;
        public bool IsBurstActive => _burstActive;
        public bool IsPhaseTwo => _phaseTwo;
        public bool IsSpecialWindingUp => _specialWindingUp;
        public int SpecialAttackCount => _specialAttackCount;
        public string ActiveSpecialName => _activeSpecialName;
        public bool IsHighGroundStrikeWindingUp => _highGroundStrikeWindingUp;
        public float HighGroundStrikeRemaining => _highGroundStrikeRemaining;
        public float HighGroundStrikeCooldown => _highGroundStrikeCooldown;
        public Vector3 HighGroundStrikePoint => _highGroundStrikePoint;
        public int HighGroundStrikeCount => _highGroundStrikeCount;
        public bool HasHighGroundStrikeWarning => _highGroundStrikeWarning != null;

        public void Initialize(EnemyController owner, EnemySpec spec, EnemyPerception perception, EnemyBrain brain,
            ArenaController arena, PlayerController player, Transform muzzle, AiDifficultyProfile profile)
        {
            _owner = owner;
            _spec = spec;
            _perception = perception;
            _brain = brain;
            _arena = arena;
            _player = player;
            _muzzle = muzzle;
            _profile = profile ?? AiTactics.ProfileFor(1f);
            _specialCooldown = spec != null && (spec.IsStormMarshal || spec.IsEclipseWarden) ? 5.2f : float.MaxValue;
        }

        public void Tick(float deltaTime)
        {
            PlayerController target = _perception != null ? _perception.Target : _player;
            if (target != _activeTarget)
            {
                CancelCurrentAction(false);
                _activeTarget = target;
                _reacting = false;
                _attackCooldown = 0f;
                _firstBurstDone = false;
                _highGroundExposure = 0f;
            }
            if (!_owner.IsAlive || _brain.State == EnemyState.Dead || _brain.State == EnemyState.Controlled)
            {
                CancelCurrentAction(false);
                CancelHighGroundStrike(false);
                _reacting = false;
                return;
            }

            if (_spec.IsBoss && !_phaseTwo && AiTactics.IsBossPhaseTwo(_owner.HealthNormalized))
            {
                _phaseTwo = true;
                _arena.ShowToast(_spec.IsEclipseWarden
                    ? "星蚀典狱长进入二阶段：交叠轨道炮与旋转环弹幕已启动"
                    : _spec.IsStormMarshal
                        ? "天穹执政官进入二阶段：轨道炮扇面与环形弹幕已启动"
                        : "首领进入二阶段：连射增强，注意换位");
                if (_muzzle)
                    _arena.Game.Audio.PlayAt(Sfx.Warning, _muzzle.position, 0.85f, 0.86f);
                if ((_spec.IsStormMarshal || _spec.IsEclipseWarden) && !_escortsSummoned)
                    SummonEscorts();
            }

            _highGroundStrikeCooldown = Mathf.Max(0f, _highGroundStrikeCooldown - deltaTime);
            if (_highGroundStrikeWindingUp)
            {
                AdvanceHighGroundStrike(deltaTime);
                return;
            }

            if (!target || !target.IsAlive)
            {
                CancelCurrentAction(false);
                _reacting = false;
                _highGroundExposure = 0f;
                return;
            }

            _attackCooldown = Mathf.Max(0f, _attackCooldown - deltaTime);
            _specialCooldown = Mathf.Max(0f, _specialCooldown - deltaTime);
            if (!_perception.Visible)
            {
                CancelCurrentAction(false);
                _reacting = false;
                _highGroundExposure = 0f;
                return;
            }

            UpdateHighGroundExposure(deltaTime, target);
            if (_highGroundStrikeWindingUp)
                return;

            if (_specialWindingUp)
            {
                _specialWindupRemaining -= deltaTime;
                if (_specialWindupRemaining <= 0f)
                {
                    _specialWindingUp = false;
                    _owner.SetTelegraph(false);
                    FireSpecialImmediate();
                }
                return;
            }

            if (_specialShotsRemaining > 0)
            {
                _specialShotSpacing -= deltaTime;
                while (_specialShotSpacing <= 0f && _specialShotsRemaining > 0)
                {
                    if (_activeSpecialName == "eclipse_ring")
                        FireEclipseRing();
                    else
                        FireRadialRing();
                    _specialShotsRemaining--;
                    _specialShotSpacing += 0.16f;
                }
                if (_specialShotsRemaining <= 0)
                {
                    _activeSpecialName = string.Empty;
                    _specialCooldown = _phaseTwo ? 6.2f : 7.4f;
                    _attackCooldown = Mathf.Max(_attackCooldown, 0.85f);
                }
                return;
            }

            if (!_reacting && _attackCooldown <= 0f && !_burstActive && !_windingUp)
            {
                if ((_spec.IsStormMarshal || _spec.IsEclipseWarden) && _specialCooldown <= 0f)
                    BeginSpecialAttack();
                else
                {
                    _reacting = true;
                    _reactionRemaining = RollReaction();
                }
            }

            if (_reacting)
            {
                _reactionRemaining -= deltaTime;
                if (_reactionRemaining > 0f)
                    return;
                _reacting = false;
            }

            if (_windingUp)
            {
                _windupRemaining -= deltaTime;
                if (_windupRemaining <= 0f)
                {
                    _windingUp = false;
                    _owner.SetTelegraph(false);
                    if (_spec.IsMelee)
                    {
                        PerformMeleeAttack();
                        _attackCooldown = _spec.BurstInterval;
                        _reacting = true;
                        _reactionRemaining = RollReaction();
                        return;
                    }
                    BeginBurst();
                }
                return;
            }

            if (_burstActive)
            {
                _burstSpacingRemaining -= deltaTime;
                while (_burstSpacingRemaining <= 0f && _shotsRemaining > 0)
                {
                    FireOneRound();
                    _shotsRemaining--;
                    _burstSpacingRemaining += _spec.BurstSpacing * (_phaseTwo ? 0.88f : 1f);
                }
                if (_shotsRemaining <= 0)
                {
                    _burstActive = false;
                    _firstBurstDone = true;
                    _attackCooldown = _spec.BurstInterval;
                    _reacting = true;
                    _reactionRemaining = RollReaction();
                }
                return;
            }

            if (_attackCooldown <= 0f)
                BeginAttack();
        }

        private void UpdateHighGroundExposure(float deltaTime, PlayerController target)
        {
            if (_spec == null || !BossCounterplayRules.SupportsHighGroundStrike(_spec.BossPattern) ||
                _highGroundStrikeCooldown > 0f)
            {
                _highGroundExposure = 0f;
                return;
            }

            Vector3 targetPosition = target.transform.position;
            Vector3 ownerPosition = _owner.transform.position;
            Vector3 offset = targetPosition - ownerPosition;
            if (!BossCounterplayRules.IsHighGroundTarget(targetPosition.y, ownerPosition.y) ||
                !BossCounterplayRules.IsWithinTriggerRange(offset.x, offset.z))
            {
                _highGroundExposure = 0f;
                return;
            }

            _highGroundExposure += Mathf.Max(0f, deltaTime);
            if (_highGroundExposure + 0.0001f < BossCounterplayRules.ExposureSeconds)
                return;

            BeginHighGroundStrike(targetPosition);
        }

        private void BeginHighGroundStrike(Vector3 targetPosition)
        {
            _highGroundExposure = 0f;
            CancelCurrentAction(false);
            _highGroundStrikePoint = ResolveHighGroundStrikePoint(targetPosition);
            _highGroundStrikeWindingUp = true;
            _highGroundStrikeRemaining = BossCounterplayRules.WindupSeconds;
            _highGroundStrikeCount++;
            _owner.SetTelegraph(true);
            CreateHighGroundStrikeWarning(_highGroundStrikePoint);
            _arena.ShowToast("预警：" + _spec.DisplayName + "点名高台，立即离开落点范围或打断蓄力");
            Vector3 warningPosition = _muzzle
                ? _muzzle.position
                : _owner.transform.position + Vector3.up * 1.4f;
            _arena.Game.Audio.PlayAt(Sfx.Warning, warningPosition, 0.95f, 0.68f);
        }

        private Vector3 ResolveHighGroundStrikePoint(Vector3 targetPosition)
        {
            Vector3 rayOrigin = targetPosition + Vector3.up * 0.75f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 2.4f, Layers.GroundMask,
                    QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(targetPosition.x, Mathf.Max(0f, targetPosition.y), targetPosition.z);
        }

        private void AdvanceHighGroundStrike(float deltaTime)
        {
            _highGroundStrikeRemaining = Mathf.Max(0f, _highGroundStrikeRemaining - Mathf.Max(0f, deltaTime));
            UpdateHighGroundStrikeWarning();
            if (_highGroundStrikeRemaining > 0f)
                return;

            Vector3 impactPoint = _highGroundStrikePoint;
            _highGroundStrikeWindingUp = false;
            _owner.SetTelegraph(false);
            ClearHighGroundStrikeWarning();
            ResolveHighGroundStrike(impactPoint);
            _highGroundStrikeCooldown = Mathf.Max(_highGroundStrikeCooldown,
                BossCounterplayRules.CooldownSeconds);
            _attackCooldown = Mathf.Max(_attackCooldown, 0.6f);
            _reacting = true;
            _reactionRemaining = RollReaction();
        }

        private void ResolveHighGroundStrike(Vector3 point)
        {
            _owner.NotifyAttackReveal(0.7f);
            float damage = BossCounterplayRules.StrikeDamage(_spec.DamagePerShot);
            for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
            {
                PlayerController player = RuntimeRegistry.Players[i];
                if (!player || !player.IsAlive)
                    continue;
                Vector3 offset = player.transform.position - point;
                if (!BossCounterplayRules.IsInsideBlast(offset.x, offset.y, offset.z))
                    continue;
                DamageInfo info = new DamageInfo
                {
                    SourceTeam = Team.EnemyTeam,
                    Amount = damage,
                    Point = point + Vector3.up * 0.06f,
                    Direction = Vector3.down,
                    HitZone = HitZoneType.Torso,
                    SourceName = _spec.DisplayName + "高台点名",
                    FromAbility = true
                };
                DamageSystem.Apply(player, in info);
            }

            if (!_arena || !_arena.DynamicRoot)
                return;
            Color color = HighGroundStrikeColor();
            _arena.SpawnGroundSlamEffect(point, BossCounterplayRules.BlastRadius, color);
            _arena.Game.Audio.PlayAt(Sfx.EnemyShot, point + Vector3.up * 0.12f, 0.96f, 0.48f);
        }

        private Color HighGroundStrikeColor()
        {
            return _spec.IsEclipseWarden
                ? new Color(0.72f, 0.38f, 1f, 0.96f)
                : new Color(1f, 0.46f, 0.16f, 0.96f);
        }

        private void CreateHighGroundStrikeWarning(Vector3 point)
        {
            ClearHighGroundStrikeWarning();
            if (!_arena || !_arena.DynamicRoot)
                return;

            _highGroundStrikeWarning = new GameObject("首领高台点名预警");
            _highGroundStrikeWarning.transform.SetParent(_arena.DynamicRoot, false);
            _highGroundStrikeWarning.transform.position = point + Vector3.up * 0.08f;
            Color color = HighGroundStrikeColor();
            _highGroundStrikeOuterRing = CreateHighGroundStrikeRing(_highGroundStrikeWarning.transform,
                "外圈", BossCounterplayRules.BlastRadius, color, 0.15f);
            _highGroundStrikeInnerRing = CreateHighGroundStrikeRing(_highGroundStrikeWarning.transform,
                "收缩圈", BossCounterplayRules.BlastRadius * 0.92f,
                new Color(1f, 1f, 1f, 0.88f), 0.22f);
        }

        private static LineRenderer CreateHighGroundStrikeRing(Transform parent, string name, float radius,
            Color color, float width)
        {
            GameObject ringObject = new GameObject(name);
            ringObject.transform.SetParent(parent, false);
            LineRenderer line = ringObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 48;
            line.widthMultiplier = width;
            line.startColor = color;
            line.endColor = color;
            line.sharedMaterial = WorldFactory.Unlit();
            line.receiveShadows = false;
            line.numCornerVertices = 2;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = (i / (float)line.positionCount) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }
            return line;
        }

        private void UpdateHighGroundStrikeWarning()
        {
            if (!_highGroundStrikeInnerRing)
                return;
            float progress = 1f - Mathf.Clamp01(_highGroundStrikeRemaining /
                                                  BossCounterplayRules.WindupSeconds);
            float scale = Mathf.Lerp(1f, 0.24f, progress);
            _highGroundStrikeInnerRing.transform.localScale = new Vector3(scale, 1f, scale);
        }

        private void ClearHighGroundStrikeWarning()
        {
            if (_highGroundStrikeWarning)
                Destroy(_highGroundStrikeWarning);
            _highGroundStrikeWarning = null;
            _highGroundStrikeOuterRing = null;
            _highGroundStrikeInnerRing = null;
        }

        private void BeginAttack()
        {
            if (_spec.WindupDuration > 0f)
            {
                _windingUp = true;
                _windupRemaining = _spec.WindupDuration;
                _owner.SetTelegraph(true);
                _arena.ShowToast(_spec.IsBoss
                    ? "预警：首领武器正在蓄力"
                    : _spec.IsMelee
                        ? "预警：" + _spec.DisplayName + " 挥斩蓄力，快撤出元素圈"
                        : "预警：重装兵正在蓄力");
                Vector3 warningPosition = _muzzle
                    ? _muzzle.position
                    : _owner.transform.position + Vector3.up * 1.2f;
                float pitch = _spec.Kind == EnemyKind.FrostBruiser ? 0.66f :
                    _spec.Kind == EnemyKind.ShockStalker ? 1.22f : 0.96f;
                _arena.Game.Audio.PlayAt(Sfx.Warning, warningPosition, 0.75f, _spec.IsMelee ? pitch : 1f);
            }
            else
            {
                if (_spec.IsMelee)
                    PerformMeleeAttack();
                else
                    BeginBurst();
                if (_spec.IsMelee)
                {
                    _attackCooldown = _spec.BurstInterval;
                    _reacting = true;
                    _reactionRemaining = RollReaction();
                }
            }
        }

        private void PerformMeleeAttack()
        {
            if (!_owner || !_owner.IsAlive || _arena == null || _arena.DynamicRoot == null)
                return;
            PlayerController primaryTarget = _perception != null && _perception.Target != null
                ? _perception.Target
                : _player;
            Vector3 origin = _owner.transform.position;
            if (primaryTarget)
            {
                Vector3 look = primaryTarget.transform.position - origin;
                look.y = 0f;
                if (look.sqrMagnitude > 0.04f)
                    _owner.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            }

            Vector3 forward = Vector3.ProjectOnPlane(_owner.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.forward;

            // 向前安全突进：不穿墙、不越出可玩区域，扑空时自然停在半路。
            if (_spec.LungeSpeed > 0f && _spec.LungeDuration > 0f)
            {
                float requestedStep = _spec.LungeSpeed * _spec.LungeDuration;
                float travel = requestedStep;
                if (primaryTarget)
                {
                    Vector3 toTarget = Vector3.ProjectOnPlane(primaryTarget.transform.position - origin, Vector3.up);
                    travel = Mathf.Min(travel, Mathf.Max(0f, toTarget.magnitude - 1.25f));
                }
                if (travel > 0.05f && _owner.Locomotion &&
                    _owner.Locomotion.TryLunge(forward, travel, out Vector3 landed))
                    origin = landed;
            }

            float range = Mathf.Max(1.5f, _spec.MeleeRange);
            float halfAngle = _spec.MeleeHalfAngle > 5f ? _spec.MeleeHalfAngle : 62f;
            Vector3 eye = origin + Vector3.up * 1.15f;
            int hitCount = 0;
            bool wallHitApplied = false;

            // 先结算能量墙：能量墙挡在正前方时，近战劈墙，不会隔盾伤人。
            if (Physics.Raycast(eye, forward, out RaycastHit wallRay, range + 0.4f,
                    1 << Layers.EnergyWall, QueryTriggerInteraction.Collide))
            {
                EnergyWall energyWall = wallRay.collider.GetComponentInParent<EnergyWall>();
                if (energyWall && energyWall.Team == Team.PlayerTeam)
                {
                    DamageInfo wallInfo = new DamageInfo
                    {
                        SourceTeam = Team.EnemyTeam,
                        Amount = _spec.DamagePerShot,
                        Point = wallRay.point,
                        Direction = forward,
                        SourceName = _spec.DisplayName
                    };
                    DamageSystem.Apply(energyWall, in wallInfo);
                    wallHitApplied = true;
                }
            }

            if (!wallHitApplied)
            {
                for (int i = 0; i < RuntimeRegistry.Players.Count; i++)
                {
                    PlayerController targetPlayer = RuntimeRegistry.Players[i];
                    if (!targetPlayer || !targetPlayer.IsAlive)
                        continue;
                    Vector3 playerPos = targetPlayer.transform.position;
                    if (Mathf.Abs(playerPos.y - origin.y) > 2.2f)
                        continue;
                    if (!ElementStatusRules.IsInsideMeleeFan(origin.x, origin.z, forward.x, forward.z,
                            playerPos.x, playerPos.z, range, halfAngle, out _))
                        continue;
                    Vector3 chest = targetPlayer.TargetPoint;
                    Vector3 toChest = chest - eye;
                    float rayDistance = toChest.magnitude;
                    if (rayDistance > 0.05f && Physics.Raycast(eye, toChest.normalized, rayDistance - 0.15f,
                            Layers.GroundMask | (1 << Layers.EnergyWall), QueryTriggerInteraction.Collide))
                        continue;

                    DamageInfo info = new DamageInfo
                    {
                        SourceTeam = Team.EnemyTeam,
                        Amount = _spec.DamagePerShot,
                        Point = chest,
                        Direction = forward,
                        HitZone = HitZoneType.Torso,
                        SourceName = _spec.DisplayName
                    };
                    float applied = DamageSystem.Apply(targetPlayer, in info);
                    if (applied > 0f)
                    {
                        hitCount++;
                        targetPlayer.ApplyElementStatus(_spec.Element, _spec.ElementDps,
                            _spec.ElementDuration, _spec.ElementSlowFraction);
                    }
                }
            }

            _meleeSwingCount++;
            _lastMeleeHits = hitCount;
            if (_owner)
                _owner.NotifyMeleeSwing();
            Color elementColor = ElementColor(_spec.Element);
            Vector3 effectCenter = origin + forward * (range * 0.55f);
            VisualEffects.SpawnRing(_arena.DynamicRoot, new Vector3(effectCenter.x, origin.y + 0.08f, effectCenter.z),
                range * 0.92f, elementColor, 0.45f);
            VisualEffects.SpawnBurst(_arena.DynamicRoot, origin + forward * 1.2f + Vector3.up * 1.1f,
                elementColor, _spec.Kind == EnemyKind.FrostBruiser ? 22 : 14, 5.5f, 0.14f, 0.45f, 0.4f);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 slashStart = origin + forward * (range * 0.82f) - right * (range * 0.58f) + Vector3.up * 1.35f;
            Vector3 slashMid = origin + forward * (range * 0.95f) + Vector3.up * 1.05f;
            Vector3 slashEnd = origin + forward * (range * 0.82f) + right * (range * 0.58f) + Vector3.up * 0.75f;
            VisualEffects.SpawnTracer(_arena.DynamicRoot, slashStart, slashMid, elementColor, 0.14f, 0.28f);
            VisualEffects.SpawnTracer(_arena.DynamicRoot, slashMid, slashEnd, elementColor, 0.14f, 0.28f);
            _arena.Game.Audio.PlayAt(Sfx.ShotgunShot, origin + Vector3.up * 1.1f, 0.42f,
                _spec.Kind == EnemyKind.FrostBruiser ? 0.56f : _spec.Kind == EnemyKind.ShockStalker ? 1.18f : 0.82f);
        }

        private static Color ElementColor(ElementEffectKind element)
        {
            switch (element)
            {
                case ElementEffectKind.Burn: return new Color(1f, 0.42f, 0.10f, 0.95f);
                case ElementEffectKind.Chill: return new Color(0.30f, 0.84f, 1f, 0.95f);
                case ElementEffectKind.Shock: return new Color(0.66f, 0.42f, 1f, 0.95f);
                default: return new Color(1f, 0.7f, 0.3f, 0.95f);
            }
        }

        private void BeginSpecialAttack()
        {
            if (_spec.IsEclipseWarden)
            {
                BeginEclipseSpecialAttack();
                return;
            }
            if (!_spec.IsStormMarshal)
                return;
            _specialAttackCount++;
            _specialCursor++;
            if (!_phaseTwo && _specialCursor % 2 == 0)
            {
                BeginSpecialWindup("rail_fan", 1.15f, "轨道炮扇面蓄力");
                return;
            }
            if (_phaseTwo && _specialCursor % 3 == 0)
            {
                SummonEscorts();
                _specialCooldown = 5.5f;
                _attackCooldown = Mathf.Max(_attackCooldown, 0.8f);
                return;
            }
            BeginSpecialWindup(_phaseTwo && _specialCursor % 2 == 0 ? "radial" : "rail_fan",
                _phaseTwo ? 1.35f : 1.15f,
                _phaseTwo ? "环形弹幕蓄力" : "轨道炮扇面蓄力");
        }

        private void BeginEclipseSpecialAttack()
        {
            _specialAttackCount++;
            _specialCursor++;
            if (_phaseTwo && _specialCursor % 4 == 0)
            {
                SummonEscorts();
                _specialCooldown = 5.8f;
                _attackCooldown = Mathf.Max(_attackCooldown, 0.8f);
                return;
            }
            bool ring = _specialCursor % 2 == 0;
            BeginSpecialWindup(ring ? "eclipse_ring" : "eclipse_cross",
                _phaseTwo ? 1.25f : 1.15f, ring ? "旋转环弹幕" : "交叠轨道炮");
        }

        private void BeginSpecialWindup(string type, float duration, string label)
        {
            _specialWindingUp = true;
            _activeSpecialName = type;
            _specialWindupRemaining = duration;
            _owner.SetTelegraph(true);
            _arena.ShowToast("预警：" + _spec.DisplayName + "正在发动「" + label + "」");
            Vector3 position = _muzzle ? _muzzle.position : _owner.transform.position + Vector3.up * 1.4f;
            _arena.Game.Audio.PlayAt(Sfx.Warning, position, 0.95f, 0.78f);
        }

        private void FireSpecialImmediate()
        {
            if (_activeSpecialName == "eclipse_ring")
            {
                _specialShotsRemaining = _phaseTwo ? 5 : 3;
                _specialShotSpacing = 0f;
                _arena.ShowToast(_spec.DisplayName + "：旋转环弹幕");
                return;
            }
            if (_activeSpecialName == "radial")
            {
                _specialShotsRemaining = 3;
                _specialShotSpacing = 0f;
                _arena.ShowToast(_spec.DisplayName + "：环形弹幕");
                return;
            }
            if (_activeSpecialName == "eclipse_cross")
            {
                FireEclipseCross();
                _activeSpecialName = string.Empty;
                _specialCooldown = _phaseTwo ? 5.8f : 7.2f;
                _attackCooldown = Mathf.Max(_attackCooldown, 0.75f);
                return;
            }
            FireRailFan();
            _activeSpecialName = string.Empty;
            _specialCooldown = _phaseTwo ? 5.8f : 7.2f;
            _attackCooldown = Mathf.Max(_attackCooldown, 0.75f);
        }

        private void FireRailFan()
        {
            PlayerController targetPlayer = _perception != null ? _perception.Target : _player;
            if (!targetPlayer || !targetPlayer.IsAlive || !_muzzle)
                return;
            Vector3 origin = ResolveSafeShotOrigin(_muzzle.position);
            Vector3 baseDirection = (targetPlayer.TargetPoint - origin).normalized;
            Color tracer = new Color(0.36f, 0.88f, 1f, 0.95f);
            float[] angles = { -18f, -9f, 0f, 9f, 18f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 direction = Quaternion.AngleAxis(angles[i], Vector3.up) * baseDirection;
                FireSpecialRay(origin, direction, 1.25f, tracer);
            }
            _arena.Game.Audio.PlayAt(Sfx.EnemyShot, origin, 0.92f, 0.62f);
        }

        private void FireRadialRing()
        {
            if (!_muzzle)
                return;
            Vector3 origin = ResolveSafeShotOrigin(_muzzle.position);
            Color tracer = new Color(1f, 0.46f, 0.16f, 0.92f);
            float phase = Time.time * 47f;
            for (int i = 0; i < 12; i++)
            {
                float angle = phase + i * 30f;
                Vector3 direction = Quaternion.Euler(-3f, angle, 0f) * _owner.transform.forward;
                FireSpecialRay(origin, direction.normalized, 0.78f, tracer);
            }
            _arena.Game.Audio.PlayAt(Sfx.EnemyShot, origin, 0.82f, 0.74f);
        }

        private void FireEclipseRing()
        {
            if (!_muzzle)
                return;
            Vector3 origin = ResolveSafeShotOrigin(_muzzle.position);
            Color tracer = new Color(0.72f, 0.38f, 1f, 0.94f);
            float phase = Time.time * 53f;
            for (int i = 0; i < 10; i++)
            {
                float angle = phase + i * 36f;
                Vector3 direction = Quaternion.Euler(-2f, angle, 0f) * _owner.transform.forward;
                FireSpecialRay(origin, direction.normalized, _phaseTwo ? 0.72f : 0.62f, tracer);
            }
            _arena.Game.Audio.PlayAt(Sfx.EnemyShot, origin, 0.84f, 0.68f);
        }

        private void FireEclipseCross()
        {
            PlayerController targetPlayer = _perception != null ? _perception.Target : _player;
            if (!targetPlayer || !targetPlayer.IsAlive || !_muzzle)
                return;
            Vector3 origin = ResolveSafeShotOrigin(_muzzle.position);
            Vector3 baseDirection = (targetPlayer.TargetPoint - origin).normalized;
            Color tracer = new Color(0.56f, 0.78f, 1f, 0.95f);
            float[] angles = { -14f, 0f, 14f };
            for (int axis = 0; axis < 2; axis++)
            {
                for (int i = 0; i < angles.Length; i++)
                {
                    float yaw = (axis == 0 ? 0f : 90f) + angles[i];
                    Vector3 direction = Quaternion.AngleAxis(yaw, Vector3.up) * baseDirection;
                    FireSpecialRay(origin, direction, 0.95f, tracer);
                }
            }
            _arena.Game.Audio.PlayAt(Sfx.EnemyShot, origin, 0.94f, 0.58f);
        }

        private void FireSpecialRay(Vector3 origin, Vector3 direction, float damageScale, Color tracerColor)
        {
            _owner.NotifyAttackReveal();
            float range = 48f;
            Vector3 end = origin + direction * range;
            if (CombatQueries.RaycastForTeam(Team.EnemyTeam, new Ray(origin, direction), range,
                    out RaycastHit hit))
            {
                end = hit.point;
                PlayerController hitPlayer = hit.collider.GetComponentInParent<PlayerController>();
                EnergyWall wall = hit.collider.GetComponentInParent<EnergyWall>();
                if (hitPlayer && hitPlayer.IsAlive)
                {
                    DamageInfo info = new DamageInfo
                    {
                        SourceTeam = Team.EnemyTeam,
                        Amount = _spec.DamagePerShot * damageScale,
                        Point = hit.point,
                        Direction = direction,
                        HitZone = HitZoneType.Torso,
                        SourceName = _spec.DisplayName
                    };
                    DamageSystem.Apply(hitPlayer, in info);
                }
                else if (wall && wall.Team == Team.PlayerTeam)
                {
                    DamageInfo info = new DamageInfo
                    {
                        SourceTeam = Team.EnemyTeam,
                        Amount = _spec.DamagePerShot * damageScale,
                        Point = hit.point,
                        Direction = direction,
                        SourceName = _spec.DisplayName
                    };
                    DamageSystem.Apply(wall, in info);
                }
                else
                {
                    _arena.SpawnImpactEffect(hit.point, hit.normal);
                }
            }
            if (_arena && _arena.DynamicRoot)
                VisualEffects.SpawnTracer(_arena.DynamicRoot, origin, end, tracerColor);
        }

        private void SummonEscorts()
        {
            _escortsSummoned = true;
            _specialAttackCount++;
            if (!_arena || _arena.AliveEnemyCount >= (int)GameRules.MaximumEnemiesOnField - 1)
                return;
            Vector3 origin = _owner.transform.position;
            int summoned = 0;
            bool eclipse = _spec.IsEclipseWarden;
            int index = 0;
            for (int side = -1; side <= 1 && _arena.AliveEnemyCount < (int)GameRules.MaximumEnemiesOnField; side += 2)
            {
                Vector3 candidate = origin + _owner.transform.right * (side * 3.2f) + _owner.transform.forward * 1.5f;
                if (!UnityEngine.AI.NavMesh.SamplePosition(candidate, out UnityEngine.AI.NavMeshHit hit, 4f,
                        UnityEngine.AI.NavMesh.AllAreas))
                    continue;
                EnemyKind escort = eclipse && index == 0 ? EnemyKind.Heavy : EnemyKind.Rifleman;
                _arena.SpawnEnemy(escort, hit.position);
                _arena.NotifyEscortSpawned();
                summoned++;
                index++;
            }
            if (summoned > 0)
            {
                _arena.ShowToast(_spec.DisplayName + "：呼叫 " + summoned + " 名护卫");
                _arena.Game.Audio.PlayAt(Sfx.Warning, origin + Vector3.up * 1.5f, 0.8f, 1.12f);
            }
        }

        /// <summary>
        /// 敌人枪口挂在身体右前方约 0.7m 处，贴掩体边缘时枪口已探到墙外。
        /// 从胸口到枪口做 World 层预检：被掩体挡住时把弹道起点收回墙后，防止隔着掩体穿射。
        /// </summary>
        private Vector3 ResolveSafeShotOrigin(Vector3 muzzlePos)
        {
            if (!_owner)
                return muzzlePos;
            Vector3 chest = _owner.transform.position + Vector3.up * 1.28f;
            Vector3 toMuzzle = muzzlePos - chest;
            float length = toMuzzle.magnitude;
            if (length < 0.05f)
                return muzzlePos;
            Vector3 dir = toMuzzle / length;
            if (Physics.Raycast(chest, dir, out RaycastHit block, length + 0.10f, Layers.GroundMask,
                    QueryTriggerInteraction.Ignore))
                return chest + dir * Mathf.Max(0f, block.distance - 0.12f);
            return muzzlePos;
        }
        private void BeginBurst()
        {
            _burstActive = true;
            _shotsRemaining = _phaseTwo ? AiTactics.PhaseTwoBurstBonus(_spec.BurstCount) : _spec.BurstCount;
            _burstSpacingRemaining = 0f;
        }

        private void FireOneRound()
        {
            PlayerController targetPlayer = _perception != null ? _perception.Target : _player;
            if (!targetPlayer || !targetPlayer.IsAlive || !_muzzle)
                return;
            _owner.NotifyAttackReveal();
            bool firstBurst = !_firstBurstDone;
            float spread = (firstBurst ? _spec.FirstBurstSpreadDegrees : _spec.RegularSpreadDegrees) *
                           _profile.SpreadMultiplier * (_phaseTwo ? 0.78f : 1f);
            SpreadOffset offset = CombatMath.SampleDisc(spread, Random.value, Random.value);
            Vector3 origin = ResolveSafeShotOrigin(_muzzle.position);
            Vector3 target = targetPlayer.TargetPoint;
            Vector3 baseDirection = (target - origin).normalized;
            Vector3 direction = Quaternion.AngleAxis(offset.X, Vector3.up) *
                                 Quaternion.AngleAxis(-offset.Y, transform.right) * baseDirection;
            if (CombatQueries.RaycastForTeam(Team.EnemyTeam, new Ray(origin, direction), _spec.VisionRange + 6f,
                    out RaycastHit hit))
            {
                PlayerController hitPlayer = hit.collider.GetComponentInParent<PlayerController>();
                EnergyWall wall = hit.collider.GetComponentInParent<EnergyWall>();
                if (hitPlayer)
                {
                    DamageInfo info = new DamageInfo
                    {
                        SourceTeam = Team.EnemyTeam,
                        Amount = _spec.DamagePerShot,
                        Point = hit.point,
                        Direction = direction,
                        HitZone = HitZoneType.Torso,
                        SourceName = _spec.DisplayName,
                        FirstBurst = firstBurst
                    };
                    DamageSystem.Apply(hitPlayer, in info);
                }
                else if (wall && wall.Team == Team.PlayerTeam)
                {
                    DamageInfo wallInfo = new DamageInfo
                    {
                        SourceTeam = Team.EnemyTeam,
                        Amount = _spec.DamagePerShot,
                        Point = hit.point,
                        Direction = direction,
                        SourceName = _spec.DisplayName,
                        FirstBurst = firstBurst
                    };
                    DamageSystem.Apply(wall, in wallInfo);
                }
                else
                {
                    _arena.SpawnImpactEffect(hit.point, hit.normal);
                }
            }
            _arena.Game.Audio.PlayAt(Sfx.EnemyShot, _muzzle.position, 0.45f, Random.Range(0.92f, 1.08f));
        }

        public void InterruptAttack()
        {
            bool interruptedHighGroundStrike = _highGroundStrikeWindingUp;
            CancelCurrentAction(true);
            CancelHighGroundStrike(false);
            if (interruptedHighGroundStrike)
            {
                _highGroundStrikeCooldown = Mathf.Max(_highGroundStrikeCooldown,
                    BossCounterplayRules.InterruptedCooldownSeconds);
            }
            _reacting = true;
            _reactionRemaining = RollReaction();
        }

        private float RollReaction()
        {
            return Random.Range(_spec.ReactionMin, _spec.ReactionMax) * _profile.ReactionMultiplier;
        }

        private void CancelCurrentAction(bool setCooldown)
        {
            if (_specialWindingUp)
            {
                _specialWindingUp = false;
                _specialWindupRemaining = 0f;
                _owner.SetTelegraph(false);
            }
            _specialShotsRemaining = 0;
            _specialShotSpacing = 0f;
            _activeSpecialName = string.Empty;
            if (_windingUp)
            {
                _windingUp = false;
                _windupRemaining = 0f;
                _owner.SetTelegraph(false);
            }
            if (_burstActive)
            {
                _burstActive = false;
                _shotsRemaining = 0;
                _burstSpacingRemaining = 0f;
            }
            if (setCooldown)
                _attackCooldown = Mathf.Max(_attackCooldown, 0.45f);
        }

        private void CancelHighGroundStrike(bool setCooldown)
        {
            bool wasWindingUp = _highGroundStrikeWindingUp;
            _highGroundStrikeWindingUp = false;
            _highGroundStrikeRemaining = 0f;
            _highGroundExposure = 0f;
            ClearHighGroundStrikeWarning();
            if (_owner)
                _owner.SetTelegraph(false);
            if (wasWindingUp && setCooldown)
                _highGroundStrikeCooldown = Mathf.Max(_highGroundStrikeCooldown,
                    BossCounterplayRules.InterruptedCooldownSeconds);
        }

        public void Stop()
        {
            CancelCurrentAction(false);
            CancelHighGroundStrike(false);
            _reacting = false;
            _owner.SetTelegraph(false);
        }
    }
}
