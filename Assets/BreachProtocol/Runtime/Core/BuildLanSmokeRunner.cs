#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BreachProtocol
{
    // 仅在带 -bpLanSmoke host|client 启动构建时启用，用两个真实进程走通主机权威联机流程。
    public sealed class BuildLanSmokeRunner : MonoBehaviour
    {
        private enum HostStep
        {
            WaitMenu,
            WaitArena,
            WaitConnected,
            Warmup,
            Waves,
            WaitAfterResult,
            WaitRestart,
            Hold,
            Done
        }

        private enum ClientStep
        {
            WaitMenu,
            WaitArena,
            WaitSnapshot,
            WaitSwitch,
            WaitFire,
            WaitAbility,
            WaitGrenade,
            WaitResult,
            WaitRestart,
            Done
        }

        private readonly List<string> _report = new List<string>(16);
        private string _role;
        private string _reportPath;
        private string _peerAddress = "127.0.0.1";
        private ushort _port = LanProtocol.DefaultPort;
        private float _deadline;
        private float _stepDeadline;
        private float _stepTime;
        private float _holdUntil;
        private float _waveStartAt = -1f;
        private int _waveSteps;
        private int _resultFrames;
        private bool _pickupMoved;
        private bool _railPickupMoved;
        private bool _sniperPickupMoved;
        private bool _finished;
        private bool _started;
        private ArenaController _arena;
        private ArenaController _oldArena;
        private HostStep _hostStep = HostStep.WaitMenu;
        private ClientStep _clientStep = ClientStep.WaitMenu;

        public static bool IsRequested()
        {
            return TryReadRole(Environment.GetCommandLineArgs(), out _);
        }

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            _role = TryReadRole(args, out string role) ? role : string.Empty;
            _reportPath = ReadArg(args, "-bpSmokeReport", Path.Combine(Application.persistentDataPath,
                "bp_lan_smoke_" + _role + ".txt"));
            _peerAddress = ReadArg(args, "-bpLanPeer", "127.0.0.1");
            if (ushort.TryParse(ReadArg(args, "-bpLanPort", LanProtocol.DefaultPort.ToString()), out ushort port) &&
                port > 0)
                _port = port;
            _deadline = Time.realtimeSinceStartup + 120f;
            _stepDeadline = _deadline;
        }

        private void Update()
        {
            if (_finished)
                return;
            try
            {
                float now = Time.realtimeSinceStartup;
                if (now > _deadline)
                    throw new TimeoutException("联机自动冒烟总超时");
                if (_role == "host")
                    TickHost(now);
                else if (_role == "client")
                    TickClient(now);
                else
                    throw new InvalidOperationException("缺少有效联机角色参数：" + _role);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private void TickHost(float now)
        {
            BreachGame game = BreachGame.Instance;
            switch (_hostStep)
            {
                case HostStep.WaitMenu:
                    if (!game || SceneManager.GetActiveScene().name != "MainMenu" ||
                        !FindObjectOfType<MainMenuController>())
                        return;
                    _report.Add("ROLE=HOST");
                    if (!game.StartLanHost(0, _port))
                        throw new InvalidOperationException("主机监听失败：" + game.Lan.StatusMessage);
                    _hostStep = HostStep.WaitArena;
                    SetStepDeadline(now, 15f);
                    break;
                case HostStep.WaitArena:
                    if (SceneManager.GetActiveScene().name != "Arena" || !game.Arena || !game.Arena.Player)
                    {
                        CheckStepTimeout(now, "等待主机训练场");
                        return;
                    }
                    _arena = game.Arena;
                    _report.Add("STEP=ARENA");
                    _hostStep = HostStep.WaitConnected;
                    SetStepDeadline(now, 35f);
                    break;
                case HostStep.WaitConnected:
                    if (!game.Lan.IsConnected || !_arena.LanProxy)
                    {
                        CheckStepTimeout(now, "等待客户端加入");
                        return;
                    }
                    _report.Add("STEP=CONNECTED");
                    _report.Add("PROXY=1");
                    SetStepDeadline(now, 12f);
                    _hostStep = HostStep.Warmup;
                    break;
                case HostStep.Warmup:
                {
                    if (!_pickupMoved && _arena.LanProxy && _arena.LanProxy.Weapons)
                    {
                        Pickup weaponPickup = _arena.ActivePickups.Find(pickup =>
                            pickup && pickup.Kind == PickupKind.WeaponShotgun);
                        if (weaponPickup)
                        {
                            _arena.LanProxy.transform.position = weaponPickup.transform.position;
                            _pickupMoved = true;
                        }
                    }
                    if (!_pickupMoved || !_arena.LanProxy.Weapons.IsWeaponUnlocked(2))
                    {
                        CheckStepTimeout(now, "等待主机代理拾取 S-12");
                        return;
                    }
                    if (!_railPickupMoved && _arena.LanProxy && _arena.LanProxy.Weapons)
                    {
                        Pickup railPickup = _arena.ActivePickups.Find(pickup =>
                            pickup && pickup.Kind == PickupKind.WeaponRailgun);
                        if (railPickup)
                        {
                            _arena.LanProxy.transform.position = railPickup.transform.position;
                            _railPickupMoved = true;
                        }
                    }
                    if (!_railPickupMoved || !_arena.LanProxy.Weapons.IsWeaponUnlocked(3))
                    {
                        CheckStepTimeout(now, "等待主机代理拾取 V-4");
                        return;
                    }
                    if (!_sniperPickupMoved && _arena.LanProxy && _arena.LanProxy.Weapons)
                    {
                        Pickup sniperPickup = _arena.ActivePickups.Find(pickup =>
                            pickup && pickup.Kind == PickupKind.WeaponSniper);
                        if (sniperPickup)
                        {
                            _arena.LanProxy.transform.position = sniperPickup.transform.position;
                            _sniperPickupMoved = true;
                        }
                    }
                    if (!_sniperPickupMoved || !_arena.LanProxy.Weapons.IsWeaponUnlocked(4))
                    {
                        CheckStepTimeout(now, "等待主机代理拾取 AWM");
                        return;
                    }
                    if (_waveStartAt < 0f)
                    {
                        _report.Add("PICKUP=OK");
                        _waveStartAt = now + 2.5f;
                        SetStepDeadline(now, 6f);
                        return;
                    }
                    if (now < _waveStartAt)
                        return;
                    _waveSteps = 0;
                    _hostStep = HostStep.Waves;
                    break;
                }
                case HostStep.Waves:
                    AdvanceHostWaves(now);
                    break;
                case HostStep.WaitAfterResult:
                    if (now - _stepTime < 1.2f)
                        return;
                    _report.Add("STEP=VICTORY");
                    _report.Add("KILLS=28");
                    _oldArena = _arena;
                    game.RestartArena();
                    _hostStep = HostStep.WaitRestart;
                    SetStepDeadline(now, 15f);
                    break;
                case HostStep.WaitRestart:
                {
                    ArenaController current = game.Arena;
                    if (!current || current == _oldArena || !current.Player || current.Wave == null)
                    {
                        CheckStepTimeout(now, "等待主机重开训练场");
                        return;
                    }
                    if (!current.LanProxy || current.Wave.WaveIndex != 0 || current.IsEnded ||
                        game.Stats.Kills != 0 || game.Stats.ElapsedSeconds > 5f)
                    {
                        CheckStepTimeout(now, "等待主机重开状态清零");
                        return;
                    }
                    _report.Add("STEP=RESTART");
                    _report.Add("RESET=OK");
                    WritePassedReport();
                    _holdUntil = now + 2.5f;
                    _hostStep = HostStep.Hold;
                    break;
                }
                case HostStep.Hold:
                    if (now < _holdUntil)
                        return;
                    _finished = true;
                    _hostStep = HostStep.Done;
                    Application.Quit(0);
                    break;
            }
        }

        private void AdvanceHostWaves(float now)
        {
            _arena.TickGame(0.2f);
            KillAliveEnemies();
            _waveSteps++;
            if (_waveSteps > 2400)
                throw new InvalidOperationException("联机五波自动流程超过 2400 步仍未结束");
            if (!_arena.IsEnded)
                return;
            if (!_arena.Victory)
                throw new InvalidOperationException("联机自动试玩进入了失败结算");
            HudController hud = FindObjectOfType<HudController>();
            if (!hud || !hud.ResultVisible)
                throw new InvalidOperationException("主机胜利结算界面未显示");
            if (BreachGame.Instance.Stats.Kills != 28 || BreachGame.Instance.Stats.WaveReached != 5)
                throw new InvalidOperationException("主机五波统计不符：" + BreachGame.Instance.Stats.Kills);
            _stepTime = now;
            _hostStep = HostStep.WaitAfterResult;
        }

        private void KillAliveEnemies()
        {
            if (!_arena || !_arena.Player)
                return;
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive)
                    continue;
                DamageInfo kill = new DamageInfo
                {
                    SourceTeam = Team.PlayerTeam,
                    PlayerSource = _arena.Player,
                    Amount = 9999f,
                    Point = enemy.AimTransform.position,
                    Direction = Vector3.forward,
                    HitZone = HitZoneType.Torso,
                    SourceName = "联机冒烟终结伤害"
                };
                DamageSystem.Apply(enemy, in kill);
            }
        }

        private void TickClient(float now)
        {
            BreachGame game = BreachGame.Instance;
            switch (_clientStep)
            {
                case ClientStep.WaitMenu:
                    if (!game || SceneManager.GetActiveScene().name != "MainMenu" ||
                        !FindObjectOfType<MainMenuController>())
                        return;
                    _report.Add("ROLE=CLIENT");
                    if (!game.StartLanClient(1, _peerAddress, _port))
                        throw new InvalidOperationException("客户端发起连接失败：" + game.Lan.StatusMessage);
                    _clientStep = ClientStep.WaitArena;
                    SetStepDeadline(now, 20f);
                    break;
                case ClientStep.WaitArena:
                    if (SceneManager.GetActiveScene().name != "Arena" || !game.Arena || !game.Arena.Player ||
                        !game.Arena.Player.IsClientPrediction)
                    {
                        CheckStepTimeout(now, "等待客户端进入训练场");
                        return;
                    }
                    _arena = game.Arena;
                    _report.Add("STEP=ARENA");
                    _clientStep = ClientStep.WaitSnapshot;
                    SetStepDeadline(now, 15f);
                    break;
                case ClientStep.WaitSnapshot:
                    if (game.Stats.ElapsedSeconds <= 0.01f || _arena.Wave == null || !_arena.Player.Weapons)
                    {
                        CheckStepTimeout(now, "等待首份主机快照");
                        return;
                    }
                    if (!_arena.Player.Weapons.IsWeaponUnlocked(2) ||
                        !_arena.Player.Weapons.IsWeaponUnlocked(3) ||
                        !_arena.Player.Weapons.IsWeaponUnlocked(4) ||
                        _arena.Player.Weapons.CurrentWeaponIndex != 4)
                    {
                        CheckStepTimeout(now, "等待 S-12、V-4 与 AWM 拾取解锁及自动切枪快照");
                        return;
                    }
                    _report.Add("STEP=SNAPSHOT");
                    _report.Add("PICKUP=OK");
                    game.Lan.RequestSwitch(1);
                    _clientStep = ClientStep.WaitSwitch;
                    SetStepDeadline(now, 6f);
                    break;
                case ClientStep.WaitSwitch:
                    if (_arena.Player.Weapons.CurrentWeaponIndex != 1)
                    {
                        CheckStepTimeout(now, "等待切枪快照");
                        return;
                    }
                    _report.Add("SWITCH=OK");
                    Vector3 aim = _arena.Player.AimRotation * Vector3.forward;
                    game.Lan.RequestFire(1, _arena.Player.AimOrigin, aim, false);
                    _clientStep = ClientStep.WaitFire;
                    SetStepDeadline(now, 6f);
                    break;
                case ClientStep.WaitFire:
                    if (_arena.Player.Weapons.MagazineAt(1) != 11)
                    {
                        CheckStepTimeout(now, "等待主机确认开火并同步弹药");
                        return;
                    }
                    _report.Add("FIRE=OK");
                    game.Lan.RequestAbility(0, Vector3.zero);
                    _clientStep = ClientStep.WaitAbility;
                    SetStepDeadline(now, 6f);
                    break;
                case ClientStep.WaitAbility:
                    if (_arena.Player.Abilities.QCooldownRemaining < 0.5f)
                    {
                        CheckStepTimeout(now, "等待技能释放与冷却快照");
                        return;
                    }
                    _report.Add("ABILITY=OK");
                    game.Lan.RequestGrenade(_arena.Player.AimRotation * Vector3.forward);
                    _clientStep = ClientStep.WaitGrenade;
                    SetStepDeadline(now, 6f);
                    break;
                case ClientStep.WaitGrenade:
                    if (!_arena.Player.Grenades || _arena.Player.Grenades.Charges > 1)
                    {
                        CheckStepTimeout(now, "等待主机确认手榴弹并同步充能");
                        return;
                    }
                    _report.Add("GRENADE=OK");
                    _clientStep = ClientStep.WaitResult;
                    SetStepDeadline(now, 45f);
                    break;
                case ClientStep.WaitResult:
                    if (!_arena.IsEnded)
                    {
                        CheckStepTimeout(now, "等待主机结算广播");
                        return;
                    }
                    if (!_arena.Victory || game.Stats.Kills != 28 || game.Stats.WaveReached != 5 ||
                        game.Input.GameplayEnabled)
                        throw new InvalidOperationException("客户端结算状态或统计异常");
                    HudController hud = FindObjectOfType<HudController>();
                    if (!hud || !hud.ResultVisible)
                        throw new InvalidOperationException("客户端结算界面未显示");
                    _report.Add("RESULT=OK");
                    _oldArena = _arena;
                    _clientStep = ClientStep.WaitRestart;
                    SetStepDeadline(now, 20f);
                    break;
                case ClientStep.WaitRestart:
                {
                    ArenaController current = game.Arena;
                    if (!current || current == _oldArena || !current.Player || current.Wave == null)
                    {
                        CheckStepTimeout(now, "等待客户端重开训练场");
                        return;
                    }
                    if (current.IsEnded || game.Stats.Kills != 0 || game.Stats.ElapsedSeconds <= 0.01f ||
                        current.Wave.WaveIndex != 0 || !current.Player.IsAlive)
                    {
                        CheckStepTimeout(now, "等待客户端重开快照");
                        return;
                    }
                    _report.Add("STEP=RESTART");
                    _report.Add("RESET=OK");
                    WritePassedReport();
                    _finished = true;
                    _clientStep = ClientStep.Done;
                    Application.Quit(0);
                    break;
                }
            }
        }

        private void SetStepDeadline(float now, float seconds)
        {
            _stepDeadline = now + seconds;
        }

        private void CheckStepTimeout(float now, string label)
        {
            if (now > _stepDeadline)
                throw new TimeoutException(label + "超时");
        }

        private void WritePassedReport()
        {
            _report.Insert(0, "PASSED");
            WriteReport();
        }

        private void Fail(Exception exception)
        {
            if (_finished)
                return;
            _finished = true;
            _report.Insert(0, "FAILED");
            _report.Add(exception.ToString());
            WriteReport();
            Debug.LogException(exception);
            Application.Quit(1);
        }

        private void WriteReport()
        {
            try
            {
                string directory = Path.GetDirectoryName(Path.GetFullPath(_reportPath));
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);
                File.WriteAllLines(_reportPath, _report, new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static bool TryReadRole(string[] args, out string role)
        {
            role = string.Empty;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "-bpLanSmoke", StringComparison.OrdinalIgnoreCase))
                {
                    role = (args[i + 1] ?? string.Empty).Trim().ToLowerInvariant();
                    return role == "host" || role == "client";
                }
            }
            return false;
        }

        private static string ReadArg(string[] args, string key, string fallback)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return fallback;
        }
    }
}
#endif
