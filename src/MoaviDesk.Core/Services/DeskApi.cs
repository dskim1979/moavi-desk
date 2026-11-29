/*
 * SPDX-FileCopyrightText: Copyright (주)매커스시스템즈
 * SPDX-License-Identifier: MIT
 */

using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MoaviDesk.Services;

/// <summary>A desktop the signed-in user holds (GET /api/vlab/me/desktops).</summary>
internal sealed class DeskInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Pool { get; set; } = "";
    public string State { get; set; } = "";
    public string? Os { get; set; }
    public DeskSpec? Spec { get; set; }
    public List<string> Protocols { get; set; } = [];
    /// <summary>Who is signed in right now (guest agent); null when it cannot be told.</summary>
    [JsonPropertyName("signed_in")] public List<SignedInUser>? SignedIn { get; set; }
    [JsonPropertyName("last_connected")] public string? LastConnected { get; set; }
    [JsonPropertyName("pool_type")] public string? PoolType { get; set; }
    public List<DeskResource>? Resources { get; set; }
    public DeskPolicy? Policy { get; set; }
    public DeskStorage? Storage { get; set; }
}

internal sealed class SignedInUser
{
    public string User { get; set; } = "";
    public string? Domain { get; set; }
    [JsonPropertyName("login_time")] public double? LoginTime { get; set; }
}

internal sealed class DeskResource
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
}

internal sealed class DeskPolicy
{
    public string? Clipboard { get; set; }
    [JsonPropertyName("allow_power")] public bool AllowPower { get; set; } = true;
    [JsonPropertyName("screen_thumbnail")] public bool? ScreenThumbnail { get; set; }
    // what may pass to the desktop (the pool's switches); the user can leave any of them out
    [JsonPropertyName("client_drives")] public bool? ClientDrives { get; set; }
    [JsonPropertyName("client_printers")] public bool? ClientPrinters { get; set; }
    [JsonPropertyName("usb_redirect")] public bool? UsbRedirect { get; set; }
    // the pool signs its Windows desktops in by itself (자동 로그인): the client arms it ahead
    [JsonPropertyName("desktop_sso")] public bool? DesktopSso { get; set; }
}

/// <summary>공유 저장소: the user's folders on the pool's NAS (home / project / scratch).</summary>
internal sealed class DeskStorage
{
    public string Kind { get; set; } = "";
    public Dictionary<string, StorageFolder> Folders { get; set; } = [];
    public bool? Ok { get; set; }
}

internal sealed class StorageFolder
{
    public string? Linux { get; set; }
    public string? Windows { get; set; }
    [JsonPropertyName("quota_gb")] public double? QuotaGb { get; set; }
}

/// <summary>A card, USB device or desktop the user has on loan (GET /api/vlab/me/leases).</summary>
internal sealed class LeaseInfo
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    [JsonPropertyName("ends_at")] public string? EndsAt { get; set; }
    public string? Desktop { get; set; }
}

/// <summary>A notice from the administrators (GET /api/vlab/banners).</summary>
internal sealed class BannerInfo
{
    public string Id { get; set; } = "";
    public string Text { get; set; } = "";
    public string Severity { get; set; } = "info";
}

internal sealed class DeskSpec
{
    public int? Cpu { get; set; }
    [JsonPropertyName("memory_gb")] public double? MemoryGb { get; set; }
    public string? Gpu { get; set; }
}

/// <summary>POST /api/vlab/desktops/&lt;id&gt;/connect: vnc → ws_path + password, spice → a .vv file,
/// rdp → an .rdp file (the pool policy's clipboard, drives, printers; H.264 · UDP chosen by mstsc).</summary>
internal sealed class ConnectInfo
{
    public string Type { get; set; } = "";
    [JsonPropertyName("ws_path")] public string? WsPath { get; set; }
    public string? Password { get; set; }
    public string? Vv { get; set; }
    public string? Rdp { get; set; }
    public string? Filename { get; set; }
    [JsonPropertyName("session_id")] public string SessionId { get; set; } = "";
    /// <summary>"warpgate" when the .rdp goes through the Warpgate bastion (single-use ticket as the
    /// user name, no password); null for the direct / RD Gateway file.</summary>
    public string? Via { get; set; }
    /// <summary>The desktop's own RDP certificate (the engine reads it in the desktop): remembered before
    /// the connect, so Windows does not stop at "the identity of the remote computer cannot be verified".</summary>
    [JsonPropertyName("rdp_cert")] public RdpCertInfo? RdpCert { get; set; }
}

