using System;
using System.Text;
using UnityEngine;

namespace BreachProtocol
{
    public enum LanRole
    {
        Offline = 0,
        Host = 1,
        Client = 2
    }

    public enum LanMessageType : byte
    {
        Hello = 1,
        Welcome = 2,
        Reject = 3,
        PlayerState = 4,
        FireRequest = 5,
        ReloadRequest = 6,
        SwitchRequest = 7,
        AbilityRequest = 8,
        RestartRequest = 9,
        Snapshot = 10,
        AbilityCast = 11,
        Feedback = 12,
        Result = 13,
        RestartAll = 14,
        DisconnectMsg = 15,
        ClientReady = 16,
        NoticeMsg = 17,
        GrenadeRequest = 18
    }

    public enum LanRejectCode : byte
    {
        None = 0,
        VersionMismatch = 1,
        RoomFull = 2,
        HostBusy = 3
    }

    public struct LanWelcome
    {
        public byte Version;
        public byte Slot;
        public byte HostHeroIndex;
        public Vector3 SpawnPosition;
    }

    public struct LanPlayerStatePacket
    {
        public Vector3 Position;
        public float Yaw;
        public float Pitch;
        public Vector3 MoveDirection;
        public bool Crouching;
    }

    public struct LanFireRequestPacket
    {
        public byte WeaponIndex;
        public Vector3 Origin;
        public Vector3 Direction;
        public bool Aiming;
    }

    public struct LanAbilityRequestPacket
    {
        public byte Slot;
        public Vector3 DashDirection;
    }

    public struct LanGrenadeRequestPacket
    {
        public Vector3 Direction;
    }

    public struct LanAbilitySnapshot
    {
        public float QRemaining;
        public float QDuration;
        public float ERemaining;
        public float EDuration;
        public float UltimateCharge;
        public bool UltimateActive;
        public float UltimateRemaining;
    }

    public struct LanWeaponSnapshot
    {
        public byte CurrentIndex;
        public byte UnlockedMask;
        public bool Reloading;
        public float ReloadRemaining;
        public int Magazine0;
        public int Reserve0;
        public int Magazine1;
        public int Reserve1;
        public int Magazine2;
        public int Reserve2;
        public int Magazine3;
        public int Reserve3;
        public int Magazine4;
        public int Reserve4;
        public bool InfiniteReserve;
        public bool InfiniteMagazine;
        public byte GrenadeCharges;
        public float GrenadeRechargeRemaining;
    }

    public struct LanPlayerSnapshot
    {
        public bool Alive;
        public float Health;
        public float MaxHealth;
        public float Shield;
        public float MaxShield;
        public float TemporaryShield;
        public float TemporaryShieldRemaining;
        public float TemporaryHealth;
        public float TemporaryHealthRemaining;
        public Vector3 Position;
        public float Yaw;
        public float Pitch;
        public Vector3 DamageSource;
        public byte HeroIndex;
        public byte StatusFlags;
        public float KillPassiveRemaining;
        public float OverloadRemaining;
        public float HunterVisionRemaining;
        public float FortressFormRemaining;
        public float LifeOverloadRemaining;
    }

    public struct LanEnemySnapshot
    {
        public int NetId;
        public byte Kind;
        public Vector3 Position;
        public float Yaw;
        public float Health;
        public float MaxHealth;
        public byte Flags;
        public byte SlowFraction;
        public float SlowRemaining;
    }

    public struct LanPickupSnapshot
    {
        public int NetId;
        public byte Kind;
        public Vector3 Position;
    }

    public struct LanStatsSnapshot
    {
        public float ElapsedSeconds;
        public int Kills;
        public int ShotsFired;
        public int ShotsHit;
        public float DamageDealt;
        public byte WaveReached;
        public int BestKillChain;
    }

    public struct LanWaveSnapshot
    {
        public short WaveIndex;
        public byte Phase;
        public float PreparationRemaining;
        public float WarningRemaining;
        public bool WarningActive;
        public byte WarningKind;
        public Vector3 WarningPosition;
        public int RemainingEnemies;
    }

