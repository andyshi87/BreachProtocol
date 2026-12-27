using System;
using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;

namespace BreachProtocol
{
    public enum LanSocketEvent
    {
        None = 0,
        Connected = 1,
        Data = 2,
        Disconnected = 3
    }

    /// <summary>
    /// 对 Unity Transport 2.7.5 的薄封装。可靠消息走 ReliableSequencedPipelineStage，
    /// 快照走 Null 管线；收发复用同一块托管字节缓冲区，不产生每帧托管分配。
    /// </summary>
    public sealed class LanSocket : IDisposable
    {
        private NetworkDriver _driver;
        private NetworkPipeline _reliablePipeline;
        private NetworkConnection _clientConnection;
        private readonly byte[] _receiveBuffer = new byte[LanProtocol.ReceiveBufferSize];
        private int _receiveLength;

        public bool IsCreated => _driver.IsCreated;
        public bool HasReliablePipeline => _reliablePipeline != NetworkPipeline.Null;
        public bool HasClientConnection => _clientConnection.IsCreated;
        public byte[] ReceiveBuffer => _receiveBuffer;
        public int ReceiveLength => _receiveLength;

        public bool BeginHost(ushort port)
        {
            Dispose();
            _driver = NetworkDriver.Create();
            _reliablePipeline = _driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            NetworkEndpoint endpoint = NetworkEndpoint.AnyIpv4.WithPort(port);
            if (_driver.Bind(endpoint) != 0 || _driver.Listen() != 0)
            {
                Dispose();
                return false;
            }
            return true;
        }

        public bool BeginClient(string address, ushort port)
        {
            Dispose();
            if (string.IsNullOrWhiteSpace(address))
                return false;
            if (!NetworkEndpoint.TryParse(address.Trim(), port, out NetworkEndpoint endpoint))
                return false;
            _driver = NetworkDriver.Create();
            _reliablePipeline = _driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            _clientConnection = _driver.Connect(endpoint);
            if (!_clientConnection.IsCreated)
            {
                Dispose();
                return false;
            }
            return true;
        }

        public void Poll()
        {
            if (_driver.IsCreated)
                _driver.ScheduleUpdate().Complete();
        }

        public bool TryAccept(out NetworkConnection connection)
        {
            connection = default;
            if (!_driver.IsCreated)
                return false;
            connection = _driver.Accept();
            return connection.IsCreated;
        }

        public void Send(NetworkConnection connection, byte[] data, int length, bool reliable)
        {
            if (!_driver.IsCreated || !connection.IsCreated || data == null || length <= 0)
                return;
            if (length > LanProtocol.ReceiveBufferSize)
                return;
            int result;
            DataStreamWriter writer;
            if (reliable && _reliablePipeline != NetworkPipeline.Null)
                result = _driver.BeginSend(_reliablePipeline, connection, out writer);
            else
                result = _driver.BeginSend(NetworkPipeline.Null, connection, out writer);
            if (result != 0)
                return;
            for (int i = 0; i < length; i++)
                writer.WriteByte(data[i]);
            _driver.EndSend(writer);
        }

        public void SendClient(byte[] data, int length, bool reliable)
        {
            if (!_clientConnection.IsCreated)
                return;
            Send(_clientConnection, data, length, reliable);
        }

        public void DisconnectClient()
        {
            if (_driver.IsCreated && _clientConnection.IsCreated)
            {
                _driver.Disconnect(_clientConnection);
                _clientConnection = default;
            }
        }

        public LanSocketEvent Pop(out byte[] buffer, out int length)
        {
            buffer = _receiveBuffer;
            length = 0;
            if (!_driver.IsCreated || !_clientConnection.IsCreated)
                return LanSocketEvent.None;
            NetworkEvent.Type type = _clientConnection.PopEvent(_driver, out DataStreamReader reader);
            return HandleEvent(type, ref reader, out length);
        }

        public LanSocketEvent PopForConnection(NetworkConnection connection, out byte[] buffer, out int length)
        {
            buffer = _receiveBuffer;
            length = 0;
            if (!_driver.IsCreated || !connection.IsCreated)
                return LanSocketEvent.None;
            NetworkEvent.Type type = _driver.PopEventForConnection(connection, out DataStreamReader reader);
            return HandleEvent(type, ref reader, out length);
        }

        private LanSocketEvent HandleEvent(NetworkEvent.Type type, ref DataStreamReader reader, out int length)
        {
            length = 0;
            if (type == NetworkEvent.Type.Connect)
                return LanSocketEvent.Connected;
            if (type == NetworkEvent.Type.Disconnect)
                return LanSocketEvent.Disconnected;
            if (type != NetworkEvent.Type.Data)
                return LanSocketEvent.None;
            int streamLength = reader.Length;
            if (streamLength <= 0)
                return LanSocketEvent.None;
            length = Mathf.Min(streamLength, _receiveBuffer.Length);
            for (int i = 0; i < length; i++)
                _receiveBuffer[i] = reader.ReadByte();
            _receiveLength = length;
            return LanSocketEvent.Data;
        }

        public void Disconnect(NetworkConnection connection)
        {
            if (_driver.IsCreated && connection.IsCreated)
                _driver.Disconnect(connection);
        }

        public void Dispose()
        {
            if (_driver.IsCreated)
            {
                if (_clientConnection.IsCreated)
                {
                    _driver.Disconnect(_clientConnection);
                    _clientConnection = default;
                }
                _driver.ScheduleUpdate().Complete();
                _driver.Dispose();
            }
            _clientConnection = default;
            _receiveLength = 0;
            _reliablePipeline = NetworkPipeline.Null;
        }
    }
}
