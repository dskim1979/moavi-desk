/*
 * SPDX-FileCopyrightText: Copyright (주)매커스시스템즈
 * SPDX-License-Identifier: MIT
 */

using MoaviDesk.Config;
using MoaviDesk.Services;
using MoaviDesk.UI.Helpers;
using static MoaviDesk.UI.Brand;

namespace MoaviDesk.UI;

/// <summary>
/// MOAVI Desk sign-in: username and password (+ OTP when the account asks for it). The server
/// is set in the settings, not here; the window only says whether it answers.
/// A PC with a terminal key (LAB) opens the class's desktop straight after sign-in;
/// any other PC goes on to the desktop list.
/// </summary>
internal static class LoginWindow
{
    private static readonly (string Code, string Label)[] Languages =
    [
        ("auto", "Auto"),
        ("ko", "한국어"),
        ("en", "English"),
    ];

    private static bool _autoTried;

    public static Page Create(AppConfig config)
    {
        var window = new Page
        {
            Title = $"{Product} · {L("Login")}",
            Width = 1120,
            Height = 700,
            MinWidth = 560,
            MinHeight = 620,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = Backdrop(config),
            Icon = Brand.AppIcon(),
            RequestedThemeVariant = ThemeVariant.Light
        };

        // whether the configured server answers (it is never shown here)
        var probing = false;
        // the update check before sign-in (CheckUpdate)
        string? updateCheckedFor = null;
        string? updateNote = null;
        var updateRequired = false;
        var statusDot = new Ellipse { Width = 9, Height = 9, Fill = B(Muted), VerticalAlignment = VerticalAlignment.Center };
        var statusText = new TextBlock { Foreground = B(Muted), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        var statusRow = new Border
        {
            Background = B(Surface2),
            BorderBrush = B(Edge),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 7),
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { statusDot, statusText } }
        };
        Grid.SetColumn(statusText, 1);
        statusText.Margin = new Thickness(8, 0, 0, 0);
        statusDot.VerticalAlignment = VerticalAlignment.Top;
        statusDot.Margin = new Thickness(0, 4, 0, 0);
        // a LAB PC: what the MOAVI Desk Agent (Services/Agent.cs) wrote to %ProgramData%\MOAVI Desk\terminal,
        // and the kiosk key it got since this window opened
        var enrollText = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        void ShowAgent()
        {
            var t = MachineConfig.Refresh(config);
            var text = t.State switch
            {
                "rejected" => L("MoaviEnrollRejected"),
                "approved" when !string.IsNullOrEmpty(t.TerminalKey) => string.Format(L("MoaviEnrollDone"), t.Lab ?? "-"),
                "pending" or "approved" => t.Lab is { Length: > 0 } lab ? string.Format(L("MoaviEnrollPendingLab"), lab) : L("MoaviEnrollPending"),
                _ => null
            };
            if (t.Problem is { Length: > 0 } problem) { text = string.Format(L("MoaviEnrollProblem"), problem); }
            enrollText.IsVisible = text is not null;
            enrollText.Text = text;
            enrollText.Foreground = B(t.Problem is { Length: > 0 } || t.State == "rejected" ? Warn : Muted);
        }
        ShowAgent();

        var txtUser = UiHelper.TextBox(config.LastUser, L("Username"), AppIcons.Account);
        var txtPassword = UiHelper.TextBox(watermark: L("Password"), iconData: AppIcons.Lock);
        txtPassword.PasswordChar = '●';
        var btnReveal = UiHelper.IconButton(AppIcons.Eye, "ShowPassword", foregroundColor: Muted);
        btnReveal.Click += (_, _) => txtPassword.PasswordChar = txtPassword.PasswordChar == '\0' ? '●' : '\0';
        txtPassword.InnerRightContent = btnReveal;
        // a kept password (DPAPI, this Windows user) fills the field; a LAB PC or a kiosk never keeps one
        var kept = PasswordVault.Read(config);
        if (kept is not null) { txtPassword.Text = kept; }
        var chkRemember = new CheckBox { Content = L("RememberPassword"), IsChecked = config.RememberPassword, IsVisible = !config.IsSharedPc };
        var chkAuto = new CheckBox { Content = L("AutoSignIn"), IsChecked = config.AutoSignIn, IsVisible = !config.IsSharedPc };
        chkAuto.IsCheckedChanged += (_, _) => { if (chkAuto.IsChecked == true) { chkRemember.IsChecked = true; } };
        chkRemember.IsCheckedChanged += (_, _) => { if (chkRemember.IsChecked != true) { chkAuto.IsChecked = false; } };
        var txtOtp = UiHelper.TextBox(watermark: L("OtpWatermark"), iconData: AppIcons.Key);
        var otpLabel = Label(L("OtpLabel"));
        otpLabel.IsVisible = txtOtp.IsVisible = false;

