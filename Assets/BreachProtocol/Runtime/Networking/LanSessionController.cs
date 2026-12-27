using System;
using System.Collections.Generic;
using BreachProtocol.Core;
using Unity.Networking.Transport;
using UnityEngine;

namespace BreachProtocol
{
    /// <summary>
    /// 双人合作联机的最小主机权威会话：主机运行敌人、波次、伤害与技能结算，客户端做本地移动与开火预测。
    /// 连接层使用 Unity Transport 2.7.5，消息格式由 LanProtocol 统一定义。
    /// </summary>
    public sealed class LanSessionController : MonoBehaviour
    {
        public const byte RemoteSlot = 1;
        public const float SnapshotInterval = 0.05f;
        public const float ConnectionTimeoutSeconds = 6f;
        public const float HelloRetrySeconds = 0.5f;

        private BreachGame _game;
        private LanSocket _socket;
        private LanRole _role = LanRole.Offline;

        private NetworkConnection _hostConnection;
        private bool _hostClientAccepted;
        private bool _hostClientReady;
        private int _hostClientHeroIndex = -1;
        private float _snapshotTimer;
        private int _nextEnemyNetId = 1;
        private int _nextPickupNetId = 1;

        private bool _clientTransportConnected;
        private bool _clientWelcomeReceived;
        private LanWelcome _clientWelcome;
        private int _clientHeroIndex;
        private float _helloRetryTimer;
        private float _connectStartedAt;

        private ArenaController _arena;
        private string _statusMessage = string.Empty;
        private readonly LanSnapshot _snapshot = new LanSnapshot();
        private readonly LanPacketWriter _snapshotWriter = new LanPacketWriter(LanProtocol.ReceiveBufferSize);

        public LanRole Role => _role;
        public bool IsHost => _role == LanRole.Host;
        public bool IsClient => _role == LanRole.Client;
        public bool IsOffline => _role == LanRole.Offline;
        public bool IsConnected => IsHost ? _hostClientAccepted : IsClient && _clientWelcomeReceived;
        public bool HasWelcome => _clientWelcomeReceived;
        public LanWelcome ClientWelcome => _clientWelcome;
        public int ClientHeroIndex => _clientHeroIndex;
        public string StatusMessage => _statusMessage;

        public void Initialize(BreachGame game)
        {
            _game = game;
        }

        public bool StartHost(int heroIndex, ushort port)
        {
            if (_game == null)
                return false;
            DisconnectAndCleanup(null);
            _socket = new LanSocket();
            if (!_socket.BeginHost(port))
            {
                CloseSocket();
                _statusMessage = "无法监听端口 " + port + "，端口可能已被占用。";
                return false;
            }
            _role = LanRole.Host;
            _hostConnection = default;
            _hostClientAccepted = false;
            _hostClientReady = false;
            _hostClientHeroIndex = -1;
            _snapshotTimer = 0f;
            _nextEnemyNetId = 1;
            _nextPickupNetId = 1;
            _arena = null;
            _statusMessage = "主机已监听端口 " + port + "，等待队友加入…";
            return true;
        }

        public bool StartClient(string address, ushort port, int heroIndex)
        {
            if (_game == null)
                return false;
            DisconnectAndCleanup(null);
            string cleaned = string.IsNullOrWhiteSpace(address) ? string.Empty : address.Trim();
            if (string.Equals(cleaned, "localhost", StringComparison.OrdinalIgnoreCase))
                cleaned = "127.0.0.1";
            if (string.IsNullOrEmpty(cleaned))
            {
                _statusMessage = "请输入主机 IP 地址。";
                return false;
            }
            _socket = new LanSocket();
            if (!_socket.BeginClient(cleaned, port))
            {
                CloseSocket();
                _statusMessage = "主机地址无效：" + cleaned + "。请填写形如 192.168.1.10 的 IP。";
                return false;
            }
            _role = LanRole.Client;
            _clientTransportConnected = false;
            _clientWelcomeReceived = false;
            _clientWelcome = default;
            _clientHeroIndex = Mathf.Clamp(heroIndex, 0, 3);
            _helloRetryTimer = 0f;
            _connectStartedAt = Time.realtimeSinceStartup;
            _arena = null;
            _statusMessage = "正在连接 " + cleaned + ":" + port + " …";
            return true;
        }

