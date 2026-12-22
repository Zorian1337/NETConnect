using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace NETConnect.Shared.Packet.Transport.Security;

/// <summary>
/// Each connection gets one of these "Authenticated Sessions", Stores information about the remote peer, and the shared secret for encryption/decryption
/// </summary>
public sealed class AuthenticatedSession : IDisposable
{
    // this class should probably store a reference to each protocol so it can be use easily bounced back to, rather than just having lookup via peerid.

    public Guid PeerId { get; set; } // maybe make this public and lookup auth based on id.
    
    public bool IsAuthenticating => Secret is null;
    public bool IsAuthenticated => Secret is not null;




    public ReadOnlyMemory<byte> remoteIdentityKey { get; set; }
    public ReadOnlyMemory<byte> remotePublicKey { get; set; }
    public ReadOnlyMemory<byte> remoteSignature { get; set; }
    private byte[]? Secret;
    public DateTimeOffset ConnectedAt { get; set; }
    //public DateTime AuthenticatedAt { get; set; }

    public AuthenticatedSession(byte[] remoteIdentityKey, byte[] remotePublicKey, byte[] remoteSignature, byte[] secret, DateTime connectedAt) //, DateTime authenticatedAt
    {
        this.remoteIdentityKey = remoteIdentityKey;
        this.remotePublicKey = remotePublicKey;
        this.remoteSignature = remoteSignature;
        Secret = secret;
        ConnectedAt = connectedAt;
        //AuthenticatedAt = authenticatedAt;
    }

    public void Dispose()
    {
        if (Secret is not null)
        {
            CryptographicOperations.ZeroMemory(Secret);
            Secret = null;
        }
    }
}
