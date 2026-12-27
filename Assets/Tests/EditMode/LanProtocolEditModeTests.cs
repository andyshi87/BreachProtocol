using System;
using BreachProtocol.Core;
using NUnit.Framework;
using UnityEngine;

namespace BreachProtocol.Tests.EditMode
{
    public sealed class LanProtocolEditModeTests
    {
        [Test]
        public void 握手与拒绝消息可往返()
        {
            Assert.That(LanProtocol.Version, Is.EqualTo(8),
                "快照包含无限弹药标志，协议版本必须同步升级");
            byte[] hello = LanProtocol.EncodeHello(LanProtocol.Version, 3);
            Assert.That((LanMessageType)hello[0], Is.EqualTo(LanMessageType.Hello));
            LanPacketReader reader = new LanPacketReader(hello, hello.Length);
            Assert.That((LanMessageType)reader.ReadByte(), Is.EqualTo(LanMessageType.Hello));
            Assert.That(LanProtocol.TryReadHello(ref reader, out byte version, out byte hero), Is.True);
            Assert.That(version, Is.EqualTo(LanProtocol.Version));
            Assert.That(hero, Is.EqualTo((byte)3));

            LanWelcome welcome = new LanWelcome
            {
                Version = LanProtocol.Version,
                Slot = 1,
                HostHeroIndex = 2,
                SpawnPosition = new Vector3(2.6f, 0.05f, -15.2f)
            };
            byte[] welcomeBytes = LanProtocol.EncodeWelcome(in welcome);
            reader = new LanPacketReader(welcomeBytes, welcomeBytes.Length);
            reader.ReadByte();
            Assert.That(LanProtocol.TryReadWelcome(ref reader, out LanWelcome decoded), Is.True);
            Assert.That(decoded.Slot, Is.EqualTo(1));
            Assert.That(decoded.HostHeroIndex, Is.EqualTo(2));
            Assert.That(decoded.SpawnPosition, Is.EqualTo(welcome.SpawnPosition));

            byte[] reject = LanProtocol.EncodeReject(LanRejectCode.RoomFull);
            reader = new LanPacketReader(reject, reject.Length);
            reader.ReadByte();
            Assert.That(LanProtocol.TryReadReject(ref reader, out LanRejectCode code), Is.True);
            Assert.That(code, Is.EqualTo(LanRejectCode.RoomFull));
        }

        [Test]
        public void 玩家状态与武器请求可往返()
        {
            LanPlayerStatePacket state = new LanPlayerStatePacket
            {
                Position = new Vector3(-3.25f, 0.05f, 6.5f),
                Yaw = 128.5f,
                Pitch = -32.25f,
                MoveDirection = new Vector3(0.6f, 0f, -0.8f),
                Crouching = true
            };
            byte[] bytes = LanProtocol.EncodePlayerState(in state);
            LanPacketReader reader = new LanPacketReader(bytes, bytes.Length);
            reader.ReadByte();
            Assert.That(LanProtocol.TryReadPlayerState(ref reader, out LanPlayerStatePacket decoded), Is.True);
            Assert.That(decoded.Position, Is.EqualTo(state.Position));
            Assert.That(decoded.Yaw, Is.EqualTo(state.Yaw));
            Assert.That(decoded.Pitch, Is.EqualTo(state.Pitch));
            Assert.That(decoded.MoveDirection, Is.EqualTo(state.MoveDirection));
            Assert.That(decoded.Crouching, Is.True);

            LanFireRequestPacket fire = new LanFireRequestPacket
            {
                WeaponIndex = 1,
                Origin = new Vector3(1f, 1.6f, 2f),
                Direction = new Vector3(0f, 0f, 1f),
                Aiming = true
            };
            bytes = LanProtocol.EncodeFireRequest(in fire);
            reader = new LanPacketReader(bytes, bytes.Length);
            reader.ReadByte();
            Assert.That(LanProtocol.TryReadFireRequest(ref reader, out LanFireRequestPacket decodedFire), Is.True);
            Assert.That(decodedFire.WeaponIndex, Is.EqualTo((byte)1));
            Assert.That(decodedFire.Origin, Is.EqualTo(fire.Origin));
            Assert.That(decodedFire.Aiming, Is.True);

            LanAbilityRequestPacket ability = new LanAbilityRequestPacket
            {
                Slot = 1,
                DashDirection = new Vector3(0.7f, 0f, 0.7f)
            };
            bytes = LanProtocol.EncodeAbilityRequest(in ability);
            reader = new LanPacketReader(bytes, bytes.Length);
            reader.ReadByte();
            Assert.That(LanProtocol.TryReadAbilityRequest(ref reader, out LanAbilityRequestPacket decodedAbility), Is.True);
            Assert.That(decodedAbility.Slot, Is.EqualTo((byte)1));
            Assert.That(decodedAbility.DashDirection, Is.EqualTo(ability.DashDirection));

            LanGrenadeRequestPacket grenade = new LanGrenadeRequestPacket
            {
                Direction = new Vector3(-0.2f, 0.15f, 0.97f)
            };
            bytes = LanProtocol.EncodeGrenadeRequest(in grenade);
            reader = new LanPacketReader(bytes, bytes.Length);
            reader.ReadByte();
            Assert.That(LanProtocol.TryReadGrenadeRequest(ref reader, out LanGrenadeRequestPacket decodedGrenade), Is.True);
            Assert.That(decodedGrenade.Direction, Is.EqualTo(grenade.Direction));
        }