    public sealed class LanSnapshot
    {
        public float ServerTime;
        public int ClientSlot;
        public LanPlayerSnapshot Self;
        public LanPlayerSnapshot HostPlayer;
        public LanAbilitySnapshot Abilities;
        public LanWeaponSnapshot Weapons;
        public LanWaveSnapshot Wave;
        public LanStatsSnapshot Stats;
        public int EnemyCount;
        public LanEnemySnapshot[] Enemies = new LanEnemySnapshot[LanProtocol.MaxSnapshotEnemies];
        public int PickupCount;
        public LanPickupSnapshot[] Pickups = new LanPickupSnapshot[LanProtocol.MaxSnapshotPickups];
    }

    public struct LanResultPacket
    {
        public bool Victory;
        public LanStatsSnapshot Stats;
    }

    public struct LanFeedbackPacket
    {
        public int Slot;
        public bool Hit;
        public bool Headshot;
        public bool Killed;
        public float Damage;
        public Vector3 Point;
    }

    public sealed class LanPacketWriter
    {
        private byte[] _buffer;
        private int _position;

        public int Length => _position;
        public byte[] Buffer => _buffer;

        public LanPacketWriter(int capacity = 1500)
        {
            _buffer = new byte[Mathf.Max(16, capacity)];
        }

        public void Reset()
        {
            _position = 0;
        }

        private void Ensure(int extra)
        {
            int needed = _position + extra;
            if (needed <= _buffer.Length)
                return;
            int size = _buffer.Length;
            while (size < needed)
                size *= 2;
            Array.Resize(ref _buffer, size);
        }

        public void WriteByte(byte value)
        {
            Ensure(1);
            _buffer[_position++] = value;
        }

        public void WriteBool(bool value)
        {
            WriteByte(value ? (byte)1 : (byte)0);
        }

        public void WriteShort(short value)
        {
            Ensure(2);
            _buffer[_position++] = (byte)(value & 0xFF);
            _buffer[_position++] = (byte)((value >> 8) & 0xFF);
        }

        public void WriteInt(int value)
        {
            Ensure(4);
            _buffer[_position++] = (byte)(value & 0xFF);
            _buffer[_position++] = (byte)((value >> 8) & 0xFF);
            _buffer[_position++] = (byte)((value >> 16) & 0xFF);
            _buffer[_position++] = (byte)((value >> 24) & 0xFF);
        }

        public void WriteFloat(float value)
        {
            WriteInt(BitConverter.SingleToInt32Bits(value));
        }

        public void WriteVector3(Vector3 value)
        {
            WriteFloat(value.x);
            WriteFloat(value.y);
            WriteFloat(value.z);
        }

