using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Centik;

// Çentik Drop = Bulutsuz Transfer (https://gokhangeo.github.io/hub/) inside a WebView2 window.
// Transfer is WebRTC browser-to-browser and end-to-end encrypted, so phone and PC may be on different networks.
// Çentik opens no local port; received files are saved straight into Downloads/Centik Drop.
internal static partial class FeatureWindows
{
    internal static void Drop(App app)
    {
        var w = Open("drop", "Çentik Drop · Bulutsuz Transfer", 520, 820); if (w == null) return;
        var root = new DockPanel { Margin = new(12) };
        var bar = new StackPanel();
        bar.Children.Add(UI.T("Çentik Drop · Bulutsuz", 20, UI.Ink, FontWeights.SemiBold));
        var status = UI.Wrap("Bulutsuz Transfer yükleniyor… Telefonda Bulutsuz uygulamasını veya gokhangeo.github.io/hub sayfasını açıp QR'ı okutun. Aynı Wi-Fi gerekmez; dosyalar buluta yüklenmez, iki cihaz arasında şifreli gider.", 12, UI.Muted);
        var web = new WebView2 { AllowExternalDrop = true };
        string? lastFile = null; bool closed = false;
        var row = new WrapPanel();
        Button Small(string title, Action action, bool primary = false) { var b = ActionButton(title, action, primary); b.Margin = new(0, 4, 6, 4); return b; }
        var openLast = Small("Son dosyayı aç", () => { if (lastFile != null && File.Exists(lastFile)) Browse(lastFile); }, true);
        var showLast = Small("Klasörde göster", () => { if (lastFile != null && File.Exists(lastFile)) DropFiles.ShowInFolder(lastFile); });
        openLast.Visibility = showLast.Visibility = Visibility.Collapsed;
        row.Children.Add(openLast); row.Children.Add(showLast);
        row.Children.Add(Small("Gelen dosyalar", () => { Directory.CreateDirectory(DropFiles.Folder); Browse(DropFiles.Folder); }));
        row.Children.Add(Small("Yenile", () => { if (web.CoreWebView2 != null) web.Reload(); }));
        row.Children.Add(Small("Tarayıcıda aç", () => Browse(DropFiles.HubUrl)));
        bar.Children.Add(status); bar.Children.Add(row);
        DockPanel.SetDock(bar, Dock.Top); root.Children.Add(bar); root.Children.Add(web); w.Content = root;
        w.Closed += (_, _) => { closed = true; web.Dispose(); };
        w.Loaded += async (_, _) =>
        {
            try
            {
                var profile = Path.Combine(app.Store.DirectoryPath, "bulutsuz-webview");
                var env = await CoreWebView2Environment.CreateAsync(userDataFolder: profile);
                if (closed) return;
                await web.EnsureCoreWebView2Async(env); if (closed) return;
                var core = web.CoreWebView2;
                core.Settings.IsPasswordAutosaveEnabled = false;
                core.Settings.IsGeneralAutofillEnabled = false;
                core.Settings.AreDevToolsEnabled = false;
                core.NavigationStarting += (_, e) =>
                {
                    if (DropFiles.IsHubPage(e.Uri) || DropFiles.IsHubBlob(e.Uri)) return;
                    e.Cancel = true;
                    if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http")) Browse(e.Uri);
                };
                core.NewWindowRequested += (_, e) =>
                {
                    e.Handled = true;
                    if (DropFiles.IsHubPage(e.Uri)) core.Navigate(e.Uri);
                    else if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http")) Browse(e.Uri);
                };
                core.PermissionRequested += (_, e) =>
                {
                    bool hub = DropFiles.IsHubPage(e.Uri) || e.Uri.StartsWith(DropFiles.Origin + "/", StringComparison.Ordinal);
                    if (!hub) { e.State = CoreWebView2PermissionState.Deny; return; }
                    e.State = e.PermissionKind switch
                    {
                        CoreWebView2PermissionKind.Camera or CoreWebView2PermissionKind.Microphone or
                        CoreWebView2PermissionKind.ClipboardRead or CoreWebView2PermissionKind.MultipleAutomaticDownloads => CoreWebView2PermissionState.Allow,
                        CoreWebView2PermissionKind.Geolocation => CoreWebView2PermissionState.Deny,
                        _ => CoreWebView2PermissionState.Default,
                    };
                };
                core.DownloadStarting += (_, e) =>
                {
                    // Save received files automatically, no dialog or download flyout.
                    try
                    {
                        Directory.CreateDirectory(DropFiles.Folder);
                        var target = DropFiles.UniquePath(DropFiles.Folder, Path.GetFileName(e.ResultFilePath));
                        e.ResultFilePath = target; e.Handled = true;
                        var op = e.DownloadOperation;
                        status.Text = "Alınıyor: " + Path.GetFileName(target);
                        op.StateChanged += (_, _) =>
                        {
                            if (closed) return;
                            if (op.State == CoreWebView2DownloadState.Completed)
                            {
                                lastFile = op.ResultFilePath; var name = Path.GetFileName(lastFile);
                                status.Text = "Dosya alındı: " + name + " (Downloads\\Centik Drop)";
                                openLast.Visibility = showLast.Visibility = Visibility.Visible;
                                app.Notify("Çentik Drop", "Dosya alındı: " + name);
                            }
                            else if (op.State == CoreWebView2DownloadState.Interrupted)
                                status.Text = "Dosya kaydedilemedi: " + Path.GetFileName(target);
                        };
                    }
                    catch (Exception ex) { app.Store.Log(ex); }
                };
                core.NavigationCompleted += (_, e) =>
                {
                    if (closed) return;
                    status.Text = e.IsSuccess
                        ? "Hazır. PC'de “Dosya Al” veya “Dosya Gönder”e basın, telefonda Bulutsuz ile QR'ı okutun. Dosyaları bu pencereye sürükleyip bırakabilirsiniz; gelenler Downloads\\Centik Drop klasörüne kaydedilir."
                        : "Bulutsuz Transfer açılamadı. İnternet bağlantısını kontrol edip Yenile'ye basın.";
                };
                web.Source = new Uri(DropFiles.HubUrl);
            }
            catch (Exception ex) { app.Store.Log(ex); if (!closed) status.Text = "WebView2 başlatılamadı. “Tarayıcıda aç” ile Bulutsuz Transfer'i kullanabilirsiniz."; }
        };
        w.Show(); w.Activate();
    }
}