        public void OnArenaReady(ArenaController arena)
        {
            _arena = arena;
            if (IsHost)
            {
                _nextEnemyNetId = 1;
                _nextPickupNetId = 1;
                if (_hostClientAccepted && _hostClientHeroIndex >= 0 && arena && !arena.IsEnded)
                    arena.EnsureLanProxy(_hostClientHeroIndex, RemoteSlot);
            }
        }

        public void OnMenuScene()
        {
            _arena = null;
        }

        public void SendPlayerState(Vector3 position, float yaw, float pitch, Vector3 moveDirection, bool crouching)
        {
            if (!IsClient || !_clientWelcomeReceived || _socket == null || !_socket.HasClientConnection)
                return;
            LanPlayerStatePacket state = new LanPlayerStatePacket
            {
                Position = position,
                Yaw = yaw,
                Pitch = pitch,
                MoveDirection = moveDirection,
                Crouching = crouching
            };
            byte[] packet = LanProtocol.EncodePlayerState(in state);
            _socket.SendClient(packet, packet.Length, false);
        }

        public void RequestFire(int weaponIndex, Vector3 origin, Vector3 direction, bool aiming)
        {
            if (!IsClient || !_clientWelcomeReceived || _socket == null || !_socket.HasClientConnection)
                return;
            LanFireRequestPacket request = new LanFireRequestPacket
            {
                WeaponIndex = (byte)Mathf.Clamp(weaponIndex, 0, 4),
                Origin = origin,
                Direction = direction,
                Aiming = aiming
            };
            byte[] packet = LanProtocol.EncodeFireRequest(in request);
            _socket.SendClient(packet, packet.Length, true);
        }

        public void RequestReload(int weaponIndex)
        {
            if (!IsClient || !_clientWelcomeReceived || _socket == null || !_socket.HasClientConnection)
                return;
            byte[] packet = LanProtocol.EncodeByteMessage(LanMessageType.ReloadRequest,
                (byte)Mathf.Clamp(weaponIndex, 0, 4));
            _socket.SendClient(packet, packet.Length, true);
        }

        public void RequestSwitch(int weaponIndex)
        {
            if (!IsClient || !_clientWelcomeReceived || _socket == null || !_socket.HasClientConnection)
                return;
            byte[] packet = LanProtocol.EncodeByteMessage(LanMessageType.SwitchRequest,
                (byte)Mathf.Clamp(weaponIndex, 0, 4));
            _socket.SendClient(packet, packet.Length, true);
        }

        public void RequestAbility(byte slot, Vector3 dashDirection)
        {
            if (!IsClient || !_clientWelcomeReceived || _socket == null || !_socket.HasClientConnection)
                return;
            LanAbilityRequestPacket request = new LanAbilityRequestPacket
            {
                Slot = slot,
                DashDirection = dashDirection
            };
            byte[] packet = LanProtocol.EncodeAbilityRequest(in request);
            _socket.SendClient(packet, packet.Length, true);
        }

        public void RequestGrenade(Vector3 direction)
        {
            if (!IsClient || !_clientWelcomeReceived || _socket == null || !_socket.HasClientConnection)
                return;
            LanGrenadeRequestPacket request = new LanGrenadeRequestPacket
            {
                Direction = direction
            };
            byte[] packet = LanProtocol.EncodeGrenadeRequest(in request);
            _socket.SendClient(packet, packet.Length, true);
        }

        public void RequestRestart()
        {
            if (!IsClient || _socket == null || !_socket.HasClientConnection)
                return;
            byte[] packet = LanProtocol.EncodeEmpty(LanMessageType.RestartRequest);
            _socket.SendClient(packet, packet.Length, true);
        }

        public void BroadcastRestartAll()
        {
            if (!IsHost || !_hostConnection.IsCreated || _socket == null)
                return;
            SendToHostPeer(LanProtocol.EncodeEmpty(LanMessageType.RestartAll));
        }