internal sealed class RdpCertInfo
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 3389;
    public string Sha1 { get; set; } = "";
    /// <summary>What Windows keeps for "don't ask me again" (CertHash): the SHA-256 of the certificate.</summary>
    public string Sha256 { get; set; } = "";
}

/// <summary>GET /api/vlab/me/ssh-config: researcher native SSH through Warpgate. Each entry is one
/// ~/.ssh/config Host block (User &lt;wguser&gt;:&lt;target&gt;; Warpgate is not a jump host).</summary>
internal sealed class SshConfigResult
{
    public bool Enabled { get; set; }
    [JsonPropertyName("warpgate_host")] public string? WarpgateHost { get; set; }
    [JsonPropertyName("ssh_port")] public int SshPort { get; set; }
    public string? Login { get; set; }
    public List<SshConfigEntry> Entries { get; set; } = [];
    [JsonPropertyName("managed_block")] public string ManagedBlock { get; set; } = "";
}

internal sealed class SshConfigEntry
{
    public string Host { get; set; } = "";
    public string Hostname { get; set; } = "";
    public int Port { get; set; }
    public string User { get; set; } = "";
    [JsonPropertyName("config_snippet")] public string ConfigSnippet { get; set; } = "";
    [JsonPropertyName("desktop_name")] public string DesktopName { get; set; } = "";
}

/// <summary>GET /api/vlab/client/config: what the engine asks of its Windows clients.</summary>
internal sealed class ClientConfig
{
    [JsonPropertyName("product")] public string Product { get; set; } = "MOAVI Desk";
    [JsonPropertyName("latest_version")] public string? LatestVersion { get; set; }
    [JsonPropertyName("download_url")] public string? DownloadUrl { get; set; }
    [JsonPropertyName("min_version")] public string? MinVersion { get; set; }
    [JsonPropertyName("protocol")] public string Protocol { get; set; } = "spice";
    [JsonPropertyName("support_url")] public string? SupportUrl { get; set; }
    // the release on offer for this OS (engine 1.4.1+: pegaprox/api/vlab_updates.py)
    [JsonPropertyName("notes")] public string? Notes { get; set; }
    [JsonPropertyName("release_url")] public string? ReleaseUrl { get; set; }
    [JsonPropertyName("download")] public ClientDownload? Download { get; set; }
    [JsonPropertyName("update_available")] public bool? UpdateAvailable { get; set; }
    [JsonPropertyName("required")] public bool? Required { get; set; }
}

/// <summary>The installer for this OS: MSI, dmg or APK.</summary>
internal sealed class ClientDownload
{
    [JsonPropertyName("slot")] public string Slot { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("url")] public string Url { get; set; } = "";
    [JsonPropertyName("size")] public long Size { get; set; }
}

/// <summary>The engine's answer to an enrolling PC (enroll and enroll/status).</summary>
internal sealed class EnrollAnswer
{
    public string? Token { get; set; }
    public string State { get; set; } = "";
    public string? Key { get; set; }
    public EnrollRef? Lab { get; set; }
    public EnrollRef? Terminal { get; set; }
    [JsonPropertyName("heartbeat_seconds")] public int HeartbeatSeconds { get; set; } = 120;
}

internal sealed class EnrollRef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
}

internal sealed class DeskApiException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}

internal enum LoginResult { Ok, SecondFactor, Invalid, Locked, Network, Other }

/// <summary>
/// The MOAVI Desk engine as a Windows client sees it. The session lives in the engine's
/// session_id cookie; X-Requested-With satisfies the engine's CSRF guard on /api/*.
/// </summary>
internal sealed class DeskApi : IDisposable
{
    public const string TerminalKeyHeader = "X-Terminal-Key";
    public const string AgentTokenHeader = "X-Agent-Token";

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly CookieContainer _cookies = new();
    private readonly HttpClient _http;