        var lblError = new TextBlock
        {
            Foreground = B(Danger),
            TextWrapping = TextWrapping.Wrap,
            IsVisible = false
        };
        if (AppConfigManager.UnreadableConfigBackup is { } backup)
        {
            lblError.Text = string.Format(L("ConfigUnreadable"), backup);
            lblError.IsVisible = true;
        }

        var btnLogin = PrimaryButton(L("Login"));
        btnLogin.IsDefault = true;

        var progress = new ProgressBar { IsIndeterminate = true, IsVisible = false, Foreground = B(Accent) };

        var (cmbLanguage, cmbLanguageWithIcon) = UiHelper.ComboBoxWithIcon(
            Languages.Select(l => l.Label).ToList(),
            AppIcons.Globe,
            Languages[Math.Max(0, Array.FindIndex(Languages, l => l.Code == (config.Language ?? "auto")))].Label);
        cmbLanguage.MinWidth = 120;
        cmbLanguage.Background = Brushes.Transparent;
        cmbLanguage.BorderBrush = Brushes.Transparent;

        var btnSettings = UiHelper.IconButton(AppIcons.Settings, "Settings", foregroundColor: Muted);

        var corner = new Border
        {
            Background = B(Color.Parse("#B3FFFFFF")),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(6, 2),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 16, 16, 0),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Children = { cmbLanguageWithIcon, btnSettings } }
        };
        var markBox = Mark(56);
        markBox.HorizontalAlignment = HorizontalAlignment.Center;
        var header = new StackPanel
        {
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children =
            {
                markBox,
                new TextBlock { Text = L("WelcomeTitle"), FontSize = 20, FontWeight = FontWeight.Bold, Foreground = B(Text), HorizontalAlignment = HorizontalAlignment.Center }
            }
        };

        var support = new Button
        {
            Content = UiHelper.WithText(AppIcons.Info, L("MoaviRemoteSupport"), B(Muted)),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(0)
        };
        support.Click += (_, _) => OpenUrl(DefaultSupportUrl);

        var footer = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children =
            {
                support,
                new TextBlock
                {
                    Text = $"v{DeskApi.AppVersion} · (주)매커스시스템즈",
                    Foreground = B(Muted),
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center
                }
            }
        };
        Grid.SetColumn(footer.Children[1], 1);

        var card = new Border
        {
            Background = B(Surface),
            BoxShadow = BoxShadows.Parse("0 18 48 0 #330F172A"),
            BorderBrush = B(Edge),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(32, 28),
            Width = 400,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel
            {
                Spacing = 10,
                Children =
                {
                    header,
                    new TextBlock { Text = L("MoaviSignInTitle"), Foreground = B(Muted), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) },
                    statusRow,
                    enrollText,
                    Label(L("Username")), txtUser,
                    Label(L("Password")), txtPassword,
                    new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { chkRemember, chkAuto } },
                    otpLabel, txtOtp,
                    lblError,
                    progress,
                    btnLogin,
                }
            }
        };

        var foot = new Border
        {
            Background = B(Color.Parse("#B3FFFFFF")),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 6),
            Width = 400,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 16),
            Child = footer
        };
        var root = new Grid
        {
            Children =
            {
                new ScrollViewer { Content = new Border { Padding = new Thickness(20, 56, 20, 72), Child = card }, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto },
                corner,
                foot
            }
        };
        window.Content = root;

        // kiosk: full screen, closing needs the admin password
        var unlocked = false;
        if (config.Kiosk)
        {
            if (config.KioskForceFullScreen) { window.WindowState = WindowState.FullScreen; }
            if (!string.IsNullOrEmpty(config.KioskLoginBackground) && File.Exists(config.KioskLoginBackground))
            {
                try { window.Background = new ImageBrush(new Avalonia.Media.Imaging.Bitmap(config.KioskLoginBackground)) { Stretch = Stretch.UniformToFill }; }
                catch { /* keep the plain background */ }
            }
            window.Closing += async (_, e) =>
            {
                if (unlocked) { return; }
                e.Cancel = true;
                if (await KioskGuard.CheckAsync(window, config))
                {
                    unlocked = true;
                    window.Close();
                }
            };
        }

        cmbLanguage.SelectionChanged += (_, _) =>
        {
            var lang = Languages[cmbLanguage.SelectedIndex].Code;
            if (lang == config.Language) { return; }
            config.Language = lang;
            AppConfigManager.Save(config);
            ApplyLanguage(lang);
            unlocked = true;
            Create(config).Show();
            window.Close();
        };

        btnSettings.Click += async (_, _) =>
        {
            if (!await KioskGuard.CheckAsync(window, config)) { return; }
            await SettingsWindow.Create(config).ShowDialog(window);
            await Probe();
        };

        // before sign-in: a newer MOAVI Desk for this OS, and a version below the server's minimum is told
        // to update at once (UI/Updater) - once per server address
        async Task CheckUpdate()
        {
            if (updateCheckedFor == config.ServerUrl) { return; }
            updateCheckedFor = config.ServerUrl;
            updateNote = null;
            updateRequired = false;
            using var probeApi = new DeskApi(config.ServerUrl, config.IgnoreCertificateErrors, config.ServerCertSha256);
            var u = await probeApi.ClientUpdateAsync();
            if (u is null) { return; }
            updateRequired = u.Required == true || (u.MinVersion is { Length: > 0 } m && IsOlder(DeskApi.AppVersion, m));
            if (updateRequired)
            {
                updateNote = string.Format(L("MoaviUpdateRequired"), u.MinVersion);
                if (!config.Kiosk) { await Updater.ShowAsync(window, u, required: true); }
            }
            else if (u.LatestVersion is { Length: > 0 } v && IsOlder(DeskApi.AppVersion, v))
            {
                updateNote = string.Format(L("MoaviUpdateAvailable"), v);
            }
        }

        async Task Probe()
        {
            if (probing) { return; }
            probing = true;
            ShowAgent();
            try
            {
                if (string.IsNullOrWhiteSpace(config.ServerUrl))
                {
                    statusDot.Fill = B(Warn);
                    statusText.Text = L("MoaviServerNotSet");
                    return;
                }
                statusDot.Fill = B(Muted);
                statusText.Text = L("MoaviServerChecking");
                var (ok, _, _) = await DeskApi.ProbeAsync(config.ServerUrl, config.IgnoreCertificateErrors, timeoutSeconds: 4,
                                                          certSha256: config.ServerCertSha256);
                statusDot.Fill = B(ok ? Ok : Danger);
                statusText.Text = L(ok ? "MoaviServerOnline" : "MoaviServerOffline");
                if (ok) { await CheckUpdate(); }
                if (ok && updateNote is not null) { statusDot.Fill = B(updateRequired ? Warn : Ok); statusText.Text += " · " + updateNote; }
            }
            finally { probing = false; }
        }

        var probeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        probeTimer.Tick += async (_, _) => await Probe();
        window.Closed += (_, _) => probeTimer.Stop();

        void Fail(string message)
        {
            lblError.Text = message;
            lblError.IsVisible = true;
        }

        void Busy(bool on)
        {
            progress.IsVisible = on;
            btnLogin.IsEnabled = txtUser.IsEnabled = txtPassword.IsEnabled = !on;
        }

        async Task SignIn()
        {
            lblError.IsVisible = false;
            var server = config.ServerUrl;
            var user = txtUser.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(server))
            {
                Fail(L("MoaviServerNotSet"));
                if (await KioskGuard.CheckAsync(window, config))
                {
                    await SettingsWindow.Create(config).ShowDialog(window);
                    await Probe();
                }
                return;
            }
            if (user.Length == 0 || string.IsNullOrEmpty(txtPassword.Text)) { Fail(L("MoaviErrInvalid")); return; }

            DeskApi api;
            try { api = new DeskApi(server, config.IgnoreCertificateErrors, config.ServerCertSha256); }
            catch (Exception ex) { Fail(string.Format(L("MoaviErrNetwork"), ex.Message)); return; }

            Busy(true);
            try
            {
                var r = await api.LoginAsync(user, txtPassword.Text!, txtOtp.IsVisible ? txtOtp.Text : null);
                switch (r)
                {
                    case LoginResult.SecondFactor:
                        otpLabel.IsVisible = txtOtp.IsVisible = true;
                        Fail(L("MoaviOtpNeeded"));
                        txtOtp.Focus();
                        api.Dispose();
                        return;
                    case LoginResult.Invalid:
                        Fail(L("MoaviErrInvalid"));
                        if (config.SavedPassword.Length > 0) { PasswordVault.Forget(config); AppConfigManager.Save(config); }
                        api.Dispose();
                        return;
                    case LoginResult.Locked: Fail(L("MoaviErrLocked")); api.Dispose(); return;
                    case LoginResult.Network:
                        Fail(L("MoaviServerOffline"));
                        statusDot.Fill = B(Danger);
                        statusText.Text = L("MoaviServerOffline");
                        api.Dispose();
                        return;
                    case LoginResult.Other: Fail(api.LastError); api.Dispose(); return;
                }

                config.LastUser = user;
                config.RememberPassword = chkRemember.IsChecked == true && !config.IsSharedPc;
                config.AutoSignIn = chkAuto.IsChecked == true && config.RememberPassword;
                PasswordVault.Keep(config, txtPassword.Text!);
                AppConfigManager.Save(config);

                var clientConfig = await api.ClientConfigAsync();
                if (clientConfig?.MinVersion is { Length: > 0 } min && IsOlder(DeskApi.AppVersion, min))
                {
                    Fail(string.Format(L("MoaviUpdateRequired"), min));
                    await api.LogoutAsync();
                    await Updater.ShowAsync(window, clientConfig, required: true);
                    api.Dispose();
                    return;
                }

                // a room's PC makes itself known (approved under 단말 관리)
                var terminalState = config.Kiosk || config.TerminalKey.Length > 0 ? await api.RegisterTerminalAsync() : null;

                if (config.TerminalKey.Length > 0)
                {
                    await KioskSessionAsync(api, config, Fail);
                    txtPassword.Text = txtOtp.Text = string.Empty;
                    otpLabel.IsVisible = txtOtp.IsVisible = false;
                    txtUser.Text = string.Empty;
                    return;
                }

                var main = MainWindow.Create(config, api, clientConfig,
                                                  terminalState == "pending" ? L("MoaviTerminalPending") : null);
                main.Show();
                unlocked = true;
                window.Close();
            }
            finally
            {
                Busy(false);
                // after a refusal, straight back to the password (the OTP when it was asked for)
                if (lblError.IsVisible && window.IsVisible)
                {
                    if (txtOtp.IsVisible && string.IsNullOrEmpty(txtOtp.Text)) { txtOtp.Focus(); }
                    else { txtPassword.Text = string.Empty; txtPassword.Focus(); }
                }
            }
        }

        btnLogin.Click += async (_, _) => await SignIn();
        window.Opened += async (_, _) =>
        {
            if (string.IsNullOrEmpty(txtUser.Text)) { txtUser.Focus(); }
            else { txtPassword.Focus(); }
            probeTimer.Start();
            await Probe();
            // sign in by itself once per start - not again after signing out
            if (!_autoTried && config.AutoSignIn && kept is not null && txtUser.Text?.Length > 0)
            {
                _autoTried = true;
                await SignIn();
            }
            _autoTried = true;
        };

        return window;
    }

    /// <summary>
    /// LAB PC: a desktop of the class running in this terminal's room, full screen; when the
    /// viewer closes the session ends and the user is signed out for the next person.
    /// </summary>
    private static async Task KioskSessionAsync(DeskApi api, AppConfig config, Action<string> fail)
    {
        try
        {
            var (desktopId, desktopName, lab) = await api.KioskStartAsync(config.TerminalKey);
            var c = await ConnectBestAsync(api, desktopId, config.Protocol, ["spice", "vnc"]);
            var viewer = Viewer.FindViewer(config.ViewerPath);
            var (error, process) = await Viewer.OpenAsync(api, c, viewer, $"{desktopName} · {lab}", fullScreen: true);
            if (process is null)
            {
                fail(error);
                await api.EndSessionAsync(c.SessionId);
                return;
            }
            await process.WaitForExitAsync();
            await api.EndSessionAsync(c.SessionId);
        }
        catch (DeskApiException ex)
        {
            fail(ex.Code switch
            {
                "NO_SESSION" => L("MoaviKioskNoSession"),
                "FULL" => L("MoaviKioskFull"),
                "BAD_KEY" or "NO_LAB" => L("MoaviKioskBadKey"),
                _ => ex.Message
            });
        }
        finally
        {
            await api.LogoutAsync();
            api.Dispose();
        }
    }

    /// <summary>SPICE when the desktop offers it (USB, audio, multi-monitor), else VNC; or what the user picked.</summary>
    internal static Task<ConnectInfo> ConnectBestAsync(DeskApi api, string desktopId, string preferred, IReadOnlyCollection<string> offered)
    {
        var protocol = preferred is "spice" or "vnc" && offered.Contains(preferred)
                        ? preferred
                        : offered.Contains("spice") ? "spice" : "vnc";
        return api.ConnectAsync(desktopId, protocol);
    }

    internal static bool IsOlder(string current, string other)
        => Version.TryParse(current, out var a) && Version.TryParse(other, out var b) && a < b;

    internal static TextBlock Label(string text)
        => new() { Text = text, FontWeight = FontWeight.SemiBold, Foreground = B(Text), FontSize = 13 };
}