        public void BroadcastResult(bool victory, in LanStatsSnapshot stats)
        {
            if (!IsHost || !_hostConnection.IsCreated || _socket == null)
                return;
            LanResultPacket result = new LanResultPacket { Victory = victory, Stats = stats };
            SendToHostPeer(LanProtocol.EncodeResult(in result));
        }

        public LanStatsSnapshot CaptureStatsSnapshot()
        {
            return MakeStats(_game != null ? _game.Stats : null);
        }

        public void DisconnectAndCleanup(string notice)
        {
            if (_role == LanRole.Offline && _socket == null)
                return;
            if (_socket != null && _socket.IsCreated)
            {
                if (IsHost && _hostConnection.IsCreated)
                {
                    SendToHostPeer(LanProtocol.EncodeDisconnect(notice ?? "主机已离开房间"));
                    _socket.Poll();
                    _socket.Disconnect(_hostConnection);
                    _socket.Poll();
                }
                else if (IsClient && _socket.HasClientConnection)
                {
                    byte[] bye = LanProtocol.EncodeDisconnect(notice ?? "客户端离开房间");
                    _socket.SendClient(bye, bye.Length, true);
                    _socket.Poll();
                    _socket.DisconnectClient();
                    _socket.Poll();
                }
            }
            if (_arena)
                _arena.RemoveLanClientProxy();
            CloseSocket();
            ResetSessionFields();
            _role = LanRole.Offline;
            _arena = null;
            if (!string.IsNullOrEmpty(notice))
                _statusMessage = notice;
        }

        public void Dispose()
        {
            CloseSocket();
        }

        private void OnDestroy()
        {
            CloseSocket();
        }

        private void Update()
        {
            if (_role == LanRole.Offline || _socket == null || !_socket.IsCreated)
                return;
            float deltaTime = Time.unscaledDeltaTime;
            if (IsHost)
                PollHost(deltaTime);
            else
                PollClient(deltaTime);
        }

        private void PollHost(float deltaTime)
        {
            _socket.Poll();
            while (_socket.TryAccept(out NetworkConnection connection))
            {
                if (_hostConnection.IsCreated)
                {
                    byte[] reject = LanProtocol.EncodeReject(LanRejectCode.RoomFull);
                    _socket.Send(connection, reject, reject.Length, true);
                    _socket.Disconnect(connection);
                }
                else
                {
                    _hostConnection = connection;
                    _hostClientAccepted = false;
                    _hostClientReady = false;
                    _hostClientHeroIndex = -1;
                    _snapshotTimer = 0f;
                }
            }

            if (_hostConnection.IsCreated)
            {
                while (_hostConnection.IsCreated)
                {
                    LanSocketEvent evt = _socket.PopForConnection(_hostConnection, out byte[] buffer, out int length);
                    if (evt == LanSocketEvent.None || evt == LanSocketEvent.Connected)
                    {
                        if (evt == LanSocketEvent.None)
                            break;
                        continue;
                    }
                    if (evt == LanSocketEvent.Disconnected)
                    {
                        DropHostPeer("队友已断开连接，主机继续单人战斗", false);
                        break;
                    }
                    if (evt == LanSocketEvent.Data)
                        HandleHostPacket(buffer, length);
                }
            }

            if (_hostClientAccepted && _hostClientReady && _arena && !_arena.IsEnded)
            {
                _snapshotTimer -= deltaTime;
                if (_snapshotTimer <= 0f)
                {
                    _snapshotTimer = SnapshotInterval;
                    SendHostSnapshot();
                }
            }
            else
            {
                _snapshotTimer = 0f;
            }
        }