    public Uri BaseUri { get; }
    public bool IgnoreCertificateErrors { get; }
    public string Username { get; private set; } = "";

#if DEBUG
    /// <summary>Debug builds only: UI/Snapshot.cs renders the main window with these desktops.</summary>
    public List<DeskInfo>? SnapshotDesktops { get; set; }
    public Func<string, byte[]?>? SnapshotShot { get; set; }
    public List<LeaseInfo>? SnapshotLeases { get; set; }
    public List<BannerInfo>? SnapshotBanners { get; set; }
    public void SnapshotUser(string name) => Username = name;
#endif

    /// <summary>The password this sign-in used, kept in memory only, for the desktop's Windows logon
    /// in MOAVI Desk's RDP window (Viewer.SignInPassword). Cleared on sign-out.</summary>
    public string? SignInPassword { get; private set; }
    public string LastError { get; private set; } = "";

    public DeskApi(string serverUrl, bool ignoreCertificateErrors, string? certSha256 = null)
    {
        BaseUri = NormalizeServer(serverUrl);
        IgnoreCertificateErrors = ignoreCertificateErrors;
        var handler = new HttpClientHandler { CookieContainer = _cookies, UseCookies = true };
        TrustServer(handler, ignoreCertificateErrors, certSha256);
        _http = new HttpClient(handler) { BaseAddress = BaseUri, Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"MOAVI-Desk-Client/{AppVersion}");
    }