internal static class DropFiles
{
    internal const string Origin = "https://gokhangeo.github.io";
    internal const string HubUrl = Origin + "/hub/";
    internal static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Centik Drop");

    internal static bool IsHubPage(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
           uri.Host == "gokhangeo.github.io" && uri.IsDefaultPort && uri.UserInfo == "" &&
           uri.AbsolutePath.StartsWith("/hub/", StringComparison.Ordinal);

    // Files are handed to WebView2 as blob: URLs created by the hub page itself.
    internal static bool IsHubBlob(string? url)
        => url != null && url.StartsWith("blob:" + Origin + "/", StringComparison.Ordinal);

    internal static string CleanName(string name)
    {
        name = Path.GetFileName(name.Replace('\\', '/')).Trim().TrimEnd('.');
        var invalid = Path.GetInvalidFileNameChars();
        name = new string(name.Where(c => !invalid.Contains(c) && !char.IsControl(c)).ToArray());
        if (name.Length > 120) { var ext = Path.GetExtension(name); ext = ext.Length <= 12 ? ext : ""; name = name[..(120 - ext.Length)] + ext; }
        return name.Length == 0 ? "dosya" : name;
    }

    internal static string UniquePath(string folder, string name)
    {
        name = CleanName(name);
        string stem = Path.GetFileNameWithoutExtension(name), ext = Path.GetExtension(name);
        var path = Path.Combine(folder, name);
        for (int i = 2; File.Exists(path); i++) path = Path.Combine(folder, $"{stem} ({i}){ext}");
        return path;
    }

    internal static void ShowInFolder(string path)
    { try { Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true }); } catch { } }
}