        private void PollClient(float deltaTime)
        {
            _socket.Poll();
            while (true)
            {
                LanSocketEvent evt = _socket.Pop(out byte[] buffer, out int length);
                if (evt == LanSocketEvent.None)
                    break;
                if (evt == LanSocketEvent.Connected)
                {
                    _clientTransportConnected = true;
                    _helloRetryTimer = 0f;
                    SendClientHello();
                }
                else if (evt == LanSocketEvent.Data)
                {
                    if (!HandleClientPacket(buffer, length))
                        return;
                }
                else if (evt == LanSocketEvent.Disconnected)
                {
                    HandleClientLost("与主机的连接已断开");
                    return;
                }
            }

            if (_role != LanRole.Client || _socket == null)
                return;
            if (_clientTransportConnected && !_clientWelcomeReceived)
            {
                _helloRetryTimer -= deltaTime;
                if (_helloRetryTimer <= 0f)
                {
                    _helloRetryTimer = HelloRetrySeconds;
                    SendClientHello();
                }
                if (Time.realtimeSinceStartup - _connectStartedAt > ConnectionTimeoutSeconds)
                    HandleClientLost("连接超时：请检查主机 IP、端口与防火墙设置。");
            }
        }

        private void SendClientHello()
        {
            if (_socket == null || !_socket.HasClientConnection)
                return;
            byte[] packet = LanProtocol.EncodeHello(LanProtocol.Version, (byte)Mathf.Clamp(_clientHeroIndex, 0, 3));
            _socket.SendClient(packet, packet.Length, true);
        }

        private void HandleHostPacket(byte[] buffer, int length)
        {
            if (length < 1)
                return;
            LanPacketReader reader = new LanPacketReader(buffer, length);
            LanMessageType type = (LanMessageType)reader.ReadByte();
            switch (type)
            {
                case LanMessageType.Hello:
                {
                    if (!LanProtocol.TryReadHello(ref reader, out byte version, out byte heroIndex))
                        return;
                    if (version != LanProtocol.Version)
                    {
                        SendHostReject(LanRejectCode.VersionMismatch);
                        DropHostPeer("客户端协议版本不一致", true);
                        return;
                    }
                    if (_hostClientAccepted)
                    {
                        SendHostWelcome();
                        return;
                    }
                    _hostClientHeroIndex = Mathf.Clamp((int)heroIndex, 0, 3);
                    _hostClientAccepted = true;
                    _hostClientReady = false;
                    if (_arena && !_arena.IsEnded)
                        _arena.EnsureLanProxy(_hostClientHeroIndex, RemoteSlot);
                    SendHostWelcome();
                    break;
                }
                case LanMessageType.ClientReady:
                {
                    if (!_hostClientAccepted)
                        return;
                    bool firstReady = !_hostClientReady;
                    _hostClientReady = true;
                    _snapshotTimer = 0f;
                    if (_arena && !_arena.IsEnded)
                    {
                        _arena.EnsureLanProxy(_hostClientHeroIndex, RemoteSlot);
                        if (firstReady)
                            _arena.ShowToast("队友已加入联机训练");
                    }
                    break;
                }
                case LanMessageType.PlayerState:
                {
                    if (!LanProtocol.TryReadPlayerState(ref reader, out LanPlayerStatePacket state))
                        return;
                    PlayerController proxy = _arena ? _arena.LanProxy : null;
                    if (proxy)
                        proxy.ApplyNetworkPose(state.Position, state.Yaw, state.Pitch, state.MoveDirection);
                        proxy.SetNetworkCrouching(state.Crouching);
                    break;
                }
                case LanMessageType.FireRequest:
                {
                    if (!LanProtocol.TryReadFireRequest(ref reader, out LanFireRequestPacket request))
                        return;
                    PlayerController proxy = _arena ? _arena.LanProxy : null;
                    if (!proxy || !proxy.Weapons)
                        return;
                    Vector3 serverOrigin = request.Origin;
                    Vector3 expectedOrigin = proxy.AimOrigin;
                    if ((serverOrigin - expectedOrigin).sqrMagnitude > 9f)
                        serverOrigin = expectedOrigin;
                    if (!proxy.Weapons.ServerTryFire(request.WeaponIndex, serverOrigin, request.Direction,
                            request.Aiming, out ShotOutcome outcome))
                        return;
                    WeaponRuntime weapon = proxy.Weapons.CurrentWeapon;
                    if (weapon != null && _arena)
                        _arena.Game.Audio.PlayAt(
                            weapon.Spec.PelletCount > 1 ? Sfx.ShotgunShot :
                                weapon.Spec.Automatic ? Sfx.RifleShot : Sfx.PistolShot,
                            proxy.AimOrigin, 0.40f, UnityEngine.Random.Range(0.95f, 1.04f));
                    if (outcome.HitEnemy)
                    {
                        LanFeedbackPacket feedback = new LanFeedbackPacket
                        {
                            Slot = RemoteSlot,
                            Hit = true,
                            Headshot = outcome.Headshot,
                            Killed = outcome.Killed,
                            Damage = outcome.Damage,
                            Point = outcome.Point
                        };
                        SendToHostPeer(LanProtocol.EncodeFeedback(in feedback));
                    }
                    break;
                }
                case LanMessageType.ReloadRequest:
                {
                    if (!LanProtocol.TryReadByteMessage(ref reader, out byte weaponIndex))
                        return;
                    PlayerController proxy = _arena ? _arena.LanProxy : null;
                    if (proxy && proxy.Weapons)
                        proxy.Weapons.ServerTryReload(weaponIndex);
                    break;
                }
                case LanMessageType.SwitchRequest:
                {
                    if (!LanProtocol.TryReadByteMessage(ref reader, out byte weaponIndex))
                        return;
                    PlayerController proxy = _arena ? _arena.LanProxy : null;
                    if (proxy && proxy.Weapons)
                        proxy.Weapons.ServerTrySwitch(weaponIndex);
                    break;
                }
                case LanMessageType.AbilityRequest:
                {
                    if (!LanProtocol.TryReadAbilityRequest(ref reader, out LanAbilityRequestPacket request))
                        return;
                    PlayerController proxy = _arena ? _arena.LanProxy : null;
                    if (!proxy || !proxy.Abilities)
                        return;
                    if (proxy.Abilities.TryActivateFromNetwork(request.Slot, request.DashDirection))
                    {
                        byte[] cast = LanProtocol.EncodeAbilityCast(request.Slot, request.DashDirection);
                        SendToHostPeer(cast);
                    }
                    break;
                }
                case LanMessageType.GrenadeRequest:
                {
                    if (!LanProtocol.TryReadGrenadeRequest(ref reader, out LanGrenadeRequestPacket request))
                        return;
                    PlayerController proxy = _arena ? _arena.LanProxy : null;
                    if (proxy && proxy.Grenades)
                        proxy.Grenades.TryThrow(request.Direction);
                    break;
                }
                case LanMessageType.RestartRequest:
                {
                    if (_arena && (_arena.IsEnded || _arena.IsPaused))
                        _game.RestartArena();
                    break;
                }
                case LanMessageType.DisconnectMsg:
                {
                    LanProtocol.TryReadStringMessage(buffer, length, LanMessageType.DisconnectMsg, out string reason);
                    DropHostPeer(string.IsNullOrEmpty(reason) ? "队友已离开房间" : reason, false);
                    break;
                }
                default:
                    break;
            }
        }

