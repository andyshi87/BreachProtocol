using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using NUnit.Framework;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class LanLoopbackPlayModeTests
    {
        private LanSocket _host;
        private LanSocket _client;

        [TearDown]
        public void 清理传输()
        {
            if (_host != null)
                _host.Dispose();
            if (_client != null)
                _client.Dispose();
            _host = null;
            _client = null;
        }

        [UnityTest]
        public IEnumerator 本机回环可完成连接与可靠消息往返()
        {
            ushort port = ReserveUdpPort();
            _host = new LanSocket();
            _client = new LanSocket();
            Assert.That(_host.BeginHost(port), Is.True, "主机应能监听本机测试端口");
            Assert.That(_client.BeginClient("127.0.0.1", port), Is.True, "客户端应能创建连接");

            NetworkConnection accepted = default;
            bool connected = false;
            bool helloReceived = false;
            bool welcomeReceived = false;
            float deadline = Time.realtimeSinceStartup + 5f;
            byte[] hello = LanProtocol.EncodeHello(LanProtocol.Version, 2);
            LanWelcome welcomeData = new LanWelcome
            {
                Version = LanProtocol.Version,
                Slot = 1,
                HostHeroIndex = 0,
                SpawnPosition = new Vector3(2.6f, 0.05f, -15.2f)
            };
            byte[] welcome = LanProtocol.EncodeWelcome(in welcomeData);

            while (!welcomeReceived && Time.realtimeSinceStartup < deadline)
            {
                _host.Poll();
                _client.Poll();
                while (_host.TryAccept(out NetworkConnection connection))
                {
                    accepted = connection;
                }

                if (accepted.IsCreated)
                {
                    while (true)
                    {
                        LanSocketEvent hostEvent = _host.PopForConnection(accepted, out byte[] hostBuffer,
                            out int hostLength);
                        if (hostEvent == LanSocketEvent.None)
                            break;
                        if (hostEvent != LanSocketEvent.Data || hostLength < 3)
                            continue;
                        LanPacketReader reader = new LanPacketReader(hostBuffer, hostLength);
                        if ((LanMessageType)reader.ReadByte() != LanMessageType.Hello)
                            continue;
                        Assert.That(LanProtocol.TryReadHello(ref reader, out byte version, out byte hero), Is.True);
                        Assert.That(version, Is.EqualTo(LanProtocol.Version));
                        Assert.That(hero, Is.EqualTo((byte)2));
                        helloReceived = true;
                        _host.Send(accepted, welcome, welcome.Length, true);
                    }
                }

                while (true)
                {
                    LanSocketEvent clientEvent = _client.Pop(out byte[] clientBuffer, out int clientLength);
                    if (clientEvent == LanSocketEvent.None)
                        break;
                    if (clientEvent == LanSocketEvent.Connected)
                    {
                        connected = true;
                        _client.SendClient(hello, hello.Length, true);
                    }
                    else if (clientEvent == LanSocketEvent.Data && clientLength > 1)
                    {
                        LanPacketReader reader = new LanPacketReader(clientBuffer, clientLength);
                        if ((LanMessageType)reader.ReadByte() != LanMessageType.Welcome)
                            continue;
                        Assert.That(LanProtocol.TryReadWelcome(ref reader, out LanWelcome decoded), Is.True);
                        Assert.That(decoded.HostHeroIndex, Is.EqualTo((byte)0));
                        Assert.That(decoded.Slot, Is.EqualTo((byte)1));
                        welcomeReceived = true;
                    }
                }
                yield return null;
            }

            Assert.That(connected, Is.True, "客户端应收到 Connected 事件");
            Assert.That(accepted.IsCreated, Is.True, "主机应接受回环连接");
            Assert.That(helloReceived, Is.True, "主机应收到可靠 Hello");
            Assert.That(welcomeReceived, Is.True, "客户端应收到可靠 Welcome");
        }

        private static ushort ReserveUdpPort()
        {
            using (UdpClient probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                int port = ((IPEndPoint)probe.Client.LocalEndPoint).Port;
                return (ushort)port;
            }
        }
    }
}