        [Test]
        public void 快照数组与统计可完整往返()
        {
            LanSnapshot source = new LanSnapshot
            {
                ServerTime = 42.5f,
                ClientSlot = 1,
                Self = new LanPlayerSnapshot
                {
                    Alive = true,
                    Health = 120f,
                    MaxHealth = 150f,
                    Shield = 0f,
                    Position = new Vector3(2.6f, 0.05f, -12f),
                    Yaw = 30f,
                    Pitch = 5f,
                    DamageSource = new Vector3(1f, 0f, 2f),
                    HeroIndex = 3,
                    StatusFlags = 10,
                    KillPassiveRemaining = 2.5f,
                    OverloadRemaining = 8.2f,
                    FortressFormRemaining = 6.4f
                },
                HostPlayer = new LanPlayerSnapshot
                {
                    Alive = true,
                    Health = 150f,
                    MaxHealth = 150f,
                    Position = new Vector3(0f, 0.05f, -15.2f),
                    HeroIndex = 1
                },
                Abilities = new LanAbilitySnapshot
                {
                    QRemaining = 4.5f,
                    QDuration = 10f,
                    ERemaining = 0f,
                    EDuration = 6f,
                    UltimateCharge = 63.5f,
                    UltimateActive = false
                },
                Weapons = new LanWeaponSnapshot
                {
                    CurrentIndex = 1,
                    UnlockedMask = 0b11111,
                    Reloading = true,
                    InfiniteReserve = true,
                    InfiniteMagazine = true,
                    ReloadRemaining = 0.75f,
                    Magazine0 = 21,
                    Reserve0 = 100,
                    Magazine1 = 7,
                    Reserve1 = 30,
                    Magazine2 = 4,
                    Reserve2 = 21,
                    Magazine3 = 2,
                    Reserve3 = 14,
                    Magazine4 = 3,
                    Reserve4 = 18,
                    GrenadeCharges = 1,
                    GrenadeRechargeRemaining = 7.25f
                },
                Wave = new LanWaveSnapshot
                {
                    WaveIndex = 2,
                    Phase = (byte)WavePhase.Fighting,
                    PreparationRemaining = 0f,
                    WarningRemaining = 0.6f,
                    WarningActive = true,
                    WarningKind = (byte)EnemyKind.Heavy,
                    WarningPosition = new Vector3(-10f, 0f, 15f),
                    RemainingEnemies = 5
                },
                Stats = new LanStatsSnapshot
                {
                    ElapsedSeconds = 95.2f,
                    Kills = 12,
                    ShotsFired = 180,
                    ShotsHit = 90,
                    DamageDealt = 1840.5f,
                    WaveReached = 3,
                    BestKillChain = 5
                },
                EnemyCount = 2,
                PickupCount = 2
            };
            source.Enemies[0] = new LanEnemySnapshot
            {
                NetId = 7,
                Kind = (byte)EnemyKind.Rifleman,
                Position = new Vector3(5f, 0f, 8f),
                Yaw = 120f,
                Health = 88f,
                MaxHealth = 120f,
                Flags = 3,
                SlowFraction = 35,
                SlowRemaining = 1.2f
            };
            source.Enemies[1] = new LanEnemySnapshot
            {
                NetId = 9,
                Kind = (byte)EnemyKind.Heavy,
                Position = new Vector3(-6f, 0f, 12f),
                Yaw = 245f,
                Health = 300f,
                MaxHealth = 300f,
                Flags = 4
            };
            source.Pickups[0] = new LanPickupSnapshot
            {
                NetId = 2,
                Kind = (byte)PickupKind.Medical,
                Position = new Vector3(-8f, 0.4f, 1f)
            };
            source.Pickups[1] = new LanPickupSnapshot
            {
                NetId = 4,
                Kind = (byte)PickupKind.Ammo,
                Position = new Vector3(8f, 0.4f, -8f)
            };

            LanPacketWriter writer = new LanPacketWriter();
            LanProtocol.WriteSnapshot(writer, source);
            Assert.That(writer.Length, Is.LessThanOrEqualTo(LanProtocol.ReceiveBufferSize));
            LanSnapshot target = new LanSnapshot();
            Assert.That(LanProtocol.TryReadSnapshot(writer.Buffer, writer.Length, target), Is.True);
            Assert.That(target.ServerTime, Is.EqualTo(42.5f));
            Assert.That(target.Self.Health, Is.EqualTo(120f));
            Assert.That(target.Self.HeroIndex, Is.EqualTo((byte)3));
            Assert.That(target.Self.StatusFlags, Is.EqualTo((byte)10));
            Assert.That(target.Self.OverloadRemaining, Is.EqualTo(8.2f));
            Assert.That(target.Self.FortressFormRemaining, Is.EqualTo(6.4f));
            Assert.That(target.HostPlayer.HeroIndex, Is.EqualTo((byte)1));
            Assert.That(target.Abilities.UltimateCharge, Is.EqualTo(63.5f));
            Assert.That(target.Weapons.CurrentIndex, Is.EqualTo((byte)1));
            Assert.That(target.Weapons.UnlockedMask, Is.EqualTo((byte)0b11111));
            Assert.That(target.Weapons.Reloading, Is.True);
            Assert.That(target.Weapons.InfiniteReserve, Is.True);
            Assert.That(target.Weapons.InfiniteMagazine, Is.True);
            Assert.That(target.Weapons.Magazine2, Is.EqualTo(4));
            Assert.That(target.Weapons.Reserve2, Is.EqualTo(21));
            Assert.That(target.Weapons.Magazine3, Is.EqualTo(2));
            Assert.That(target.Weapons.Reserve3, Is.EqualTo(14));
            Assert.That(target.Weapons.Magazine4, Is.EqualTo(3));
            Assert.That(target.Weapons.Reserve4, Is.EqualTo(18));
            Assert.That(target.Weapons.GrenadeCharges, Is.EqualTo((byte)1));
            Assert.That(target.Weapons.GrenadeRechargeRemaining, Is.EqualTo(7.25f));
            Assert.That(target.Wave.WaveIndex, Is.EqualTo((short)2));
            Assert.That(target.Wave.WarningActive, Is.True);
            Assert.That(target.Wave.WarningPosition, Is.EqualTo(source.Wave.WarningPosition));
            Assert.That(target.Stats.Kills, Is.EqualTo(12));
            Assert.That(target.Stats.WaveReached, Is.EqualTo((byte)3));
            Assert.That(target.Stats.BestKillChain, Is.EqualTo(5));
            Assert.That(target.EnemyCount, Is.EqualTo(2));
            Assert.That(target.Enemies[0].NetId, Is.EqualTo(7));
            Assert.That(target.Enemies[0].SlowFraction, Is.EqualTo((byte)35));
            Assert.That(target.Enemies[1].Flags, Is.EqualTo((byte)4));
            Assert.That(target.PickupCount, Is.EqualTo(2));
            Assert.That(target.Pickups[1].NetId, Is.EqualTo(4));
            Assert.That(target.Pickups[1].Position, Is.EqualTo(source.Pickups[1].Position));
        }