        private bool HandleClientPacket(byte[] buffer, int length)
        {
            if (length < 1)
                return true;
            LanPacketReader reader = new LanPacketReader(buffer, length);
            LanMessageType type = (LanMessageType)reader.ReadByte();
            switch (type)
            {
                case LanMessageType.Welcome:
                {
                    if (!LanProtocol.TryReadWelcome(ref reader, out LanWelcome welcome))
                        return true;
                    if (welcome.Version != LanProtocol.Version)
                    {
                        HandleClientLost("主机协议版本不一致");
                        return false;
                    }
                    bool first = !_clientWelcomeReceived;
                    _clientWelcome = welcome;
                    _clientWelcomeReceived = true;
                    _clientTransportConnected = true;
                    if (first)
                    {
                        byte[] ready = LanProtocol.EncodeEmpty(LanMessageType.ClientReady);
                        _socket.SendClient(ready, ready.Length, true);
                        _statusMessage = "已连接主机，进入训练场。";
                        if (_game)
                            _game.EnterLanArenaFromWelcome();
                    }
                    break;
                }
                case LanMessageType.Reject:
                {
                    LanProtocol.TryReadReject(ref reader, out LanRejectCode code);
                    HandleClientLost(RejectText(code));
                    return false;
                }
                case LanMessageType.Snapshot:
                {
                    if (!LanProtocol.TryReadSnapshot(buffer, length, _snapshot))
                        return true;
                    ArenaController arena = _game ? _game.Arena : null;
                    if (arena && arena.IsLanClient)
                        arena.ApplyLanSnapshot(_snapshot);
                    break;
                }
                case LanMessageType.AbilityCast:
                {
                    if (!LanProtocol.TryReadAbilityCast(ref reader, out byte slot, out Vector3 dashDirection))
                        return true;
                    ArenaController arena = _game ? _game.Arena : null;
                    if (arena && arena.IsLanClient)
                        arena.NotifyLanAbilityCast(slot, dashDirection);
                    break;
                }
                case LanMessageType.Feedback:
                {
                    if (!LanProtocol.TryReadFeedback(ref reader, out LanFeedbackPacket feedback))
                        return true;
                    ArenaController arena = _game ? _game.Arena : null;
                    if (arena && arena.IsLanClient)
                        arena.NotifyLanFeedback(feedback);
                    break;
                }
                case LanMessageType.Result:
                {
                    if (!LanProtocol.TryReadResult(ref reader, out LanResultPacket result))
                        return true;
                    ArenaController arena = _game ? _game.Arena : null;
                    if (arena && arena.IsLanClient)
                        arena.ApplyNetworkResult(result.Victory, result.Stats);
                    break;
                }
                case LanMessageType.RestartAll:
                {
                    if (_game)
                        _game.HandleLanRestartAll();
                    break;
                }
                case LanMessageType.DisconnectMsg:
                {
                    LanProtocol.TryReadStringMessage(buffer, length, LanMessageType.DisconnectMsg, out string reason);
                    HandleClientLost(string.IsNullOrEmpty(reason) ? "主机已离开房间" : reason);
                    return false;
                }
                case LanMessageType.NoticeMsg:
                {
                    if (LanProtocol.TryReadStringMessage(buffer, length, LanMessageType.NoticeMsg, out string notice))
                    {
                        _statusMessage = notice;
                        ArenaController arena = _game ? _game.Arena : null;
                        if (arena)
                            arena.ShowToast(notice);
                    }
                    break;
                }
                default:
                    break;
            }
            return true;
        }

