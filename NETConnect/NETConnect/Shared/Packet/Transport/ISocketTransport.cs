using NETConnect.Shared.Packet.Headers;
using NETConnect.Shared.Peers;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;

namespace NETConnect.Shared.Packet.Transport;

public interface ISocketTransport : IAsyncDisposable
{
    public Peer Self { get; set; }
    public Guid PeerId => Self?.GetPeerId() ?? Guid.Empty;
    bool IsConnected { get; }
    EndPoint? RemoteEndPoint { get; }
    ChannelReader<ReceivedPacket<IPacketHeaderIdentifier>> Incoming { get; }

    Socket GetSocket();
    Task ConnectAsync(EndPoint endpoint, CancellationToken ct);
    //PacketEncoding? Encoding = default, PacketEncryption? Encryption = default, PacketRoute? Route = default, Guid? OriginPeerId = default, Guid? LastHopId = default, Guid? RecipientPeerId = default, byte TTL = 7, byte[]? Payload = default, CancellationToken? ct = default
    Task SendAsync(CancellationToken ct, byte[]? Payload = default, PacketType Type = PacketType.Data, PacketAction Action = PacketAction.NONE, PacketRoute? Route = default, Guid? RecipientPeerId = default);
    Task SendAsync(Guid PeerId, CancellationToken ct, byte[]? Payload = default, PacketType Type = PacketType.Data, PacketAction Action = PacketAction.NONE, PacketRoute? Route = default, Guid? RecipientPeerId = default);
    Task StartReceiveLoopAsync(CancellationToken ct);

    /// <summary>
    /// Relays the packet the same way it was received but slightly modified
    /// </summary>
    /// <param name="Packet"></param>
    /// <returns></returns>
    public async ValueTask<int> Forward(byte[] Packet)
    {
        var Socket = GetSocket();

        if(Socket is null) new InvalidOperationException("Socket is null");
        return await Socket.SendAsync(Packet);
    }



}