        [Test]
        public void 反馈结算与断线字符串可往返()
        {
            LanFeedbackPacket feedback = new LanFeedbackPacket
            {
                Slot = 1,
                Hit = true,
                Headshot = true,
                Killed = false,
                Damage = 56f,
                Point = new Vector3(1.2f, 1.7f, 9.5f)
            };
            byte[] bytes = LanProtocol.EncodeFeedback(in feedback);
            LanPacketReader reader = new LanPacketReader(bytes, bytes.Length);
            reader.ReadByte();
            Assert.That(LanProtocol.TryReadFeedback(ref reader, out LanFeedbackPacket decodedFeedback), Is.True);
            Assert.That(decodedFeedback.Headshot, Is.True);
            Assert.That(decodedFeedback.Damage, Is.EqualTo(56f));
            Assert.That(decodedFeedback.Point, Is.EqualTo(feedback.Point));

            LanResultPacket result = new LanResultPacket
            {
                Victory = true,
                Stats = new LanStatsSnapshot
                {
                    ElapsedSeconds = 180f,
                    Kills = 28,
                    ShotsFired = 400,
                    ShotsHit = 260,
                    DamageDealt = 5200f,
                    WaveReached = 5
                }
            };
            bytes = LanProtocol.EncodeResult(in result);
            reader = new LanPacketReader(bytes, bytes.Length);
            reader.ReadByte();
            Assert.That(LanProtocol.TryReadResult(ref reader, out LanResultPacket decodedResult), Is.True);
            Assert.That(decodedResult.Victory, Is.True);
            Assert.That(decodedResult.Stats.Kills, Is.EqualTo(28));
            Assert.That(decodedResult.Stats.ShotsHit, Is.EqualTo(260));

            string reason = "主机已离开房间";
            bytes = LanProtocol.EncodeDisconnect(reason);
            Assert.That(LanProtocol.TryReadStringMessage(bytes, bytes.Length, LanMessageType.DisconnectMsg,
                out string decodedReason), Is.True);
            Assert.That(decodedReason, Is.EqualTo(reason));
        }

