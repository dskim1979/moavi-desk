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

    public enum Trust { Added, PinMismatch, NotSelfSigned, NameMismatch, Declined, Unreachable }

    /// <summary>Where the client notes the gateway certificates it put into the trusted roots
    /// (one "host:port thumbprint" per line): only those are ever taken out again.</summary>
    private static string RecordFile => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MOAVI Desk", "gateway-roots.txt");

    /// <summary>The certificate's SHA-256 as the client's pin is written (hex, upper case, no colons).</summary>
    public static string Sha256(X509Certificate2 cert)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(cert.RawData));

    /// <summary>
    /// A self-signed certificate issued for this host into the current user's trusted roots (Windows asks the
    /// user to confirm and shows its thumbprint), recorded; the one this client recorded before for this
    /// gateway (reissued, or the address moved) is taken out. A CA-issued or other-name certificate is
    /// refused here (that is the administrator's to fix).
    /// </summary>
    public static Trust TrustSelfSigned(X509Certificate2? cert, string host, int port)
    {
        if (cert is null) { return Trust.Unreachable; }
        if (!cert.SubjectName.RawData.AsSpan().SequenceEqual(cert.IssuerName.RawData)) { return Trust.NotSelfSigned; }
        if (!cert.MatchesHostname(host, allowWildcards: true, allowCommonName: true)
            && !string.Equals(cert.GetNameInfo(X509NameType.SimpleName, false), host, StringComparison.OrdinalIgnoreCase))
        {
            return Trust.NameMismatch;
        }
        var key = $"{host}:{port}".ToLowerInvariant();
        var records = ReadRecords();
        using var store = new X509Store(StoreName.Root, StoreLocation.CurrentUser);
        try
        {
            store.Open(OpenFlags.ReadWrite);
            if (store.Certificates.Find(X509FindType.FindByThumbprint, cert.Thumbprint, false).Count == 0)
            {
                store.Add(cert);     // Windows' own security warning: the user may say no
            }
        }
        catch (System.Security.Cryptography.CryptographicException) { return Trust.Declined; }
        if (records.TryGetValue(key, out var old) && !old.Equals(cert.Thumbprint, StringComparison.OrdinalIgnoreCase)
            && !records.Any(kv => kv.Key != key && kv.Value.Equals(old, StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                foreach (var c in store.Certificates.Find(X509FindType.FindByThumbprint, old, false)) { store.Remove(c); }
            }
            catch (System.Security.Cryptography.CryptographicException) { /* said no to removing it: it stays */ }
        }
        records[key] = cert.Thumbprint;
        WriteRecords(records);
        return Trust.Added;
    }

    private static Dictionary<string, string> ReadRecords()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var line in File.ReadAllLines(RecordFile))
            {
                var parts = line.Split(' ', 2, StringSplitOptions.TrimEntries);
                if (parts.Length == 2 && parts[0].Length > 0) { d[parts[0]] = parts[1]; }
            }
        }
        catch { /* none yet */ }
        return d;
    }

    private static void WriteRecords(Dictionary<string, string> d)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(RecordFile)!);
            File.WriteAllLines(RecordFile, d.Select(kv => $"{kv.Key} {kv.Value}"));
        }
        catch { /* the next change then leaves the old one in place */ }
    }

    /// <summary>The line for a trust that did not happen.</summary>
    public static string Why(Trust t) => t switch
    {
        Trust.PinMismatch => L("RdpWhyGatewayPin"),
        Trust.NameMismatch => L("RdpWhyGatewayName"),
        Trust.NotSelfSigned => L("RdpTrustNotSelfSigned"),
        Trust.Declined => L("RdpTrustDeclined"),
        Trust.Unreachable => L("RdpWhyGatewayDown"),
        _ => L("RdpWhyGatewayCert"),
    };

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
