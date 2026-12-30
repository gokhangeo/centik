using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Centik;

internal sealed class LaunchWidget : DockWidget
{
    public LaunchWidget(App app, WidgetEntry entry, string title, string subtitle, string action, Action launch)
        : base(app, entry, 112)
    {
        var stack = new StackPanel();
        stack.Children.Add(Caption(title));
        stack.Children.Add(UI.Wrap(subtitle, 12, UI.Muted));
        var button = UI.Button(action, launch, true);
        button.Margin = new(0, 10, 0, 0);
        stack.Children.Add(button);
        Child = stack;
    }
}

internal static class FeatureTheme
{
    internal static readonly string[] Names = { "Gece", "Kış", "İlkbahar", "Sonbahar", "Fenerbahçe" };
    internal static Brush Card(DockSettings settings)
    {
        if (settings.CardTheme == "Gece") return DockWidget.CardBrush(settings.CardOpacity);
        var (start,end,glow) = settings.CardTheme switch
        {
            "Kış" => ("#344C65","#152231","#507B9A"),
            "İlkbahar" => ("#335D4B","#182A23","#637F59"),
            "Sonbahar" => ("#62412B","#2B201B","#825135"),
            "Fenerbahçe" => ("#233C79","#101F45","#887331"),
            _ => ("#2B2825","#171615","#4C423A")
        };
        Color C(string hex) { var c = UI.ColorOf(hex); c.A = (byte)Math.Round(255 * settings.CardOpacity); return c; }
        var brush = new LinearGradientBrush(C(start), C(end), 105);
        if (!settings.ReduceMotion && SystemParameters.ClientAreaAnimation)
        {
            // A slow color transition on the retained compositor; no per-frame managed callbacks.
            brush.GradientStops[0].BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(C(start), C(glow), new Duration(TimeSpan.FromSeconds(5))) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(1) });
        }
        return brush;
    }
}

internal static partial class FeatureWindows
{
    private static readonly System.Collections.Generic.Dictionary<string, Window> open = new();
    internal static Window? Open(string key, string title, double width, double height)
    {
        if (open.TryGetValue(key, out var current)) { current.Show(); current.WindowState = WindowState.Normal; current.Activate(); return null; }
        var window = new Window { Title = title, Width = width, Height = height, MinWidth = 340, MinHeight = 260, WindowStartupLocation = WindowStartupLocation.CenterScreen, Background = UI.Brush("#151412"), Foreground = UI.Ink, FontFamily = UI.Body };
        window.SourceInitialized += (_, _) => Native.DarkTitleBar(window);
        window.Closed += (_, _) => open.Remove(key);
        open[key] = window; return window;
    }
    internal static StackPanel Panel(double padding = 20) => new() { Margin = new Thickness(padding) };
    internal static Button ActionButton(string title, Action action, bool primary = false)
    { var b = UI.Button(title, action, primary); b.Margin = new Thickness(0, 5, 0, 5); return b; }
    internal static TextBox Field(string initial = "") => new() { Text = initial, Margin = new Thickness(0, 5, 0, 5), Padding = new Thickness(8), Foreground = UI.Ink, Background = UI.Brush("#292725") };
    internal static void Browse(string url) { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { MessageBox.Show("Bağlantı açılamadı: " + ex.Message, "Çentik"); } }
    internal static void Control(App app)
    {
        var w = Open("kontrol", "Çentik · Kontrol merkezi", 440, 600); if (w == null) return;
        var p = Panel(); w.Content = new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        p.Children.Add(UI.T("Kontrol merkezi", 23, UI.Ink, FontWeights.SemiBold));
        p.Children.Add(UI.T("Ses ve medya", 14, UI.Accent));
        var buttons = new UniformGrid { Columns = 3 };
        foreach (var item in new[] { ("Sesi azalt", 0xAE), ("Sessiz", 0xAD), ("Sesi artır", 0xAF), ("Önceki", 0xB1), ("Oynat / duraklat", 0xB3), ("Sonraki", 0xB0) })
            buttons.Children.Add(ActionButton(item.Item1, () => MediaKey(item.Item2)));
        p.Children.Add(buttons);
        p.Children.Add(ActionButton("Ses ayarları", () => Browse("ms-settings:sound")));
        p.Children.Add(ActionButton("Ekran ve parlaklık", () => Browse("ms-settings:display")));
        p.Children.Add(ActionButton("Wi-Fi / ağ", () => Browse("ms-settings:network-wifi")));
        p.Children.Add(ActionButton("Bluetooth", () => Browse("ms-settings:bluetooth")));
        var stat = UI.Wrap("", 13, UI.Ink);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        void Refresh() { stat.Text = "Sistem: " + SystemStat.Usage() + "\nÇentik RAM: " + (Process.GetCurrentProcess().WorkingSet64 / 1024 / 1024) + " MB"; }
        timer.Tick += (_, _) => Refresh(); w.Closed += (_, _) => timer.Stop();
        p.Children.Add(UI.T("Performans", 14, UI.Accent)); p.Children.Add(stat);
        p.Children.Add(ActionButton("GPU ve işlemler · Görev Yöneticisi", () => Browse("taskmgr.exe")));
        p.Children.Add(UI.T("Kart teması", 14, UI.Accent));
        var theme = new ComboBox { ItemsSource = FeatureTheme.Names, SelectedItem = app.Settings.CardTheme, Margin = new(0,5,0,8) };
        theme.SelectionChanged += (_, _) => { if (theme.SelectedItem is string name) { app.Settings.CardTheme = name; app.ApplySettings(); } };
        p.Children.Add(theme);
        p.Children.Add(UI.Wrap("Tam ekran modunda Çentik gizlenir; bot takibi durur. FPS artışı garanti edilmez.", 12, UI.Muted));
        Refresh(); timer.Start(); w.Show(); w.Activate();
    }
    [DllImport("user32.dll")] private static extern void keybd_event(byte bVk, byte scan, uint flags, UIntPtr extra);
    private static void MediaKey(int key) { keybd_event((byte)key, 0, 0, UIntPtr.Zero); keybd_event((byte)key, 0, 2, UIntPtr.Zero); }
}

internal static class SystemStat
{
    [StructLayout(LayoutKind.Sequential)] private struct MemoryStatus
    { public uint Length, Load; public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual; }
    [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    private static long lastIdle, lastTotal;
    internal static string Usage()
    {
        var memory = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        string ram = GlobalMemoryStatusEx(ref memory) ? $"RAM %{memory.Load}" : "RAM —";
        string cpu = "CPU —";
        if (GetSystemTimes(out long idle,out long kernel,out long user))
        {
            long total = kernel+user, delta = total-lastTotal;
            if (lastTotal > 0 && delta > 0) cpu = $"CPU %{Math.Clamp(100.0 * (delta - (idle-lastIdle)) / delta, 0, 100):0}";
            lastIdle=idle; lastTotal=total;
        }
        return $"{cpu} · {ram}";
    }
}