    /// <summary>
    /// The server's certificate: checked as usual; with a pin (SHA-256 of the certificate, from the PC's
    /// config) a private certificate is trusted when it is that one, and no other is, chain or not.
    /// </summary>
    public static void TrustServer(HttpClientHandler handler, bool ignoreCertificateErrors, string? certSha256)
    {
        var pin = (certSha256 ?? "").Replace(":", "", StringComparison.Ordinal).ToUpperInvariant();
        if (pin.Length > 0)
        {
            handler.ServerCertificateCustomValidationCallback = (_, cert, _, _) =>
                cert is not null && Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(cert.RawData)) == pin;
        }
        else if (ignoreCertificateErrors)
        {
            handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
        }
    }

    public static string AppVersion
        => typeof(DeskApi).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    /// <summary>"desk.example.com" → https://desk.example.com/ ; keeps an explicit scheme or port.</summary>
    public static Uri NormalizeServer(string serverUrl)
    {
        var s = (serverUrl ?? "").Trim().TrimEnd('/');
        if (!s.Contains("://", StringComparison.Ordinal)) { s = "https://" + s; }
        return new Uri(s + "/");
    }

    /// <summary>Address, port and scheme of a stored server URL (port 443/80 when not given).</summary>
    public static (string Host, int Port, bool Https) ParseServer(string serverUrl)
    {
        if (string.IsNullOrWhiteSpace(serverUrl)) { return ("", 443, true); }
        try
        {
            var u = NormalizeServer(serverUrl);
            return (u.Host, u.Port, u.Scheme == Uri.UriSchemeHttps);
        }
        catch { return (serverUrl.Trim(), 443, true); }
    }

    /// <summary>https://host[:port] from the settings fields; the default port is left out.</summary>
    public static string ComposeServer(string host, int port, bool https)
    {
        host = host.Trim().TrimEnd('/');
        if (host.Contains("://", StringComparison.Ordinal)) { host = new Uri(host).Host; }
        if (host.Contains(':') && !host.StartsWith('[')) { host = $"[{host}]"; }   // IPv6
        var scheme = https ? "https" : "http";
        return (https && port == 443) || (!https && port == 80) ? $"{scheme}://{host}" : $"{scheme}://{host}:{port}";
    }

    /// <summary>
    /// Is a MOAVI Desk engine answering at <paramref name="serverUrl"/>? Asks the public
    /// /api/auth/check; returns the round trip, or why not.
    /// </summary>
    public static async Task<(bool Ok, long Ms, string Error)> ProbeAsync(string serverUrl, bool ignoreCertificateErrors,
                                                                         int timeoutSeconds = 6, string? certSha256 = null)
    {
        if (string.IsNullOrWhiteSpace(serverUrl)) { return (false, 0, ""); }
        var handler = new HttpClientHandler();
        TrustServer(handler, ignoreCertificateErrors, certSha256);
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
        http.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            using var r = await http.GetAsync(new Uri(NormalizeServer(serverUrl), "api/auth/check"));
            sw.Stop();
            var d = await ReadJsonAsync(r);
            // signed out, the engine answers 401 with {"authenticated": false} - that is still the engine
            var answered = r.IsSuccessStatusCode || r.StatusCode == HttpStatusCode.Unauthorized;
            return answered && d.ValueKind == JsonValueKind.Object && d.TryGetProperty("authenticated", out _)
                    ? (true, sw.ElapsedMilliseconds, "")
                    : (false, sw.ElapsedMilliseconds, L("MoaviTestNotEngine"));
        }
        catch (TaskCanceledException) { return (false, 0, L("MoaviTestTimeout")); }
        catch (HttpRequestException ex) { return (false, 0, ex.InnerException?.Message ?? ex.Message); }
        catch (Exception ex) { return (false, 0, ex.Message); }
    }

    /// <summary>The cookie header the engine set, for the console websocket upgrade.</summary>
    public string CookieHeader => _cookies.GetCookieHeader(BaseUri);

    public async Task<LoginResult> LoginAsync(string username, string password, string? totp)
    {
        HttpResponseMessage r;
        try
        {
            var body = new Dictionary<string, object?> { ["username"] = username, ["password"] = password, ["remember"] = false };
            if (!string.IsNullOrWhiteSpace(totp)) { body["totp_code"] = totp.Trim(); }
            r = await _http.PostAsync("api/auth/login", Body(body));
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return LoginResult.Network;
        }

        var d = await ReadJsonAsync(r);
        if (r.StatusCode == HttpStatusCode.OK && Bool(d, "requires_2fa")) { return LoginResult.SecondFactor; }
        if (r.StatusCode == HttpStatusCode.OK && Bool(d, "success"))
        {
            Username = username;
            SignInPassword = password;
            return LoginResult.Ok;
        }
        LastError = Str(d, "error") ?? $"HTTP {(int)r.StatusCode}";
        if (Bool(d, "locked")) { return LoginResult.Locked; }
        return r.StatusCode == HttpStatusCode.Unauthorized ? LoginResult.Invalid : LoginResult.Other;
    }

    public async Task LogoutAsync()
    {
        SignInPassword = null;
        try { await _http.PostAsync("api/auth/logout", null); } catch { /* already gone */ }
    }

    public async Task<List<DeskInfo>> DesktopsAsync()
    {
#if DEBUG
        if (SnapshotDesktops is not null) { return SnapshotDesktops; }
#endif
        var d = await SendAsync(HttpMethod.Get, "api/vlab/me/desktops");
        return d.TryGetProperty("desktops", out var list)
                ? list.Deserialize<List<DeskInfo>>(Json) ?? []
                : [];
    }

    public async Task<ConnectInfo> ConnectAsync(string desktopId, string protocol)
    {
        var d = await SendAsync(HttpMethod.Post, $"api/vlab/desktops/{Uri.EscapeDataString(desktopId)}/connect",
                                new { protocol });
        return d.Deserialize<ConnectInfo>(Json)!;
    }

    /// <summary>자동 로그인 ahead of the connect: the desktop gets this user's short-lived sign-in now, so
    /// the connect only checks it is still there. Best effort, never in the way.</summary>
    public async Task ArmSignInAsync(string desktopId)
    {
        try { await SendAsync(HttpMethod.Post, $"api/vlab/me/desktops/{Uri.EscapeDataString(desktopId)}/logon-sso"); }
        catch { /* the connect arms it then */ }
    }

    public Task PowerAsync(string desktopId, string action)
        => SendAsync(HttpMethod.Post, $"api/vlab/desktops/{Uri.EscapeDataString(desktopId)}/power", new { action });

    /// <summary>The desktop's screen as the portal card shows it: (PNG, false), (null, true) when the
    /// display is on but black, (null, false) when there is no picture (stopped, off for the pool, failed).</summary>
    public async Task<(byte[]? Png, bool Off)> ScreenshotAsync(string desktopId)
    {
#if DEBUG
        if (SnapshotShot is not null) { return (SnapshotShot(desktopId), false); }
#endif
        try
        {
            using var r = await _http.GetAsync($"api/vlab/desktops/{Uri.EscapeDataString(desktopId)}/screenshot");
            if (r.StatusCode == HttpStatusCode.OK) { return (await r.Content.ReadAsByteArrayAsync(), false); }
            var off = r.Headers.TryGetValues("X-Screen", out var v) && v.Contains("off");
            return (null, off);
        }
        catch { return (null, false); }
    }

    public async Task<List<LeaseInfo>> LeasesAsync()
    {
#if DEBUG
        if (SnapshotDesktops is not null) { return SnapshotLeases ?? []; }
#endif
        try
        {
            var d = await SendAsync(HttpMethod.Get, "api/vlab/me/leases");
            return d.TryGetProperty("leases", out var list) ? list.Deserialize<List<LeaseInfo>>(Json) ?? [] : [];
        }
        catch (DeskApiException) { return []; }
    }

    public async Task<List<BannerInfo>> BannersAsync()
    {
#if DEBUG
        if (SnapshotDesktops is not null) { return SnapshotBanners ?? []; }
#endif
        try
        {
            var d = await SendAsync(HttpMethod.Get, "api/vlab/banners");
            return d.TryGetProperty("banners", out var list) ? list.Deserialize<List<BannerInfo>>(Json) ?? [] : [];
        }
        catch (DeskApiException) { return []; }
    }

    /// <summary>Researcher native SSH: the user's ~/.ssh/config entries through Warpgate, or
    /// Enabled=false when Warpgate is off / the engine predates it.</summary>
    public async Task<SshConfigResult> SshConfigAsync()
    {
        try
        {
            var d = await SendAsync(HttpMethod.Get, "api/vlab/me/ssh-config");
            return d.Deserialize<SshConfigResult>(Json) ?? new SshConfigResult();
        }
        catch { return new SshConfigResult(); }
    }

    /// <summary>Register one of the user's OpenSSH public keys with Warpgate (POST /api/vlab/me/ssh-keys).
    /// The engine rejects anything that is not a public key; this never sends a private key.</summary>
    public Task AddSshKeyAsync(string label, string opensshPublicKey)
        => SendAsync(HttpMethod.Post, "api/vlab/me/ssh-keys",
                     new { label, openssh_public_key = opensshPublicKey });

    public async Task EndSessionAsync(string sessionId)
    {
        try { await SendAsync(HttpMethod.Post, $"api/vlab/sessions/{Uri.EscapeDataString(sessionId)}/end"); }
        catch { /* best effort */ }
    }

    /// <summary>The engine's wishes for this client; null when the engine predates the endpoint.</summary>
    public async Task<ClientConfig?> ClientConfigAsync()
    {
        try
        {
            var d = await SendAsync(HttpMethod.Get, $"api/vlab/client/config?{UpdateQuery}");
            return d.Deserialize<ClientConfig>(Json);
        }
        catch { return null; }
    }

    private static string UpdateQuery
        => $"version={Uri.EscapeDataString(AppVersion)}&os={MoaviDesk.UI.Updater.OsName}&arch={MoaviDesk.UI.Updater.Arch}";

    /// <summary>
    /// Before sign-in: the release on offer for this OS and whether this version is below the server's
    /// minimum (GET /api/vlab/client/update, public). Null when the engine predates it or is not reached.
    /// </summary>
    public async Task<ClientConfig?> ClientUpdateAsync()
    {
        try
        {
            var d = await SendAsync(HttpMethod.Get, $"api/vlab/client/update?{UpdateQuery}");
            return d.ValueKind == JsonValueKind.Object ? d.Deserialize<ClientConfig>(Json) : null;
        }
        catch { return null; }
    }

    /// <summary>
    /// A room's PC asks to be known by its MAC (POST /api/vlab/terminals/register); an admin
    /// approves it under 단말 관리. Returns the terminal state, or null when it could not register.
    /// </summary>
    public async Task<string?> RegisterTerminalAsync()
    {
        var mac = PrimaryMac();
        if (mac is null) { return null; }
        try
        {
            var d = await SendAsync(HttpMethod.Post, "api/vlab/terminals/register",
                                    new { mac, name = Environment.MachineName });
            return d.TryGetProperty("terminal", out var t) ? Str(t, "state") : Str(d, "state");
        }
        catch { return null; }
    }

    /// <summary>
    /// The agent enrols the PC with its installer's code, no one signed in (POST /api/vlab/terminals/enroll):
    /// it gets its agent token and the PC's state (pending, or approved when the code approves at once).
    /// </summary>
    public async Task<EnrollAnswer> EnrollAsync(string mac, string name, string code, object info)
        => (await SendAsync(HttpMethod.Post, "api/vlab/terminals/enroll", new { mac, name, code, info })).Deserialize<EnrollAnswer>(Json)!;

    /// <summary>
    /// The agent's heartbeat (POST /api/vlab/terminals/heartbeat, X-Agent-Token): the PC's state and LAB,
    /// and once it is approved the kiosk key, which the engine hands out this once.
    /// </summary>
    public async Task<EnrollAnswer> HeartbeatAsync(string token, object info)
        => (await SendAsync(HttpMethod.Post, "api/vlab/terminals/heartbeat", new { info },
                            new() { [AgentTokenHeader] = token })).Deserialize<EnrollAnswer>(Json)!;

    /// <summary>LAB kiosk: the session running in this terminal's room and a desktop of it for the user.</summary>
    public async Task<(string DesktopId, string DesktopName, string Lab)> KioskStartAsync(string terminalKey)
    {
        var d = await SendAsync(HttpMethod.Post, "api/vlab/kiosk/start", new { },
                                new() { [TerminalKeyHeader] = terminalKey });
        var desk = d.GetProperty("desktop");
        var lab = d.TryGetProperty("lab", out var l) ? Str(l, "name") ?? "" : "";
        return (Str(desk, "id")!, Str(desk, "name") ?? "", lab);
    }

    /// <summary>The MAC of the adapter on the default route (else the first up one), as aa:bb:cc:dd:ee:ff.</summary>
    public static string? PrimaryMac() => PrimaryNic().Mac;

    /// <summary>
    /// The adapter the PC reaches the network through: up, not loopback or tunnel, with a default gateway
    /// first (wired before wireless); its MAC, IPv4 address and every up adapter's MAC.
    /// </summary>
    public static (string? Mac, string? Ip, string[] AllMacs) PrimaryNic()
    {
        static string Mac(NetworkInterface n) => string.Join(":", n.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("x2")));
        static bool Routed(NetworkInterface n)
            => n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
                                                              && !g.Address.Equals(IPAddress.Any));
        var up = NetworkInterface.GetAllNetworkInterfaces()
                                 .Where(n => n.OperationalStatus == OperationalStatus.Up
                                             && n.NetworkInterfaceType is not NetworkInterfaceType.Loopback
                                                                        and not NetworkInterfaceType.Tunnel
                                             && n.GetPhysicalAddress().GetAddressBytes().Length == 6)
                                 .ToList();
        var nic = up.OrderBy(n => Routed(n) ? 0 : 1)
                    .ThenBy(n => n.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? 0 : 1)
                    .FirstOrDefault();
        var ip = nic?.GetIPProperties().UnicastAddresses
                    .FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.Address.ToString();
        return (nic is null ? null : Mac(nic), ip, up.Select(Mac).Distinct().ToArray());
    }

    private async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body = null,
                                              Dictionary<string, string>? headers = null)
    {
        using var req = new HttpRequestMessage(method, path);
        if (body is not null) { req.Content = Body(body); }
        foreach (var (k, v) in headers ?? []) { req.Headers.TryAddWithoutValidation(k, v); }

        HttpResponseMessage r;
        try { r = await _http.SendAsync(req); }
        catch (Exception) { throw new DeskApiException(0, "network", L("MoaviServerOffline")); }

        var d = await ReadJsonAsync(r);
        if (!r.IsSuccessStatusCode)
        {
            var code = Str(d, "code") ?? Str(d, "error") ?? $"HTTP {(int)r.StatusCode}";
            throw new DeskApiException((int)r.StatusCode, code, Str(d, "error") ?? code);
        }
        return d;
    }

    // a fixed-length body: JsonContent streams chunked, which some proxies and WSGI servers drop
    private static StringContent Body(object body)
        => new(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json");

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage r)
    {
        var text = await r.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text)) { return default; }
        try { return JsonDocument.Parse(text).RootElement.Clone(); }
        catch { return default; }
    }

    private static bool Bool(JsonElement d, string name)
        => d.ValueKind == JsonValueKind.Object && d.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private static string? Str(JsonElement d, string name)
        => d.ValueKind == JsonValueKind.Object && d.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
                ? v.GetString()
                : null;

    public void Dispose() => _http.Dispose();
}