        public void WriteString(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                WriteShort(0);
                return;
            }
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            int length = Mathf.Min(bytes.Length, 240);
            WriteShort((short)length);
            Ensure(length);
            Array.Copy(bytes, 0, _buffer, _position, length);
            _position += length;
        }
    }

    public struct LanPacketReader
    {
        private readonly byte[] _buffer;
        private int _position;
        private readonly int _length;

        public int Position => _position;
        public int Remaining => _length - _position;

        public LanPacketReader(byte[] buffer, int length)
        {
            _buffer = buffer;
            _length = length;
            _position = 0;
        }

        private void Require(int count)
        {
            if (count < 0 || _position + count > _length)
                throw new InvalidOperationException("网络包长度不足");
        }

        public byte ReadByte()
        {
            Require(1);
            return _buffer[_position++];
        }

        public bool ReadBool()
        {
            return ReadByte() != 0;
        }

        public short ReadShort()
        {
            Require(2);
            short value = (short)(_buffer[_position] | (_buffer[_position + 1] << 8));
            _position += 2;
            return value;
        }

        public int ReadInt()
        {
            Require(4);
            int value = _buffer[_position] |
                        (_buffer[_position + 1] << 8) |
                        (_buffer[_position + 2] << 16) |
                        (_buffer[_position + 3] << 24);
            _position += 4;
            return value;
        }

        public float ReadFloat()
        {
            return BitConverter.Int32BitsToSingle(ReadInt());
        }

        public Vector3 ReadVector3()
        {
            float x = ReadFloat();
            float y = ReadFloat();
            float z = ReadFloat();
            return new Vector3(x, y, z);
        }

        public string ReadString()
        {
            int length = ReadShort() & 0xFFFF;
            if (length <= 0)
                return string.Empty;
            if (length > 240)
                throw new InvalidOperationException("网络包字符串过长");
            Require(length);
            string value = Encoding.UTF8.GetString(_buffer, _position, length);
            _position += length;
            return value;
        }
    }

    public static class LanProtocol
    {
        // 版本 8 增加武器无限弹药标志；新旧客户端必须明确拒绝混连。
        public const byte Version = 8;
        public const int DefaultPort = 7777;
        public const int MaxSnapshotEnemies = 8;
        public const int MaxSnapshotPickups = 8;
        public const int ReceiveBufferSize = 2048;

        public static void WriteHeader(LanPacketWriter writer, LanMessageType type)
        {
            writer.WriteByte((byte)type);
        }

        public static byte[] EncodeHello(byte version, byte heroIndex)
        {
            LanPacketWriter writer = new LanPacketWriter(8);
            WriteHeader(writer, LanMessageType.Hello);
            writer.WriteByte(version);
            writer.WriteByte(heroIndex);
            return Trim(writer);
        }

        public static bool TryReadHello(ref LanPacketReader reader, out byte version, out byte heroIndex)
        {
            version = 0;
            heroIndex = 0;
            if (reader.Remaining < 2)
                return false;
            version = reader.ReadByte();
            heroIndex = reader.ReadByte();
            return true;
        }

        public static byte[] EncodeWelcome(in LanWelcome welcome)
        {
            LanPacketWriter writer = new LanPacketWriter(24);
            WriteHeader(writer, LanMessageType.Welcome);
            writer.WriteByte(welcome.Version);
            writer.WriteByte(welcome.Slot);
            writer.WriteByte(welcome.HostHeroIndex);
            writer.WriteVector3(welcome.SpawnPosition);
            return Trim(writer);
        }

        public static bool TryReadWelcome(ref LanPacketReader reader, out LanWelcome welcome)
        {
            welcome = default;
            if (reader.Remaining < 15)
                return false;
            welcome.Version = reader.ReadByte();
            welcome.Slot = reader.ReadByte();
            welcome.HostHeroIndex = reader.ReadByte();
            welcome.SpawnPosition = reader.ReadVector3();
            return true;
        }

        public static byte[] EncodeReject(LanRejectCode code)
        {
            LanPacketWriter writer = new LanPacketWriter(4);
            WriteHeader(writer, LanMessageType.Reject);
            writer.WriteByte((byte)code);
            return Trim(writer);
        }

        public static bool TryReadReject(ref LanPacketReader reader, out LanRejectCode code)
        {
            code = LanRejectCode.None;
            if (reader.Remaining < 1)
                return false;
            code = (LanRejectCode)reader.ReadByte();
            return true;
        }

        public static byte[] EncodeEmpty(LanMessageType type)
        {
            LanPacketWriter writer = new LanPacketWriter(4);
            WriteHeader(writer, type);
            return Trim(writer);
        }

        public static byte[] EncodePlayerState(in LanPlayerStatePacket state)
        {
            LanPacketWriter writer = new LanPacketWriter(48);
            WriteHeader(writer, LanMessageType.PlayerState);
            writer.WriteVector3(state.Position);
            writer.WriteFloat(state.Yaw);
            writer.WriteFloat(state.Pitch);
            writer.WriteVector3(state.MoveDirection);
            writer.WriteBool(state.Crouching);
            return Trim(writer);
        }

        public static bool TryReadPlayerState(ref LanPacketReader reader, out LanPlayerStatePacket state)
        {
            state = default;
            if (reader.Remaining < 33)
                return false;
            state.Position = reader.ReadVector3();
            state.Yaw = reader.ReadFloat();
            state.Pitch = reader.ReadFloat();
            state.MoveDirection = reader.ReadVector3();
            state.Crouching = reader.ReadBool();
            return true;
        }

        public static byte[] EncodeFireRequest(in LanFireRequestPacket packet)
        {
            LanPacketWriter writer = new LanPacketWriter(40);
            WriteHeader(writer, LanMessageType.FireRequest);
            writer.WriteByte(packet.WeaponIndex);
            writer.WriteVector3(packet.Origin);
            writer.WriteVector3(packet.Direction);
            writer.WriteBool(packet.Aiming);
            return Trim(writer);
        }

        public static bool TryReadFireRequest(ref LanPacketReader reader, out LanFireRequestPacket packet)
        {
            packet = default;
            if (reader.Remaining < 26)
                return false;
            packet.WeaponIndex = reader.ReadByte();
            packet.Origin = reader.ReadVector3();
            packet.Direction = reader.ReadVector3();
            packet.Aiming = reader.ReadBool();
            return true;
        }

        public static byte[] EncodeByteMessage(LanMessageType type, byte value)
        {
            LanPacketWriter writer = new LanPacketWriter(4);
            WriteHeader(writer, type);
            writer.WriteByte(value);
            return Trim(writer);
        }

        public static bool TryReadByteMessage(ref LanPacketReader reader, out byte value)
        {
            value = 0;
            if (reader.Remaining < 1)
                return false;
            value = reader.ReadByte();
            return true;
        }

        public static byte[] EncodeAbilityRequest(in LanAbilityRequestPacket packet)
        {
            LanPacketWriter writer = new LanPacketWriter(20);
            WriteHeader(writer, LanMessageType.AbilityRequest);
            writer.WriteByte(packet.Slot);
            writer.WriteVector3(packet.DashDirection);
            return Trim(writer);
        }

        public static bool TryReadAbilityRequest(ref LanPacketReader reader, out LanAbilityRequestPacket packet)
        {
            packet = default;
            if (reader.Remaining < 13)
                return false;
            packet.Slot = reader.ReadByte();
            packet.DashDirection = reader.ReadVector3();
            return true;
        }

        public static byte[] EncodeGrenadeRequest(in LanGrenadeRequestPacket packet)
        {
            LanPacketWriter writer = new LanPacketWriter(20);
            WriteHeader(writer, LanMessageType.GrenadeRequest);
            writer.WriteVector3(packet.Direction);
            return Trim(writer);
        }

        public static bool TryReadGrenadeRequest(ref LanPacketReader reader, out LanGrenadeRequestPacket packet)
        {
            packet = default;
            if (reader.Remaining < 12)
                return false;
            packet.Direction = reader.ReadVector3();
            return true;
        }

        public static byte[] EncodeAbilityCast(byte slot, Vector3 dashDirection)
        {
            LanPacketWriter writer = new LanPacketWriter(20);
            WriteHeader(writer, LanMessageType.AbilityCast);
            writer.WriteByte(slot);
            writer.WriteVector3(dashDirection);
            return Trim(writer);
        }

        public static bool TryReadAbilityCast(ref LanPacketReader reader, out byte slot, out Vector3 dashDirection)
        {
            slot = 0;
            dashDirection = Vector3.zero;
            if (reader.Remaining < 13)
                return false;
            slot = reader.ReadByte();
            dashDirection = reader.ReadVector3();
            return true;
        }

        public static byte[] EncodeFeedback(in LanFeedbackPacket packet)
        {
            LanPacketWriter writer = new LanPacketWriter(32);
            WriteHeader(writer, LanMessageType.Feedback);
            writer.WriteInt(packet.Slot);
            writer.WriteBool(packet.Hit);
            writer.WriteBool(packet.Headshot);
            writer.WriteBool(packet.Killed);
            writer.WriteFloat(packet.Damage);
            writer.WriteVector3(packet.Point);
            return Trim(writer);
        }

        public static bool TryReadFeedback(ref LanPacketReader reader, out LanFeedbackPacket packet)
        {
            packet = default;
            if (reader.Remaining < 20)
                return false;
            packet.Slot = reader.ReadInt();
            packet.Hit = reader.ReadBool();
            packet.Headshot = reader.ReadBool();
            packet.Killed = reader.ReadBool();
            packet.Damage = reader.ReadFloat();
            packet.Point = reader.ReadVector3();
            return true;
        }

        public static byte[] EncodeNotice(string message)
        {
            LanPacketWriter writer = new LanPacketWriter(260);
            WriteHeader(writer, LanMessageType.NoticeMsg);
            writer.WriteString(message);
            return Trim(writer);
        }

        public static bool TryReadStringMessage(byte[] buffer, int length, LanMessageType expected,
            out string message)
        {
            message = string.Empty;
            if (length < 2)
                return false;
            LanPacketReader reader = new LanPacketReader(buffer, length);
            if ((LanMessageType)reader.ReadByte() != expected)
                return false;
            message = reader.ReadString();
            return true;
        }

        public static byte[] EncodeDisconnect(string reason)
        {
            LanPacketWriter writer = new LanPacketWriter(260);
            WriteHeader(writer, LanMessageType.DisconnectMsg);
            writer.WriteString(reason);
            return Trim(writer);
        }

        public static byte[] EncodeResult(in LanResultPacket result)
        {
            LanPacketWriter writer = new LanPacketWriter(32);
            WriteHeader(writer, LanMessageType.Result);
            writer.WriteBool(result.Victory);
            WriteStats(writer, result.Stats);
            return Trim(writer);
        }

        public static bool TryReadResult(ref LanPacketReader reader, out LanResultPacket result)
        {
            result = default;
            if (reader.Remaining < 26)
                return false;
            result.Victory = reader.ReadBool();
            result.Stats = ReadStats(ref reader);
            return true;
        }

        private static void WriteStats(LanPacketWriter writer, LanStatsSnapshot stats)
        {
            writer.WriteFloat(stats.ElapsedSeconds);
            writer.WriteInt(stats.Kills);
            writer.WriteInt(stats.ShotsFired);
            writer.WriteInt(stats.ShotsHit);
            writer.WriteFloat(stats.DamageDealt);
            writer.WriteByte(stats.WaveReached);
            writer.WriteInt(stats.BestKillChain);
        }

        private static LanStatsSnapshot ReadStats(ref LanPacketReader reader)
        {
            LanStatsSnapshot stats = default;
            stats.ElapsedSeconds = reader.ReadFloat();
            stats.Kills = reader.ReadInt();
            stats.ShotsFired = reader.ReadInt();
            stats.ShotsHit = reader.ReadInt();
            stats.DamageDealt = reader.ReadFloat();
            stats.WaveReached = reader.ReadByte();
            stats.BestKillChain = reader.ReadInt();
            return stats;
        }

        public static void WriteSnapshot(LanPacketWriter writer, LanSnapshot snapshot)
        {
            writer.Reset();
            WriteHeader(writer, LanMessageType.Snapshot);
            writer.WriteFloat(snapshot.ServerTime);
            writer.WriteInt(snapshot.ClientSlot);
            WritePlayer(writer, snapshot.Self);
            WritePlayer(writer, snapshot.HostPlayer);
            writer.WriteFloat(snapshot.Abilities.QRemaining);
            writer.WriteFloat(snapshot.Abilities.QDuration);
            writer.WriteFloat(snapshot.Abilities.ERemaining);
            writer.WriteFloat(snapshot.Abilities.EDuration);
            writer.WriteFloat(snapshot.Abilities.UltimateCharge);
            writer.WriteBool(snapshot.Abilities.UltimateActive);
            writer.WriteFloat(snapshot.Abilities.UltimateRemaining);
            writer.WriteByte(snapshot.Weapons.CurrentIndex);
            writer.WriteBool(snapshot.Weapons.Reloading);
            writer.WriteBool(snapshot.Weapons.InfiniteReserve);
            writer.WriteBool(snapshot.Weapons.InfiniteMagazine);
            writer.WriteFloat(snapshot.Weapons.ReloadRemaining);
            writer.WriteByte(snapshot.Weapons.UnlockedMask);
            writer.WriteInt(snapshot.Weapons.Magazine0);
            writer.WriteInt(snapshot.Weapons.Reserve0);
            writer.WriteInt(snapshot.Weapons.Magazine1);
            writer.WriteInt(snapshot.Weapons.Reserve1);
            writer.WriteInt(snapshot.Weapons.Magazine2);
            writer.WriteInt(snapshot.Weapons.Reserve2);
            writer.WriteInt(snapshot.Weapons.Magazine3);
            writer.WriteInt(snapshot.Weapons.Reserve3);
            writer.WriteInt(snapshot.Weapons.Magazine4);
            writer.WriteInt(snapshot.Weapons.Reserve4);
            writer.WriteByte(snapshot.Weapons.GrenadeCharges);
            writer.WriteFloat(snapshot.Weapons.GrenadeRechargeRemaining);
            writer.WriteShort(snapshot.Wave.WaveIndex);
            writer.WriteByte(snapshot.Wave.Phase);
            writer.WriteFloat(snapshot.Wave.PreparationRemaining);
            writer.WriteFloat(snapshot.Wave.WarningRemaining);
            writer.WriteBool(snapshot.Wave.WarningActive);
            writer.WriteByte(snapshot.Wave.WarningKind);
            writer.WriteVector3(snapshot.Wave.WarningPosition);
            writer.WriteInt(snapshot.Wave.RemainingEnemies);
            WriteStats(writer, snapshot.Stats);
            int enemyCount = Mathf.Clamp(snapshot.EnemyCount, 0, MaxSnapshotEnemies);
            writer.WriteByte((byte)enemyCount);
            for (int i = 0; i < enemyCount; i++)
            {
                LanEnemySnapshot enemy = snapshot.Enemies[i];
                writer.WriteInt(enemy.NetId);
                writer.WriteByte(enemy.Kind);
                writer.WriteVector3(enemy.Position);
                writer.WriteFloat(enemy.Yaw);
                writer.WriteFloat(enemy.Health);
                writer.WriteFloat(enemy.MaxHealth);
                writer.WriteByte(enemy.Flags);
                writer.WriteByte(enemy.SlowFraction);
                writer.WriteFloat(enemy.SlowRemaining);
            }
            int pickupCount = Mathf.Clamp(snapshot.PickupCount, 0, MaxSnapshotPickups);
            writer.WriteByte((byte)pickupCount);
            for (int i = 0; i < pickupCount; i++)
            {
                LanPickupSnapshot pickup = snapshot.Pickups[i];
                writer.WriteInt(pickup.NetId);
                writer.WriteByte(pickup.Kind);
                writer.WriteVector3(pickup.Position);
            }
        }

        private static void WritePlayer(LanPacketWriter writer, LanPlayerSnapshot player)
        {
            writer.WriteBool(player.Alive);
            writer.WriteFloat(player.Health);
            writer.WriteFloat(player.MaxHealth);
            writer.WriteFloat(player.Shield);
            writer.WriteFloat(player.MaxShield);
            writer.WriteFloat(player.TemporaryShield);
            writer.WriteFloat(player.TemporaryShieldRemaining);
            writer.WriteFloat(player.TemporaryHealth);
            writer.WriteFloat(player.TemporaryHealthRemaining);
            writer.WriteVector3(player.Position);
            writer.WriteFloat(player.Yaw);
            writer.WriteFloat(player.Pitch);
            writer.WriteVector3(player.DamageSource);
            writer.WriteByte(player.HeroIndex);
            writer.WriteByte(player.StatusFlags);
            writer.WriteFloat(player.KillPassiveRemaining);
            writer.WriteFloat(player.OverloadRemaining);
            writer.WriteFloat(player.HunterVisionRemaining);
            writer.WriteFloat(player.FortressFormRemaining);
            writer.WriteFloat(player.LifeOverloadRemaining);
        }

        private static LanPlayerSnapshot ReadPlayer(ref LanPacketReader reader)
        {
            LanPlayerSnapshot player = default;
            player.Alive = reader.ReadBool();
            player.Health = reader.ReadFloat();
            player.MaxHealth = reader.ReadFloat();
            player.Shield = reader.ReadFloat();
            player.MaxShield = reader.ReadFloat();
            player.TemporaryShield = reader.ReadFloat();
            player.TemporaryShieldRemaining = reader.ReadFloat();
            player.TemporaryHealth = reader.ReadFloat();
            player.TemporaryHealthRemaining = reader.ReadFloat();
            player.Position = reader.ReadVector3();
            player.Yaw = reader.ReadFloat();
            player.Pitch = reader.ReadFloat();
            player.DamageSource = reader.ReadVector3();
            player.HeroIndex = reader.ReadByte();
            player.StatusFlags = reader.ReadByte();
            player.KillPassiveRemaining = reader.ReadFloat();
            player.OverloadRemaining = reader.ReadFloat();
            player.HunterVisionRemaining = reader.ReadFloat();
            player.FortressFormRemaining = reader.ReadFloat();
            player.LifeOverloadRemaining = reader.ReadFloat();
            return player;
        }

        public static bool TryReadSnapshot(byte[] buffer, int length, LanSnapshot into)
        {
            try
            {
                LanPacketReader reader = new LanPacketReader(buffer, length);
                if ((LanMessageType)reader.ReadByte() != LanMessageType.Snapshot)
                    return false;
                into.ServerTime = reader.ReadFloat();
                into.ClientSlot = reader.ReadInt();
                into.Self = ReadPlayer(ref reader);
                into.HostPlayer = ReadPlayer(ref reader);
                into.Abilities.QRemaining = reader.ReadFloat();
                into.Abilities.QDuration = reader.ReadFloat();
                into.Abilities.ERemaining = reader.ReadFloat();
                into.Abilities.EDuration = reader.ReadFloat();
                into.Abilities.UltimateCharge = reader.ReadFloat();
                into.Abilities.UltimateActive = reader.ReadBool();
                into.Abilities.UltimateRemaining = reader.ReadFloat();
                into.Weapons.CurrentIndex = reader.ReadByte();
                into.Weapons.Reloading = reader.ReadBool();
                into.Weapons.InfiniteReserve = reader.ReadBool();
                into.Weapons.InfiniteMagazine = reader.ReadBool();
                into.Weapons.ReloadRemaining = reader.ReadFloat();
                into.Weapons.UnlockedMask = reader.ReadByte();
                into.Weapons.Magazine0 = reader.ReadInt();
                into.Weapons.Reserve0 = reader.ReadInt();
                into.Weapons.Magazine1 = reader.ReadInt();
                into.Weapons.Reserve1 = reader.ReadInt();
                into.Weapons.Magazine2 = reader.ReadInt();
                into.Weapons.Reserve2 = reader.ReadInt();
                into.Weapons.Magazine3 = reader.ReadInt();
                into.Weapons.Reserve3 = reader.ReadInt();
                into.Weapons.Magazine4 = reader.ReadInt();
                into.Weapons.Reserve4 = reader.ReadInt();
                into.Weapons.GrenadeCharges = reader.ReadByte();
                into.Weapons.GrenadeRechargeRemaining = reader.ReadFloat();
                into.Wave.WaveIndex = reader.ReadShort();
                into.Wave.Phase = reader.ReadByte();
                into.Wave.PreparationRemaining = reader.ReadFloat();
                into.Wave.WarningRemaining = reader.ReadFloat();
                into.Wave.WarningActive = reader.ReadBool();
                into.Wave.WarningKind = reader.ReadByte();
                into.Wave.WarningPosition = reader.ReadVector3();
                into.Wave.RemainingEnemies = reader.ReadInt();
                into.Stats = ReadStats(ref reader);
                int enemyCount = reader.ReadByte();
                if (enemyCount > MaxSnapshotEnemies)
                    return false;
                into.EnemyCount = enemyCount;
                for (int i = 0; i < enemyCount; i++)
                {
                    LanEnemySnapshot enemy = default;
                    enemy.NetId = reader.ReadInt();
                    enemy.Kind = reader.ReadByte();
                    enemy.Position = reader.ReadVector3();
                    enemy.Yaw = reader.ReadFloat();
                    enemy.Health = reader.ReadFloat();
                    enemy.MaxHealth = reader.ReadFloat();
                    enemy.Flags = reader.ReadByte();
                    enemy.SlowFraction = reader.ReadByte();
                    enemy.SlowRemaining = reader.ReadFloat();
                    into.Enemies[i] = enemy;
                }
                int pickupCount = reader.ReadByte();
                if (pickupCount > MaxSnapshotPickups)
                    return false;
                into.PickupCount = pickupCount;
                for (int i = 0; i < pickupCount; i++)
                {
                    LanPickupSnapshot pickup = default;
                    pickup.NetId = reader.ReadInt();
                    pickup.Kind = reader.ReadByte();
                    pickup.Position = reader.ReadVector3();
                    into.Pickups[i] = pickup;
                }
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public static byte[] Trim(LanPacketWriter writer)
        {
            byte[] result = new byte[writer.Length];
            Array.Copy(writer.Buffer, result, writer.Length);
            return result;
        }
    }
}
