/*
 * SPDX-FileCopyrightText: Copyright (주)매커스시스템즈
 * SPDX-License-Identifier: MIT
 */

using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

namespace MoaviDesk.Services;

/// <summary>
/// The RD Gateway's TLS as Windows sees it, for the RDP window's failure line: the control's gateway
/// tunnel (WinHTTP) fails with 0x80072F8F on a certificate Windows does not trust - a server's own
/// self-signed certificate, or one issued for another address - and says only "could not connect".
/// </summary>
internal static class GatewayTls
{
    public enum Result { Ok, Untrusted, NameMismatch, Unreachable }

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>What Windows thinks of the gateway's certificate (no data is sent past the TLS handshake).</summary>
    public static Result Check(string host, int port)
    {
        var errors = SslPolicyErrors.None;
        try { Handshake(host, port, e => errors = e); }
        catch { return Result.Unreachable; }
        if (errors.HasFlag(SslPolicyErrors.RemoteCertificateChainErrors)) { return Result.Untrusted; }
        if (errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch)) { return Result.NameMismatch; }
        return errors == SslPolicyErrors.None ? Result.Ok : Result.Untrusted;
    }

    /// <summary>The gateway's certificate, or null when it does not answer.</summary>
    public static X509Certificate2? Fetch(string host, int port)
    {
        try { return Handshake(host, port, _ => { }); }
        catch { return null; }
    }

    /// <summary>
    /// A self-signed certificate issued for this host into the current user's trusted roots. Windows asks
    /// the user to confirm and shows its thumbprint; a CA-issued or other-name certificate is refused here
    /// (that is the administrator's to fix).
    /// </summary>
    public static (bool Ok, string? Error) TrustSelfSigned(X509Certificate2? cert, string host)
    {
        if (cert is null) { return (false, L("RdpWhyGatewayDown")); }
        if (cert.SubjectName.RawData.AsSpan().SequenceEqual(cert.IssuerName.RawData) is false) { return (false, null); }
        if (!cert.MatchesHostname(host, allowWildcards: true, allowCommonName: true)
            && !string.Equals(cert.GetNameInfo(X509NameType.SimpleName, false), host, StringComparison.OrdinalIgnoreCase)) { return (false, L("RdpWhyGatewayName")); }
        try
        {
            using var store = new X509Store(StoreName.Root, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadWrite);
            store.Add(cert);     // Windows' own security warning: the user may say no
            return (true, null);
        }
        catch (System.Security.Cryptography.CryptographicException) { return (false, L("RdpTrustDeclined")); }
    }

    private static X509Certificate2 Handshake(string host, int port, Action<SslPolicyErrors> seen)
    {
        using var tcp = new TcpClient();
        if (!tcp.ConnectAsync(host, port).Wait(Timeout)) { throw new TimeoutException(); }
        X509Certificate2? got = null;
        using var ssl = new SslStream(tcp.GetStream(), false, (_, c, _, e) =>
        {
            if (c is not null) { got = new X509Certificate2(c); }
            seen(e);
            return true;     // only looked at: nothing is sent over it
        });
        if (!ssl.AuthenticateAsClientAsync(host).Wait(Timeout)) { throw new TimeoutException(); }
        return got ?? throw new InvalidOperationException();
    }
}