        [Test]
        public void 客户端血量快照裁剪越界值()
        {
            HealthState health = new HealthState();
            health.Reset(150f, 40f);
            health.RestoreSnapshot(150f, 999f, 40f, -20f, -5f, -1f, -3f, -1f);
            Assert.That(health.Health, Is.EqualTo(150f));
            Assert.That(health.Shield, Is.Zero);
            Assert.That(health.TemporaryShield, Is.Zero);
            Assert.That(health.TemporaryHealth, Is.Zero);
            Assert.That(health.TemporaryShieldRemaining, Is.Zero);
            Assert.That(health.TemporaryHealthRemaining, Is.Zero);

            health.RestoreSnapshot(150f, 0f, 40f, 40f, 50f, 2f, 60f, 3f);
            Assert.That(health.IsDead, Is.True);
            Assert.That(health.TemporaryShield, Is.EqualTo(50f));
            Assert.That(health.TemporaryHealth, Is.EqualTo(60f));
        }

        [Test]
        public void 非法快照类型与缺失长度被拒绝()
        {
            LanSnapshot target = new LanSnapshot();
            byte[] wrong = LanProtocol.EncodeHello(LanProtocol.Version, 0);
            Assert.That(LanProtocol.TryReadSnapshot(wrong, wrong.Length, target), Is.False);
            byte[] tiny = { (byte)LanMessageType.Snapshot, 0, 0 };
            Assert.That(LanProtocol.TryReadSnapshot(tiny, tiny.Length, target), Is.False);
        }

        [Test]
        public void 满敌人满拾取与五把武器的最大快照不超过接收缓冲区()
        {
            LanSnapshot source = new LanSnapshot
            {
                ServerTime = 30f,
                Self = new LanPlayerSnapshot { Alive = true, Health = 150f, MaxHealth = 150f },
                HostPlayer = new LanPlayerSnapshot { Alive = true, Health = 150f, MaxHealth = 150f },
                Weapons = new LanWeaponSnapshot
                {
                    CurrentIndex = 3,
                    UnlockedMask = 0b11111,
                    Magazine0 = 30,
                    Reserve0 = 120,
                    Magazine1 = 12,
                    Reserve1 = 48,
                    Magazine2 = 6,
                    Reserve2 = 24,
                    Magazine3 = 4,
                    Reserve3 = 20,
                    Magazine4 = 5,
                    Reserve4 = 30,
                    GrenadeCharges = 2
                },
                EnemyCount = LanProtocol.MaxSnapshotEnemies,
                PickupCount = LanProtocol.MaxSnapshotPickups
            };
            for (int i = 0; i < LanProtocol.MaxSnapshotEnemies; i++)
            {
                source.Enemies[i] = new LanEnemySnapshot
                {
                    NetId = i + 1,
                    Kind = (byte)EnemyKind.Boss,
                    Position = new Vector3(i, 0f, -i),
                    Yaw = 180f,
                    Health = 1100f,
                    MaxHealth = 1100f,
                    Flags = 7,
                    SlowFraction = 35,
                    SlowRemaining = 2f
                };
            }
            for (int i = 0; i < LanProtocol.MaxSnapshotPickups; i++)
            {
                source.Pickups[i] = new LanPickupSnapshot
                {
                    NetId = i + 1,
                    Kind = (byte)(i % 4),
                    Position = new Vector3(-i, 0.4f, i)
                };
            }

            LanPacketWriter writer = new LanPacketWriter();
            LanProtocol.WriteSnapshot(writer, source);

            Assert.That(writer.Length, Is.LessThanOrEqualTo(LanProtocol.ReceiveBufferSize));
            LanSnapshot target = new LanSnapshot();
            Assert.That(LanProtocol.TryReadSnapshot(writer.Buffer, writer.Length, target), Is.True);
            Assert.That(target.EnemyCount, Is.EqualTo(LanProtocol.MaxSnapshotEnemies));
            Assert.That(target.PickupCount, Is.EqualTo(LanProtocol.MaxSnapshotPickups));
            Assert.That(target.Weapons.Magazine3, Is.EqualTo(4));
            Assert.That(target.Weapons.Reserve3, Is.EqualTo(20));
            Assert.That(target.Weapons.Magazine4, Is.EqualTo(5));
            Assert.That(target.Weapons.Reserve4, Is.EqualTo(30));
            Assert.That(target.Weapons.GrenadeCharges, Is.EqualTo((byte)2));
        }
    }
}