        private void SendHostWelcome()
        {
            if (_socket == null || !_hostConnection.IsCreated)
                return;
            Vector3 spawn = _arena
                ? _arena.LanClientSpawnPosition
                : new Vector3(2.6f, 0.05f, -15.2f);
            LanWelcome welcome = new LanWelcome
            {
                Version = LanProtocol.Version,
                Slot = RemoteSlot,
                HostHeroIndex = (byte)Mathf.Clamp(_game ? _game.SelectedHeroIndex : 0, 0, 3),
                SpawnPosition = spawn
            };
            SendToHostPeer(LanProtocol.EncodeWelcome(in welcome));
        }

        private void SendHostReject(LanRejectCode code)
        {
            if (_socket == null || !_hostConnection.IsCreated)
                return;
            SendToHostPeer(LanProtocol.EncodeReject(code));
        }

        private void SendToHostPeer(byte[] packet)
        {
            if (_socket == null || !_hostConnection.IsCreated || packet == null)
                return;
            _socket.Send(_hostConnection, packet, packet.Length, true);
        }

        private void DropHostPeer(string reason, bool notifyPeer)
        {
            if (_socket != null && _hostConnection.IsCreated)
            {
                if (notifyPeer)
                    SendToHostPeer(LanProtocol.EncodeDisconnect(reason));
                _socket.Disconnect(_hostConnection);
            }
            _hostConnection = default;
            _hostClientAccepted = false;
            _hostClientReady = false;
            _hostClientHeroIndex = -1;
            _snapshotTimer = 0f;
            if (_arena && !_arena.IsEnded)
            {
                _arena.RemoveLanClientProxy();
                _arena.ShowToast(reason);
            }
            _statusMessage = reason;
            if (notifyPeer && _socket != null)
                _socket.Poll();
        }

