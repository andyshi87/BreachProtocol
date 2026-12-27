using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BreachProtocol
{
    /// <summary>单人玩法里的救援呼叫入口，负责冷却、空位选择与临时支援干员生命周期。</summary>
    public sealed class RescueController : MonoBehaviour
    {
        public const float CooldownDuration = 34f;
        public const float AllyDuration = 16f;

        private PlayerController _player;
        private ArenaController _arena;
        private RescueAllyController _ally;
        private bool _isAvailable;
        private float _cooldownRemaining;

        public bool IsAvailable => _isAvailable;
        public bool IsReady => _isAvailable && _player && _player.IsAlive && _cooldownRemaining <= 0f &&
                               !(_ally && _ally.IsActive);
        public bool AllyActive => _ally && _ally.IsActive;
        public RescueAllyController ActiveAlly => AllyActive ? _ally : null;
        public float CooldownRemaining => Mathf.Max(0f, _cooldownRemaining);
        public float CooldownNormalized =>
            CooldownDuration <= 0f ? 0f : Mathf.Clamp01(_cooldownRemaining / CooldownDuration);
        public float ActiveRemaining => AllyActive ? _ally.Remaining : 0f;
        public float ActiveNormalized => AllyActive && AllyDuration > 0f
            ? Mathf.Clamp01(_ally.Remaining / AllyDuration)
            : 0f;
        public int CallCount { get; private set; }
        public string LastResult { get; private set; } = "未呼叫";
        public Vector3 LastCallPosition { get; private set; }

        public void Initialize(PlayerController player, ArenaController arena, bool proxy, bool clientPrediction)
        {
            _player = player;
            _arena = arena;
            _isAvailable = !proxy && !clientPrediction && arena && !arena.IsLanHost && !arena.IsLanClient;
            _cooldownRemaining = 0f;
            CallCount = 0;
            LastResult = _isAvailable ? "就绪" : "联机或代理视角不可用";
            _ally = null;
        }

        public void Tick(float deltaTime, BreachInput input)
        {
            if (deltaTime <= 0f)
                return;
            _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - deltaTime);
            if (_ally && !_ally.IsActive)
                _ally = null;
            if (input != null)
            {
                input.SetAllyCommandMode(AllyActive);
                if (AllyActive)
                {
                    if (input.AllyFollowPressedThisFrame)
                        _ally.SetCommand(RescueAllyCommand.Follow);
                    else if (input.AllyHoldPressedThisFrame)
                        _ally.SetCommand(RescueAllyCommand.Hold);
                    else if (input.AllyReturnPressedThisFrame)
                        _ally.SetCommand(RescueAllyCommand.Return);
                }
                else if (input.AllyFollowPressedThisFrame || input.AllyHoldPressedThisFrame ||
                         input.AllyReturnPressedThisFrame)
                {
                    _arena.ShowToast("当前没有助阵队友，先按 H 呼叫救援", 2f);
                }
            }
            if (!_isAvailable || !_player || !_player.IsAlive)
                return;
            if (input != null && input.CallAllyPressedThisFrame)
                TryCall();
        }

        public bool TryCall()
        {
            if (!_isAvailable || !_player || !_player.IsAlive)
            {
                LastResult = "当前模式不可呼叫";
                return false;
            }
            if (_ally && _ally.IsActive)
            {
                LastResult = "救援队友仍在场";
                return false;
            }
            if (_cooldownRemaining > 0f)
            {
                LastResult = "冷却中";
                return false;
            }
            if (!HasLivingEnemy())
            {
                LastResult = "没有存活敌人";
                _arena.ShowToast("当前没有需要支援的敌人", 1.8f);
                return false;
            }
            if (!TryFindSpawnPosition(out Vector3 spawnPosition))
            {
                LastResult = "附近没有安全落点";
                _arena.ShowToast("附近空间不足，无法呼叫救援队友", 2f);
                return false;
            }
            RescueAllyController ally = RescueAllyController.Spawn(_arena, _player, spawnPosition, AllyDuration);
            if (!ally)
            {
                LastResult = "支援干员生成失败";
                return false;
            }
            _ally = ally;
            _cooldownRemaining = CooldownDuration;
            CallCount++;
            LastCallPosition = spawnPosition;
            LastResult = "已呼叫";
            return true;
        }

        private bool HasLivingEnemy()
        {
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (enemy && enemy.IsAlive && !enemy.IsRemoteView)
                    return true;
            }
            return false;
        }

        private bool TryFindSpawnPosition(out Vector3 position)
        {
            position = _player.transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(_player.AimRotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 baseOffset = -forward * 2.3f + right * 1.65f;
            float[] angles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };
            int mask = Layers.GroundMask | (1 << Layers.EnergyWall);
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 offset = Quaternion.Euler(0f, angles[i], 0f) * baseOffset;
                Vector3 requested = _player.transform.position + offset;
                requested.x = Mathf.Clamp(requested.x, -GameRules.PlayableHalfExtentX, GameRules.PlayableHalfExtentX);
                requested.z = Mathf.Clamp(requested.z, -GameRules.PlayableHalfExtentZ, GameRules.PlayableHalfExtentZ);
                if (!NavMesh.SamplePosition(requested, out NavMeshHit hit, 1.25f, NavMesh.AllAreas))
                    continue;
                if (Mathf.Abs(hit.position.y - _player.transform.position.y) > 1.35f)
                    continue;
                if (Physics.CheckCapsule(hit.position + Vector3.up * 0.48f,
                        hit.position + Vector3.up * 1.62f, 0.38f, mask, QueryTriggerInteraction.Ignore))
                    continue;
                if (Physics.CheckSphere(hit.position + Vector3.up * 0.95f, 0.48f, Layers.EnemyMask,
                        QueryTriggerInteraction.Ignore))
                    continue;
                position = hit.position;
                return true;
            }
            return false;
        }

        public void ResetForCleanup()
        {
            if (_ally)
                Destroy(_ally.gameObject);
            _ally = null;
            _cooldownRemaining = 0f;
            CallCount = 0;
            LastResult = "已清理";
        }
    }
}
