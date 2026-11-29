/*
 * SPDX-FileCopyrightText: Copyright (주)매커스시스템즈
 * SPDX-License-Identifier: MIT
 */

using System.Diagnostics;
using Avalonia.Controls.ApplicationLifetimes;
using MoaviDesk.Services;
using MoaviDesk.UI.Helpers;
using static MoaviDesk.UI.Brand;

namespace MoaviDesk.UI;

/// <summary>
/// A newer MOAVI Desk: what changed (the release notes the engine read from GitHub or the admin typed in)
/// and its install. Windows downloads the MSI next to the user's temp files, asks, starts msiexec and
/// closes MOAVI Desk; macOS and Android open the installer's address (the browser downloads the .dmg,
/// the system installer takes the .apk).
/// </summary>
internal static class Updater
{
    /// <summary>The dialog on screen (Snapshot saves it).</summary>
    internal static Page? Shown { get; private set; }

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(30) };

    /// <summary>The OS name the engine knows: windows, macos, android.</summary>
    public static string OsName => OperatingSystem.IsAndroid() ? "android" : OperatingSystem.IsMacOS() ? "macos" : "windows";

    /// <summary>x64 or arm64 (picks the Mac's .dmg).</summary>
    public static string Arch => RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "arm64" : "x64";

    /// <summary>Whether this client runs the MSI itself (Windows, an .msi on offer).</summary>
    private static bool InstallsMsi(ClientConfig c)
        => OperatingSystem.IsWindows() && c.Download?.Url is { Length: > 0 } u
           && (c.Download.Slot == "windows" || u.EndsWith(".msi", StringComparison.OrdinalIgnoreCase));

    /// <summary>The release notes as text: headings and list items on their own lines, no Markdown marks.</summary>
    internal static string PlainNotes(string? notes)
    {
        var lines = new List<string>();
        foreach (var raw in (notes ?? "").Replace("\r", "", StringComparison.Ordinal).Split('\n'))
        {
            var l = raw.Trim();
            if (l.StartsWith('#')) { l = l.TrimStart('#').Trim(); if (lines.Count > 0 && lines[^1].Length > 0) { lines.Add(""); } lines.Add(l); continue; }
            if (l.Length == 0 && (lines.Count == 0 || lines[^1].Length == 0)) { continue; }
            if (l.StartsWith("- ", StringComparison.Ordinal) || l.StartsWith("* ", StringComparison.Ordinal)) { l = "· " + l[2..]; }
            lines.Add(l.Replace("**", "", StringComparison.Ordinal).Replace("`", "", StringComparison.Ordinal));
        }
        return string.Join('\n', lines).Trim();
    }

    /// <summary>
    /// The update dialog. required: this version is below the server's minimum (no "later").
    /// Returns once the user closed it (or the installer took over).
    /// </summary>
    public static async Task ShowAsync(Page owner, ClientConfig c, bool required)
    {
        var tcs = new TaskCompletionSource<bool>();
        var latest = c.LatestVersion ?? "";
        var dlg = new Page
        {
            Title = string.Format(L("MoaviUpdateTitle"), latest),
            Width = 520,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var head = new TextBlock
        {
            Text = required ? string.Format(L("MoaviUpdateRequired"), c.MinVersion) : string.Format(L("MoaviUpdateAvailable"), latest),
            FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = B(Text), TextWrapping = TextWrapping.Wrap
        };
        var sub = new TextBlock
        {
            Text = string.Format(L("MoaviUpdateCurrent"), DeskApi.AppVersion)
                   + (c.Download?.Size > 0 ? $" · {c.Download.Name} ({c.Download.Size / (1 << 20)} MB)" : ""),
            FontSize = 12, Foreground = B(Muted), TextWrapping = TextWrapping.Wrap
        };
        var notes = PlainNotes(c.Notes);
        var notesBox = new Border
        {
            BorderBrush = B(Edge), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 10), Background = B(Surface2),
            Child = new ScrollViewer
            {
                MaxHeight = 280,
                Content = new SelectableTextBlock
                {
                    Text = notes.Length > 0 ? notes : L("MoaviUpdateNoNotes"),
                    TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Foreground = B(Text)
                }
            }
        };
        var status = new TextBlock { FontSize = 12, Foreground = B(Muted), TextWrapping = TextWrapping.Wrap, IsVisible = false };
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 6, IsVisible = false };

        var msi = InstallsMsi(c);
        var url = c.Download?.Url is { Length: > 0 } d ? d : c.DownloadUrl ?? c.ReleaseUrl ?? "";
        var btnInstall = PrimaryButton(L(msi ? "MoaviUpdateInstall" : "MoaviDownload"));
        btnInstall.HorizontalAlignment = HorizontalAlignment.Right;
        btnInstall.MinWidth = 120;
        btnInstall.IsEnabled = url.Length > 0;
        var btnLater = new Button
        {
            Content = L(required ? "MoaviUpdateClose" : "MoaviUpdateLater"), MinWidth = 90, Padding = new Thickness(12, 9),
            HorizontalContentAlignment = HorizontalAlignment.Center, CornerRadius = new CornerRadius(8)
        };
        btnLater.Click += (_, _) => { tcs.TrySetResult(false); dlg.Close(); };
        dlg.Closed += (_, _) => tcs.TrySetResult(false);

        btnInstall.Click += async (_, _) =>
        {
            if (!msi)
            {
                Platform.OpenUrl(url);
                tcs.TrySetResult(true);
                dlg.Close();
                return;
            }
            btnInstall.IsEnabled = btnLater.IsEnabled = false;
            status.IsVisible = bar.IsVisible = true;
            status.Foreground = B(Muted);
            try
            {
                var file = await DownloadAsync(c.Download!, p => Dispatcher.UIThread.Post(() =>
                {
                    bar.Value = p;
                    status.Text = string.Format(L("MoaviUpdateDownloading"), p);
                }));
                status.Text = L("MoaviUpdateReady");
                if (!await DialogHelper.ConfirmAsync(dlg, L("MoaviUpdateConfirm")))
                {
                    btnInstall.IsEnabled = btnLater.IsEnabled = true;
                    return;
                }
                // msiexec asks for elevation itself (per-machine MSI); MOAVI Desk closes so its files can be replaced
                Process.Start(new ProcessStartInfo("msiexec.exe", $"/i \"{file}\"") { UseShellExecute = true });
                tcs.TrySetResult(true);
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime life) { life.Shutdown(); }
            }
            catch (Exception ex)
            {
                status.Foreground = B(Danger);
                status.Text = string.Format(L("MoaviUpdateFailed"), ex.Message);
                bar.IsVisible = false;
                btnInstall.IsEnabled = btnLater.IsEnabled = true;
            }
        };

        dlg.Content = new StackPanel
        {
            Margin = new Thickness(22),
            Spacing = 12,
            Children =
            {
                head, sub,
                new TextBlock { Text = L("MoaviUpdateChanges"), FontWeight = FontWeight.SemiBold, FontSize = 12.5, Foreground = B(Text) },
                notesBox, bar, status,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 10,
                    Children = { btnLater, btnInstall }
                }
            }
        };
        Shown = dlg;
        await dlg.ShowDialog(owner);
        await tcs.Task;
    }

    /// <summary>The MSI into %TEMP%\MOAVI\Updates; a file of the expected size there already is reused.</summary>
    private static async Task<string> DownloadAsync(ClientDownload d, Action<int> progress)
    {
        var name = System.IO.Path.GetFileName(new Uri(d.Url).AbsolutePath);
        if (string.IsNullOrEmpty(name) || !name.EndsWith(".msi", StringComparison.OrdinalIgnoreCase)) { name = "MOAVI-Desk-update.msi"; }
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MOAVI", "Updates");
        Directory.CreateDirectory(dir);
        var file = System.IO.Path.Combine(dir, name);
        if (d.Size > 0 && File.Exists(file) && new FileInfo(file).Length == d.Size) { progress(100); return file; }

        using var r = await Http.GetAsync(d.Url, HttpCompletionOption.ResponseHeadersRead);
        r.EnsureSuccessStatusCode();
        var total = r.Content.Headers.ContentLength ?? d.Size;
        var part = file + ".part";
        await using (var src = await r.Content.ReadAsStreamAsync())
        await using (var dst = File.Create(part))
        {
            var buf = new byte[1 << 16];
            long got = 0;
            int n, last = -1;
            while ((n = await src.ReadAsync(buf)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n));
                got += n;
                var pct = total > 0 ? (int)(got * 100 / total) : 0;
                if (pct != last) { last = pct; progress(pct); }
            }
            if (d.Size > 0 && got != d.Size) { throw new IOException(string.Format(L("MoaviUpdateSize"), got, d.Size)); }
        }
        File.Move(part, file, overwrite: true);
        return file;
    }
}