        private void HandleClientLost(string reason)
        {
            if (_role == LanRole.Offline && _socket == null)
                return;
            CloseSocket();
            ResetSessionFields();
            _role = LanRole.Offline;
            _arena = null;
            _statusMessage = reason;
            if (_game)
                _game.OnLanConnectionLost(reason);
        }

        private void SendHostSnapshot()
        {
            if (_socket == null || !_hostConnection.IsCreated || !_arena)
                return;
            PlayerController proxy = _arena.LanProxy;
            if (!proxy || !proxy.Weapons || !proxy.Abilities || _arena.Wave == null)
                return;

            _snapshot.ServerTime = _game.Stats.ElapsedSeconds;
            _snapshot.ClientSlot = RemoteSlot;
            _snapshot.Self = MakePlayer(proxy);
            _snapshot.HostPlayer = MakePlayer(_arena.Player);

            AbilityController abilities = proxy.Abilities;
            _snapshot.Abilities = new LanAbilitySnapshot
            {
                QRemaining = abilities.QCooldownRemaining,
                QDuration = abilities.QCooldownDuration,
                ERemaining = abilities.ECooldownRemaining,
                EDuration = abilities.ECooldownDuration,
                UltimateCharge = abilities.UltimateCharge,
                UltimateActive = abilities.UltimateActive,
                UltimateRemaining = abilities.UltimateRemaining
            };

            WeaponController weapons = proxy.Weapons;
            _snapshot.Weapons = new LanWeaponSnapshot
            {
                CurrentIndex = (byte)Mathf.Clamp(weapons.CurrentWeaponIndex, 0, 4),
                UnlockedMask = weapons.UnlockedMask,
                Reloading = weapons.IsReloading,
                InfiniteReserve = weapons.InfiniteReserve,
                InfiniteMagazine = weapons.InfiniteMagazine,
                ReloadRemaining = weapons.ReloadRemaining,
                Magazine0 = weapons.MagazineAt(0),
                Reserve0 = weapons.ReserveAt(0),
                Magazine1 = weapons.MagazineAt(1),
                Reserve1 = weapons.ReserveAt(1),
                Magazine2 = weapons.MagazineAt(2),
                Reserve2 = weapons.ReserveAt(2),
                Magazine3 = weapons.MagazineAt(3),
                Reserve3 = weapons.ReserveAt(3),
                Magazine4 = weapons.MagazineAt(4),
                Reserve4 = weapons.ReserveAt(4),
                GrenadeCharges = proxy.Grenades ? (byte)proxy.Grenades.Charges : (byte)0,
                GrenadeRechargeRemaining = proxy.Grenades ? proxy.Grenades.RechargeRemaining : 0f
            };

            WaveManager wave = _arena.Wave;
            _snapshot.Wave = new LanWaveSnapshot
            {
                WaveIndex = (short)wave.WaveIndex,
                Phase = (byte)wave.Phase,
                PreparationRemaining = wave.PreparationRemaining,
                WarningRemaining = wave.WarningRemaining,
                WarningActive = wave.WarningActive,
                WarningKind = (byte)wave.PendingKind,
                WarningPosition = wave.WarningPosition,
                RemainingEnemies = wave.RemainingEnemies
            };
            _snapshot.Stats = MakeStats(_game.Stats);

            int enemyCount = 0;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count && enemyCount < LanProtocol.MaxSnapshotEnemies; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || enemy.IsRemoteView)
                    continue;
                if (enemy.NetId == 0)
                    enemy.NetId = _nextEnemyNetId++;
                byte flags = 0;
                if (enemy.IsMarked)
                    flags |= 1;
                if (enemy.IsRevealed)
                    flags |= 2;
                if (enemy.IsTelegraphing)
                    flags |= 4;
                _snapshot.Enemies[enemyCount++] = new LanEnemySnapshot
                {
                    NetId = enemy.NetId,
                    Kind = (byte)enemy.Spec.Kind,
                    Position = enemy.transform.position,
                    Yaw = enemy.transform.eulerAngles.y,
                    Health = enemy.Health.Health,
                    MaxHealth = enemy.Health.MaxHealth,
                    Flags = flags,
                    SlowFraction = (byte)Mathf.RoundToInt(enemy.SlowFraction * 100f),
                    SlowRemaining = enemy.SlowRemaining
                };
            }
            _snapshot.EnemyCount = enemyCount;

