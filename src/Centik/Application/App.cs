using System;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Centik;

public sealed partial class App : Application
{
    private Mutex? mutex;
    private EventWaitHandle? openEvent, exitEvent;
    private RegisteredWaitHandle? openWait, exitWait;
    private Forms.NotifyIcon? tray;
    private DispatcherTimer? tick, follow, saveTimer;
    private SettingsWindow? settingsWindow;
    private ClipboardWatcher? clipboard;
    private int ticks;
    private bool suppressClipboard;
    private bool waterNotified;

    public Store Store { get; private set; } = null!;
    public DockSettings Settings { get; private set; } = null!;
    public DockData Data { get; private set; } = null!;
    internal OfficialUpdates Updates { get; private set; } = null!;
    internal DockWindow Dock { get; private set; } = null!;
    internal BotWindow Bot { get; private set; } = null!;
    public event Action? SettingsChanged;
    public static new App Current => (App)Application.Current;

    [STAThread]
    public static void Main(string[] args)
    {
        var culture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
        if (Array.Exists(args, a => a == "--update-handoff")) { Environment.ExitCode = UpdateHandoff.Run(); return; }
        if (Array.Exists(args, a => a == "--exit")) { try { using var signal = EventWaitHandle.OpenExisting("Local\\Centik.Exit"); signal.Set(); } catch (WaitHandleCannotBeOpenedException) { } return; }
        if (Array.Exists(args, a => a == "--self-test")) { SelfTests.Run(args); return; }
        if (Array.Exists(args, a => a == "--install") || Path.GetFileNameWithoutExtension(Environment.ProcessPath!).EndsWith("-Setup", StringComparison.OrdinalIgnoreCase)) { Installer.Run(args); return; }
        new App().Run();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        const string instance = "Local\\Centik";
        mutex = new Mutex(true, instance + ".Desktop", out var created);
        if (!created) { try { using var signal = EventWaitHandle.OpenExisting(instance + ".OpenSettings"); signal.Set(); } catch (WaitHandleCannotBeOpenedException) { } Shutdown(); return; }
        openEvent = new EventWaitHandle(false, EventResetMode.AutoReset, instance + ".OpenSettings");
        exitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, instance + ".Exit");
        openWait = ThreadPool.RegisterWaitForSingleObject(openEvent, (_, _) => Dispatcher.BeginInvoke(ShowSettings), null, Timeout.Infinite, false);
        exitWait = ThreadPool.RegisterWaitForSingleObject(exitEvent, (_, _) => Dispatcher.BeginInvoke(Quit), null, Timeout.Infinite, false);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/Centik;component/Theme.xaml", UriKind.Relative) });

        Store = new Store();
        Settings = Store.Load<DockSettings>("dock-settings"); Settings.Normalize(); SaveSettings();
        Data = Store.Load<DockData>("dock-data"); Data.Normalize();
        Data.LastDrank ??= DateTimeOffset.UtcNow;
        TaskLogic.Sync(Data, Settings.TaskDefaultMinutes);
        Motion.Configure(Settings);
        Updates = new(Store);
        DispatcherUnhandledException += (_, args) => { Store.Log(args.Exception); args.Handled = true; Notify("Bir şeyler ters gitti", "İşlem tamamlanamadı. Ayrıntılar errors.log dosyasına yazıldı."); };

        tray = new Forms.NotifyIcon { Text = "Çentik", Visible = true };
        using (var stream = GetResourceStream(new Uri("pack://application:,,,/Assets/island.ico")).Stream) tray.Icon = new System.Drawing.Icon(stream);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Doku aç / kapat", null, (_, _) => Dispatcher.Invoke(ToggleDock));
        menu.Items.Add("Widget ekle…", null, (_, _) => Dispatcher.Invoke(OpenGallery));
        menu.Items.Add("Personel ara", null, (_, _) => Dispatcher.Invoke(() => FeatureWindows.Personnel(this)));
        menu.Items.Add("Ayarlar", null, (_, _) => Dispatcher.Invoke(ShowSettings));
        menu.Items.Add("Botu ekranın ortasına getir", null, (_, _) => Dispatcher.Invoke(ResetBotPosition));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Çık", null, (_, _) => Dispatcher.Invoke(Quit));
        tray.ContextMenuStrip = menu; tray.DoubleClick += (_, _) => Dispatcher.Invoke(ShowSettings);

        Bot = new BotWindow(this);
        Dock = new DockWindow(this);
        Bot.Show(); Bot.Place(); Native.BehindForeground(Bot);
        clipboard = new ClipboardWatcher(Bot, () => Dispatcher.BeginInvoke(DispatcherPriority.Background, CaptureClipboard));
        ApplyMode();

        saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        saveTimer.Tick += (_, _) => { saveTimer.Stop(); SaveData(); };
        tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        tick.Tick += (_, _) => Tick();
        tick.Start();
        follow = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(33) };
        follow.Tick += (_, _) => { if (Dock.Suppressed) return; Native.GetCursorPos(out var p); Dock.TrackHover(p); if (Motion.Enabled) { Bot.Track(p); Dock.TrackPointer(p); } };
        follow.Start();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplayChanged;
        Microsoft.Win32.SystemEvents.PowerModeChanged += PowerChanged;
        _ = CheckStartupUpdate();
        if (Settings.OpenDockOnStartup && Settings.Mode == "Bot" && !Array.Exists(e.Args, a => a == "--background")) Dock.Expand(false);
        if (Store.Warning != null) Notify("Veriler kurtarıldı", Store.Warning);
        if (!Settings.Welcomed)
        {
            Settings.Welcomed = true; SaveSettings();
            Notify("Çentik hazır", "Botun üzerine gel, dok açılsın. Botu sürükleyip istediğin yere taşıyabilirsin; sağ tıkla görünümünü değiştir.");
        }
        if (Array.Exists(e.Args, a => a == "--settings")) ShowSettings();
    }

    private async System.Threading.Tasks.Task CheckStartupUpdate()
    {
        await Updates.Check(false, Settings.AutoCheckUpdates, Settings.CheckEveryStartup);
        if (Updates.Available == null) return;
        if (!Settings.AutoInstallUpdates || !OfficialUpdates.IsInstalled(Environment.ProcessPath!)) { Notify("Güncelleme var", "Çentik " + Updates.Available.Version + " hazır. Ayarlar → Genel."); return; }
        // Existing verified update pathway: no admin privileges, save/backup before restart.
        await Updates.Download();
        if (Updates.VerifiedSetup == null) { Notify("Güncelleme", Updates.Status); return; }
        try { await UpdateHandoff.Prepare(this); } catch (Exception ex) { Store.Log(ex); Notify("Güncelleme", "Kurulum yapılamadı; mevcut sürüm korunuyor."); }
    }

    private void DisplayChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        if (!Forms.Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(new System.Drawing.Rectangle(Bot.PixelRect.Left, Bot.PixelRect.Top, Bot.PixelRect.Width, Bot.PixelRect.Height)))) { Settings.BotX = Settings.BotY = null; Bot.Place(); }
        if (Dock.IsVisible) { Dock.Rebuild(); Dock.Reposition(); }
    });
    private void PowerChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    { if (e.Mode == Microsoft.Win32.PowerModes.Resume) Dispatcher.BeginInvoke(() => { Tick(); Dock.RefreshWidgets(); }); }

    private void Tick()
    {
        var now = DateTimeOffset.UtcNow; ticks++;
        if (TaskLogic.Due(Data, now)) CompleteTask(true);
        var remaining = WaterLogic.Remaining(Data.LastDrank, Settings.WaterMinutes, now);
        if (remaining <= 0 && !waterNotified && Settings.Widgets.Any(w => w.Type == "su"))
        {
            waterNotified = true;
            if (Settings.WaterNotify) Notify("Su zamanı", "Bardağın boşaldı. Bir bardak su iç ve “İçtim”e bas.");
        }
        Dock.Tick(now);
        if (ticks % 10 == 0) Dock.RefreshWidgets(true);
        if (ticks % 2 == 0 && Settings.HideFullscreen)
        {
            var screen = Forms.Screen.FromRectangle(new System.Drawing.Rectangle(Bot.PixelRect.Left, Bot.PixelRect.Top, Math.Max(1, Bot.PixelRect.Width), Math.Max(1, Bot.PixelRect.Height)));
            if (Settings.Mode == "Kenar") screen = Forms.Screen.AllScreens.FirstOrDefault(s => s.DeviceName == Settings.Monitor) ?? Forms.Screen.PrimaryScreen ?? screen;
            bool full = Native.FullscreenOn(screen);
            if (full != Dock.Suppressed)
            {
                Dock.SetSuppressed(full);
                if (Settings.Mode == "Bot") { if (full) Bot.Hide(); else { Bot.Show(); Native.BehindForeground(Bot); } }
            }
        }
        else if (!Settings.HideFullscreen && Dock.Suppressed) { Dock.SetSuppressed(false); if (Settings.Mode == "Bot") Bot.Show(); }
    }

    // ---------- dock / bot ----------
    public void ToggleDock()
    {
        if (Settings.Mode != "Bot") { ShowSettings(); return; }
        if (Dock.Expanded) Dock.Collapse();
        else if ((DateTime.UtcNow - Dock.LastCollapse).TotalMilliseconds > 350) Dock.Expand();
    }
    private void OpenGallery()
    {
        if (Settings.Mode == "Bot" && !Dock.Expanded) Dock.Expand();
        Dock.OpenGallery();
    }
    private void ApplyMode()
    {
        Bot.ApplyLook(); Dock.Topmost = Settings.KeepAboveWindows;
        if (Settings.Mode == "Bot")
        {
            if (!Dock.Suppressed) Bot.Show();
            if (Dock.Expanded) Dock.Rebuild(); else Dock.Hide();
        }
        else { Bot.Hide(); Dock.ShowEdgeDock(); }
    }
    private void ResetBotPosition()
    {
        Settings.BotX = Settings.BotY = null; SaveSettings();
        if (Settings.Mode != "Bot") { Settings.Mode = "Bot"; ApplySettings(); }
        var screen = Forms.Screen.PrimaryScreen ?? Forms.Screen.AllScreens[0]; var wa = screen.WorkingArea; var r = Bot.PixelRect;
        Native.Move(Bot, wa.Left + (wa.Width - r.Width) / 2, wa.Top + (wa.Height - r.Height) / 2); Bot.SavePosition();
    }
    internal ContextMenu BotMenu()
    {
        var menu = new ContextMenu();
        MenuItem Item(string header, Action action, bool check = false, ItemsControl? parent = null)
        { var m = new MenuItem { Header = header, IsChecked = check }; m.Click += (_, _) => action(); (parent ?? menu).Items.Add(m); return m; }
        if (Settings.Mode == "Bot") Item(Dock.Expanded ? "Doku kapat" : "Doku aç", ToggleDock);
        Item("Personel ara", () => FeatureWindows.Personnel(this));
        Item("Widget ekle…", OpenGallery);
        var shapes = new MenuItem { Header = "Görünüm" }; menu.Items.Add(shapes);
        foreach (var (id, name) in BotLooks.Shapes) Item(name, () => { Settings.BotShape = id; ApplySettings(); }, Settings.BotShape == id, shapes);
        var colors = new MenuItem { Header = "Renk" }; menu.Items.Add(colors);
        foreach (var (hex, name) in BotLooks.Colors)
        {
            var m = Item(name, () => { Settings.BotColor = hex; ApplySettings(); }, string.Equals(Settings.BotColor, hex, StringComparison.OrdinalIgnoreCase), colors);
            m.Icon = new Border { Width = 14, Height = 14, CornerRadius = new(7), Background = UI.Brush(hex), BorderBrush = UI.Line, BorderThickness = new(1) };
        }
        var mode = new MenuItem { Header = "Dok biçimi" }; menu.Items.Add(mode);
        Item("Bot (üzerine gelince açılır)", () => { Settings.Mode = "Bot"; ApplySettings(); }, Settings.Mode == "Bot", mode);
        Item("Kenara sabit dok", () => { Settings.Mode = "Kenar"; ApplySettings(); }, Settings.Mode == "Kenar", mode);
        menu.Items.Add(new Separator());
        Item("Ayarlar…", ShowSettings);
        Item("Çık", Quit);
        return menu;
    }

    // ---------- widgets ----------
    public void AddWidget(string type)
    {
        var kind = WidgetCatalog.Find(type); if (kind == null) return;
        if (!kind.Multi && Settings.Widgets.Any(w => w.Type == type)) return;
        Settings.Widgets.Add(WidgetEntry.Create(type)); ApplySettings();
    }
    public void RemoveWidget(string id)
    {
        var entry = Settings.Widgets.FirstOrDefault(w => w.Id == id); if (entry == null) return;
        Settings.Widgets.Remove(entry);
        if (entry.Type == "not" && Data.Notes.Remove(entry.Id)) SaveDataSoon();
        ApplySettings();
    }
    public void MoveWidget(string id, string targetId, bool after)
    {
        var list = Settings.Widgets; var item = list.FirstOrDefault(w => w.Id == id); var target = list.FirstOrDefault(w => w.Id == targetId);
        if (item == null || target == null || item == target) return;
        list.Remove(item); int index = list.IndexOf(target) + (after ? 1 : 0); list.Insert(Math.Clamp(index, 0, list.Count), item);
        ApplySettings();
    }

    public void ToggleTask() { TaskLogic.Sync(Data, Settings.TaskDefaultMinutes); TaskLogic.Toggle(Data, DateTimeOffset.UtcNow); DataChangedSave(); }
    public void CompleteTask() => CompleteTask(false);
    private void CompleteTask(bool timerFinished)
    {
        TaskLogic.Sync(Data, Settings.TaskDefaultMinutes);
        var done = TaskLogic.Complete(Data, DateTime.Today, Settings.TaskDefaultMinutes);
        var next = Data.Tasks.FirstOrDefault();
        if (timerFinished)
        {
            Notify("Görev tamamlandı", (done?.Title is { Length: > 0 } t ? "“" + t + "” bitti. " : "Süre doldu. ") + (next != null ? "Sıradaki: " + (next.Title.Length > 0 ? next.Title : "adsız görev") : "Listede başka görev yok."));
            if (Settings.TaskSound) System.Media.SystemSounds.Asterisk.Play();
        }
        DataChangedSave();
    }
    public void Drink()
    {
        Data.LastDrank = DateTimeOffset.UtcNow; waterNotified = false;
        Streak.Prune(Data.Activity, DateTime.Today);
        SaveDataSoon();
        foreach (var w in Dock.Widgets.OfType<WaterWidget>()) { w.Fill(); w.Tick(DateTimeOffset.UtcNow); }
    }

    // ---------- clipboard ----------
    private void CaptureClipboard()
    {
        if (suppressClipboard) { suppressClipboard = false; return; }
        if (!Settings.ClipboardAutoCapture || !Settings.Widgets.Any(w => w.Type == "pano")) return;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                // Respect apps (password managers) that ask clipboard monitors to skip their content.
                if (Clipboard.ContainsData("ExcludeClipboardContentFromMonitorProcessing")) return;
                if (!Clipboard.ContainsText()) return;
                if (ClipLogic.Add(Data.Clips, Clipboard.GetText(), Settings.ClipboardMax)) DataChangedSave();
                return;
            }
            catch (System.Runtime.InteropServices.COMException) { Thread.Sleep(40); }
            catch (Exception ex) { Store.Log(ex); return; }
        }
    }
    public bool CopyText(string text)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try { suppressClipboard = true; Clipboard.SetDataObject(text, true); return true; }
            catch (System.Runtime.InteropServices.COMException) { Thread.Sleep(40); }
        }
        suppressClipboard = false; return false;
    }
    public bool CopyFiles(StringCollection paths)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try { Clipboard.SetFileDropList(paths); return true; }
            catch (System.Runtime.InteropServices.COMException) { Thread.Sleep(40); }
        }
        return false;
    }

    // ---------- persistence ----------
    public void SaveDataSoon() { if (saveTimer == null) { SaveData(); return; } saveTimer.Stop(); saveTimer.Start(); }
    public void DataChangedSave() { SaveDataSoon(); Dock.RefreshWidgets(); }
    public void SaveData() { try { Store.Save("dock-data", Data); } catch (Exception ex) { Store.Log(ex); } }
    public void SaveSettings() { try { Store.Save("dock-settings", Settings); } catch (Exception ex) { Store.Log(ex); } }
    public void SaveAll() { saveTimer?.Stop(); foreach (var w in Dock.Widgets.OfType<NoteWidget>()) w.Detach(); Store.Save("dock-settings", Settings); Store.Save("dock-data", Data); }
    public void ApplySettings()
    {
        Settings.Normalize(); Motion.Configure(Settings); SaveSettings();
        TaskLogic.Sync(Data, Settings.TaskDefaultMinutes);
        ApplyMode();
        SettingsChanged?.Invoke();
    }

    public void ShowSettings()
    {
        if (settingsWindow == null) { settingsWindow = new SettingsWindow(this); settingsWindow.Closed += (_, _) => settingsWindow = null; }
        settingsWindow.Show(); settingsWindow.Activate();
        if (settingsWindow.WindowState == WindowState.Minimized) settingsWindow.WindowState = WindowState.Normal;
    }
    public void Notify(string title, string text)
    {
        tray?.ShowBalloonTip(5000, title, text, Forms.ToolTipIcon.Info);
        Bot?.Character.Pulse();
    }
    public void Quit() => Shutdown();
    protected override void OnExit(ExitEventArgs e)
    {
        tick?.Stop(); follow?.Stop(); Updates?.Dispose();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= PowerChanged;
        try { if (Dock != null) { foreach (var w in Dock.Widgets.OfType<NoteWidget>()) w.Detach(); Dock.Detach(); } } catch { }
        if (Data != null) SaveData();
        clipboard?.Dispose();
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        openWait?.Unregister(null); exitWait?.Unregister(null); openEvent?.Dispose(); exitEvent?.Dispose(); mutex?.Dispose();
        base.OnExit(e);
    }
}