            int pickupCount = 0;
            List<Pickup> pickups = _arena.ActivePickups;
            for (int i = 0; i < pickups.Count && pickupCount < LanProtocol.MaxSnapshotPickups; i++)
            {
                Pickup pickup = pickups[i];
                if (!pickup || pickup.IsCollected)
                    continue;
                if (pickup.NetId == 0)
                    pickup.NetId = _nextPickupNetId++;
                _snapshot.Pickups[pickupCount++] = new LanPickupSnapshot
                {
                    NetId = pickup.NetId,
                    Kind = (byte)pickup.Kind,
                    Position = pickup.transform.position
                };
            }
            _snapshot.PickupCount = pickupCount;

            LanProtocol.WriteSnapshot(_snapshotWriter, _snapshot);
            _socket.Send(_hostConnection, _snapshotWriter.Buffer, _snapshotWriter.Length, false);
        }

        private static LanPlayerSnapshot MakePlayer(PlayerController player)
        {
            if (!player)
                return default;
            HealthState health = player.Health;
            return new LanPlayerSnapshot
            {
                Alive = player.IsAlive,
                Health = health.Health,
                MaxHealth = health.MaxHealth,
                Shield = health.Shield,
                MaxShield = health.MaxShield,
                TemporaryShield = health.TemporaryShield,
                TemporaryShieldRemaining = health.TemporaryShieldRemaining,
                TemporaryHealth = health.TemporaryHealth,
                TemporaryHealthRemaining = health.TemporaryHealthRemaining,
                Position = player.transform.position,
                Yaw = player.ViewYaw,
                Pitch = player.ViewPitch,
                DamageSource = player.HasDamageSource ? player.LastDamageSource : Vector3.zero,
                HeroIndex = (byte)Mathf.Clamp(player.HeroIndex, 0, 3),
                StatusFlags = player.BuildStatusFlags(),
                KillPassiveRemaining = player.KillPassiveRemaining,
                OverloadRemaining = player.OverloadRemaining,
                HunterVisionRemaining = player.HunterVisionRemaining,
                FortressFormRemaining = player.FortressFormRemaining,
                LifeOverloadRemaining = player.LifeOverloadRemaining
            };
        }

        private static LanStatsSnapshot MakeStats(SessionStats stats)
        {
            if (stats == null)
                return default;
            return new LanStatsSnapshot
            {
                ElapsedSeconds = stats.ElapsedSeconds,
                Kills = stats.Kills,
                ShotsFired = stats.ShotsFired,
                ShotsHit = stats.ShotsHit,
                DamageDealt = stats.DamageDealt,
                WaveReached = (byte)Mathf.Clamp(stats.WaveReached, 1, 5),
                BestKillChain = Mathf.Max(0, stats.BestKillChain)
            };
        }

        private static string RejectText(LanRejectCode code)
        {
            switch (code)
            {
                case LanRejectCode.VersionMismatch:
                    return "主机与客户端版本不一致，无法加入。";
                case LanRejectCode.RoomFull:
                    return "房间已满：当前原型仅支持一台主机加一名队友。";
                case LanRejectCode.HostBusy:
                    return "主机正在处理其他请求，请稍后再试。";
                default:
                    return "主机拒绝了连接。";
            }
        }

        private void CloseSocket()
        {
            if (_socket == null)
                return;
            try
            {
                _socket.Dispose();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("关闭联机传输时出现异常：" + exception.Message);
            }
            _socket = null;
        }

        private void ResetSessionFields()
        {
            _hostConnection = default;
            _hostClientAccepted = false;
            _hostClientReady = false;
            _hostClientHeroIndex = -1;
            _clientTransportConnected = false;
            _clientWelcomeReceived = false;
            _clientWelcome = default;
            _snapshotTimer = 0f;
            _helloRetryTimer = 0f;
        }
    }
}
