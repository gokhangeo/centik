using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Centik;

internal sealed class SettingsWindow : Window
{
    private readonly App app;
    private readonly ContentControl page = new();
    private readonly StackPanel nav = new() { Margin = new(14, 18, 10, 18) };
    private readonly DispatcherTimer apply = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private string current = "dok";
    private const string ListFormat = "CentikSettingsWidget";

    public SettingsWindow(App app)
    {
        this.app = app;
        Title = "Çentik Ayarları"; Width = 860; Height = 660; MinWidth = 720; MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = UI.Brush("#121110"); Foreground = UI.Ink; FontFamily = UI.Body; FontSize = 13;
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/island.ico"));
        SourceInitialized += (_, _) => Native.DarkTitleBar(this);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(210) }); grid.ColumnDefinitions.Add(new());
        var side = new Border { Background = UI.Brush("#181715"), Child = nav };
        grid.Children.Add(side);
        var scroll = new ScrollViewer { Content = page, Padding = new(24, 20, 24, 20) };
        Grid.SetColumn(scroll, 1); grid.Children.Add(scroll);
        Content = grid;
        apply.Tick += (_, _) => { apply.Stop(); app.ApplySettings(); };
        app.SettingsChanged += OnSettingsChanged;
        app.Updates.Changed += OnUpdatesChanged;
        Closed += (_, _) => { if (apply.IsEnabled) { apply.Stop(); app.ApplySettings(); } app.SettingsChanged -= OnSettingsChanged; app.Updates.Changed -= OnUpdatesChanged; };
        BuildNav(); Show("dok");
    }
    private TextBlock? updateStatus; private Button? downloadButton, installButton;
    private void OnSettingsChanged() { if (current == "widgetlar" && !apply.IsEnabled) Dispatcher.BeginInvoke(() => Show("widgetlar")); }
    private void OnUpdatesChanged() => Dispatcher.BeginInvoke(RefreshUpdate);

    private static readonly (string Id, string Name)[] Pages =
    {
        ("dok", "Dok"), ("bot", "Bot"), ("widgetlar", "Widget'lar"), ("widget-ayarlari", "Widget ayarları"), ("genel", "Genel"), ("hakkinda", "Hakkında"),
    };
    private void BuildNav()
    {
        nav.Children.Clear();
        var brand = UI.T("Çentik", 22, UI.Accent, FontWeights.SemiBold); brand.FontFamily = UI.Display; brand.Margin = new(10, 0, 0, 18);
        nav.Children.Add(brand);
        foreach (var (id, name) in Pages)
        {
            var b = new Button { Content = name, HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new(0, 1, 0, 1), Padding = new(12, 8, 12, 8), Tag = new CornerRadius(9), Background = id == current ? UI.Brush("#2A2724") : Brushes.Transparent, Foreground = id == current ? UI.Ink : UI.Muted };
            b.Click += (_, _) => Show(id);
            nav.Children.Add(b);
        }
    }
    private void Show(string id)
    {
        current = id; BuildNav();
        var panel = new StackPanel { MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Left };
        var title = UI.T(Pages.First(p => p.Id == id).Name, 24, UI.Ink, FontWeights.SemiBold); title.FontFamily = UI.Display; title.Margin = new(0, 0, 0, 14);
        panel.Children.Add(title);
        switch (id)
        {
            case "dok": DockPage(panel); break;
            case "bot": BotPage(panel); break;
            case "widgetlar": WidgetsPage(panel); break;
            case "widget-ayarlari": WidgetOptionsPage(panel); break;
            case "genel": GeneralPage(panel); break;
            default: AboutPage(panel); break;
        }
        page.Content = panel;
    }
    private DockSettings S => app.Settings;
    private void Now() { apply.Stop(); app.ApplySettings(); }
    private void Soon() { apply.Stop(); apply.Start(); }

    private void DockPage(StackPanel p)
    {
        p.Children.Add(UI.Section("Dok biçimi",
            UI.Labeled("Biçim", UI.Choice(new[] { ("Bot", "Bot: üzerine gelince açılır"), ("Kenar", "Kenara sabit dok") }, S.Mode, v => { S.Mode = v; Now(); Show("dok"); })),
            UI.Wrap(S.Mode == "Bot" ? "Dok kapalıyken ekranda yalnızca bot durur. Bota yaklaşınca dok açılır. Simgelerin üzerine gelince yan kart açılır; uzaklaşınca yalnızca bot kalır. Botu sürükleyip istediğin ekrana, istediğin yere taşıyabilirsin." : "Dok seçtiğin ekranın kenarında durur. Fare botun üzerine geldiğinde simgeler, simgelerin üzerine geldiğinde yan kartlar açılır.", 12, UI.Muted)));
        if (S.Mode == "Kenar")
        {
            var screens = Forms.Screen.AllScreens.Select((s, i) => (s.DeviceName, $"Ekran {i + 1}{(s.Primary ? " (birincil)" : "")} · {s.Bounds.Width}×{s.Bounds.Height}")).Prepend(("", "Birincil ekran"));
            p.Children.Add(UI.Section("Konum",
                UI.Labeled("Kenar", UI.Choice(new[] { ("Left", "Sol"), ("Right", "Sağ"), ("Top", "Üst"), ("Bottom", "Alt") }, S.Edge, v => { S.Edge = v; Now(); })),
                UI.Labeled("Ekran", UI.Choice(screens, S.Monitor, v => { S.Monitor = v; Now(); })),
                UI.Labeled("Hizalama", UI.Choice(new[] { ("Start", "Başta"), ("Center", "Ortada"), ("End", "Sonda") }, S.Align, v => { S.Align = v; Now(); })),
                UI.Labeled("Kenar boşluğu", UI.Slider(0, 60, S.EdgeMargin, 2, v => { S.EdgeMargin = (int)v; Soon(); })),
                UI.Switch("Otomatik gizle: fare kenara gelince göster", S.AutoHide, v => { S.AutoHide = v; Now(); })));
        }
        p.Children.Add(UI.Section("Görünüm",
            UI.Labeled("Boyut", UI.Slider(70, 150, S.Scale * 100, 5, v => { S.Scale = v / 100; Soon(); })),
            UI.Switch("Şeffaf simge paneli", S.GlassRail, v => { S.GlassRail = v; Now(); }),
            UI.Labeled("Cam panel opaklığı", UI.Slider(40, 100, S.GlassOpacity * 100, 2, v => { S.GlassOpacity = v / 100; Soon(); })),
            UI.Switch("Fare uzaklaşınca yalnızca bot kalsın", S.CollapseOnLeave, v => { S.CollapseOnLeave = v; Now(); }),
            UI.Switch("Diğer pencerelerin üzerinde tut", S.KeepAboveWindows, v => { S.KeepAboveWindows = v; Now(); }),
            UI.Labeled("Kart opaklığı", UI.Slider(50, 100, S.CardOpacity * 100, 2, v => { S.CardOpacity = v / 100; Soon(); })),
            UI.Switch("Tam ekran uygulamalarda gizle", S.HideFullscreen, v => { S.HideFullscreen = v; Now(); }),
            UI.Switch("Hareketleri azalt", S.ReduceMotion, v => { S.ReduceMotion = v; Now(); })));
    }

    private void BotPage(StackPanel p)
    {
        var preview = new BotCharacter { Width = 110, Height = 110, Shape = S.BotShape, BodyColor = S.BotColor, Margin = new(0, 6, 0, 6) };
        var previewHost = new Border { Background = UI.Brush("#2A2724"), CornerRadius = new(20), Padding = new(16), HorizontalAlignment = HorizontalAlignment.Left, Child = preview };
        previewHost.MouseMove += (_, e) => { var pt = e.GetPosition(preview); preview.LookAt((pt.X - 55) / 120, (pt.Y - 55) / 100); };
        previewHost.MouseLeave += (_, _) => preview.LookAt(0, 0);
        var shapes = new WrapPanel();
        foreach (var (id, name) in BotLooks.Shapes)
        {
            var mini = new BotCharacter { Width = 46, Height = 46, Shape = id, BodyColor = S.BotColor, IsHitTestVisible = false };
            var stack = new StackPanel(); stack.Children.Add(mini); var label = UI.T(name.Split(' ')[0], 11, UI.Muted); label.HorizontalAlignment = HorizontalAlignment.Center; stack.Children.Add(label);
            var b = new Button { Content = stack, Width = 86, Padding = new(6), Margin = new(0, 0, 8, 8), Tag = new CornerRadius(14), Background = S.BotShape == id ? UI.Brush("#3A3428") : UI.Brush("#1FFFFFFF"), ToolTip = name };
            b.Click += (_, _) => { S.BotShape = id; Now(); Show("bot"); };
            shapes.Children.Add(b);
        }
        var colors = new WrapPanel();
        foreach (var (hex, name) in BotLooks.Colors)
        {
            bool selected = string.Equals(S.BotColor, hex, StringComparison.OrdinalIgnoreCase);
            var b = new Button { Width = 34, Height = 34, MinHeight = 0, Padding = new(0), Margin = new(0, 0, 8, 8), Tag = new CornerRadius(17), Background = UI.Brush(hex), ToolTip = name, BorderBrush = selected ? UI.Accent : UI.Line, BorderThickness = new(selected ? 2.5 : 1) };
            b.Click += (_, _) => { S.BotColor = hex; Now(); Show("bot"); };
            colors.Children.Add(b);
        }
        p.Children.Add(UI.Section("Önizleme", previewHost, UI.Wrap("Bot fareyi gözleriyle takip eder, göz kırpar, nefes alır gibi süzülür. Üzerine gelince ya da dok açıkken mutlu görünür.", 12, UI.Muted)));
        p.Children.Add(UI.Section("Şekil", shapes));
        p.Children.Add(UI.Section("Renk", colors));
        p.Children.Add(UI.Section("Boyut ve yön",
            UI.Labeled("Bot boyutu", UI.Slider(40, 120, S.BotSize, 4, v => { S.BotSize = v; Soon(); })),
            UI.Labeled("Dokun açılış yönü", UI.Choice(new[] { ("Auto", "Otomatik (bota göre)"), ("Vertical", "Dikey sütun (sağa/sola)"), ("Horizontal", "Yatay satır (aşağı/yukarı)") }, S.BotDirection, v => { S.BotDirection = v; Now(); })),
            UI.Wrap("Otomatik: bot ekranın üst ya da alt kenarına yakınsa dok yatay açılır, değilse yanına dikey açılır. Dok her zaman ekranın içinde kalır.", 12, UI.Muted),
            UI.Button("Botu ekranın ortasına getir", () => { var wa = (Forms.Screen.PrimaryScreen ?? Forms.Screen.AllScreens[0]).WorkingArea; var r = app.Bot.PixelRect; Native.Move(app.Bot, wa.Left + (wa.Width - r.Width) / 2, wa.Top + (wa.Height - r.Height) / 2); app.Bot.SavePosition(); })));
    }

    private void WidgetsPage(StackPanel p)
    {
        p.Children.Add(UI.Wrap("Dokta yalnızca kullandığın widget'lar, senin sıranla durur. Soldaki listeye sürükleyerek ekle, listede sürükleyerek sırala, sağa geri sürükleyerek kaldır. Aynısını dokun kendisinde de yapabilirsin: kartları sürükle, × ile kaldır, + ile ekle.", 12, UI.Muted));
        var grid = new Grid { Margin = new(0, 12, 0, 0) };
        grid.ColumnDefinitions.Add(new()); grid.ColumnDefinitions.Add(new() { Width = new GridLength(16) }); grid.ColumnDefinitions.Add(new());
        var dock = new ListBox { Height = 360, AllowDrop = true };
        var catalog = new ListBox { Height = 360, AllowDrop = true };
        foreach (var w in S.Widgets) dock.Items.Add(new ListBoxItem { Content = Row(WidgetCatalog.Name(w.Type), w.Type == "not" ? "Not · " + w.Id[^4..] : null), Tag = "dock:" + w.Id });
        foreach (var k in WidgetCatalog.Addable(S.Widgets)) catalog.Items.Add(new ListBoxItem { Content = Row(k.Name, k.Description), Tag = "catalog:" + k.Type });
        if (S.Widgets.Count == 0) dock.Items.Add(new ListBoxItem { Content = UI.Wrap("Dok boş. Sağdan bir widget sürükle.", 12, UI.Muted), IsEnabled = false });
        EnableDrag(dock); EnableDrag(catalog);
        dock.Drop += (_, e) =>
        {
            if (e.Data.GetData(ListFormat) is not string tag) return;
            int index = InsertIndex(dock, e);
            if (tag.StartsWith("catalog:")) { var entry = WidgetEntry.Create(tag[8..]); S.Widgets.Insert(Math.Clamp(index, 0, S.Widgets.Count), entry); }
            else
            {
                var id = tag[5..]; var item = S.Widgets.FirstOrDefault(w => w.Id == id); if (item == null) return;
                int old = S.Widgets.IndexOf(item); S.Widgets.RemoveAt(old); if (index > old) index--; S.Widgets.Insert(Math.Clamp(index, 0, S.Widgets.Count), item);
            }
            Now(); Show("widgetlar");
        };
        catalog.Drop += (_, e) => { if (e.Data.GetData(ListFormat) is string tag && tag.StartsWith("dock:")) app.RemoveWidget(tag[5..]); };
        var left = new StackPanel(); left.Children.Add(UI.T("Dokta", 12, UI.Muted, FontWeights.SemiBold)); left.Children.Add(dock);
        var right = new StackPanel(); right.Children.Add(UI.T("Eklenebilir", 12, UI.Muted, FontWeights.SemiBold)); right.Children.Add(catalog);
        Grid.SetColumn(right, 2); grid.Children.Add(left); grid.Children.Add(right);
        p.Children.Add(grid);
        var buttons = new WrapPanel { Margin = new(0, 10, 0, 0) };
        string? Selected() => (dock.SelectedItem as ListBoxItem)?.Tag is string t && t.StartsWith("dock:") ? t[5..] : null;
        void Shift(int delta)
        {
            var id = Selected(); var item = S.Widgets.FirstOrDefault(w => w.Id == id); if (item == null) return;
            int i = S.Widgets.IndexOf(item), j = Math.Clamp(i + delta, 0, S.Widgets.Count - 1); if (i == j) return;
            S.Widgets.RemoveAt(i); S.Widgets.Insert(j, item); Now(); Show("widgetlar");
        }
        buttons.Children.Add(UI.Button("Yukarı", () => Shift(-1)));
        buttons.Children.Add(UI.Button("Aşağı", () => Shift(1)));
        buttons.Children.Add(UI.Button("Kaldır", () => { if (Selected() is string id) app.RemoveWidget(id); }));
        buttons.Children.Add(UI.Button("Seçileni ekle", () => { if ((catalog.SelectedItem as ListBoxItem)?.Tag is string t) app.AddWidget(t[8..]); }, true));
        buttons.Children.Add(UI.Button("Varsayılanlara dön", () => { S.Widgets = WidgetCatalog.Defaults(); Now(); Show("widgetlar"); }));
        p.Children.Add(buttons);
    }
    private static FrameworkElement Row(string name, string? detail)
    {
        var s = new StackPanel(); s.Children.Add(UI.T(name, 13, UI.Ink, FontWeights.SemiBold));
        if (detail != null) s.Children.Add(UI.Wrap(detail, 11, UI.Muted));
        return s;
    }
    private static void EnableDrag(ListBox list)
    {
        Point start = default; ListBoxItem? source = null;
        list.PreviewMouseLeftButtonDown += (_, e) => { start = e.GetPosition(list); source = ItemAt(list, e.OriginalSource as DependencyObject); };
        list.PreviewMouseMove += (_, e) =>
        {
            if (source?.Tag is not string tag || e.LeftButton != MouseButtonState.Pressed) return;
            var p = e.GetPosition(list);
            if (Math.Abs(p.X - start.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(p.Y - start.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            var item = source; source = null;
            DragDrop.DoDragDrop(item, new DataObject(ListFormat, tag), DragDropEffects.Move);
        };
        list.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(ListFormat) ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
    }
    private static ListBoxItem? ItemAt(ListBox list, DependencyObject? d)
    {
        while (d != null && d != list) { if (d is ListBoxItem item) return item; d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d); }
        return null;
    }
    private int InsertIndex(ListBox list, DragEventArgs e)
    {
        int count = S.Widgets.Count;
        for (int i = 0; i < list.Items.Count && i < count; i++)
        {
            if (list.Items[i] is not ListBoxItem item || !item.IsVisible) continue;
            var pos = e.GetPosition(item);
            if (pos.Y < item.ActualHeight / 2) return i;
        }
        return count;
    }

    private void WidgetOptionsPage(StackPanel p)
    {
        p.Children.Add(UI.Section("Dijital saat",
            UI.Switch("Saniyeyi göster", S.ClockSeconds, v => { S.ClockSeconds = v; Now(); }),
            UI.Switch("Tarihi göster", S.ClockDate, v => { S.ClockDate = v; Now(); })));
        p.Children.Add(UI.Section("Analog saat",
            UI.Switch("Saniye ibresini göster", S.AnalogSeconds, v => { S.AnalogSeconds = v; Now(); }),
            UI.Switch("Tarihi göster", S.AnalogDate, v => { S.AnalogDate = v; Now(); })));
        p.Children.Add(UI.Section("Pil ve bağlantı",
            UI.Switch("Yüzdeyi gizle", S.PowerHidePercent, v => { S.PowerHidePercent = v; Now(); }),
            UI.Switch("Simgeleri gizle", S.PowerHideSymbol, v => { S.PowerHideSymbol = v; Now(); }),
            UI.Wrap("İkisi de gizliyse çerçeve bir halkaya dönüşür. Pili olmayan masaüstü bilgisayarlarda yalnızca bağlantı gösterilir.", 12, UI.Muted)));
        var waterLabel = UI.T(Fmt.Duration(S.WaterMinutes * 60), 12, UI.Muted);
        p.Children.Add(UI.Section("Su bardağı",
            UI.Labeled("Hatırlatma aralığı (dk)", UI.Slider(5, 240, S.WaterMinutes, 5, v => { S.WaterMinutes = (int)v; waterLabel.Text = Fmt.Duration(v * 60); Soon(); })), waterLabel,
            UI.Switch("Bardak boşalınca bildir", S.WaterNotify, v => { S.WaterNotify = v; Now(); })));
        var taskLabel = UI.T(S.TaskDefaultMinutes + " dakika", 12, UI.Muted);
        p.Children.Add(UI.Section("Görev geri sayımı",
            UI.Labeled("Varsayılan süre", UI.Slider(5, 120, S.TaskDefaultMinutes, 5, v => { S.TaskDefaultMinutes = (int)v; taskLabel.Text = (int)v + " dakika"; Soon(); })), taskLabel,
            UI.Switch("Süre bitince ses çal", S.TaskSound, v => { S.TaskSound = v; Now(); })));
        var clipLabel = UI.T(S.ClipboardMax + " kayıt (sabitlenenler hariç)", 12, UI.Muted);
        p.Children.Add(UI.Section("Pano",
            UI.Switch("Kopyalanan metinleri otomatik ekle", S.ClipboardAutoCapture, v => { S.ClipboardAutoCapture = v; Now(); }),
            UI.Labeled("En fazla kayıt", UI.Slider(10, 100, S.ClipboardMax, 5, v => { S.ClipboardMax = (int)v; clipLabel.Text = (int)v + " kayıt (sabitlenenler hariç)"; Soon(); })), clipLabel,
            UI.Wrap("Pano widget'ı dokta değilse hiçbir şey kaydedilmez. Parola yöneticilerinin “izleme dışı” işaretlediği içerik atlanır. Kayıtlar yalnızca bu bilgisayarda tutulur.", 12, UI.Muted),
            UI.Button("Pano geçmişini temizle (sabitlenenler kalır)", () => { app.Data.Clips.RemoveAll(c => !c.Pinned); app.DataChangedSave(); })));
    }

    private void GeneralPage(StackPanel p)
    {
        bool startup = false; try { startup = StartupService.Enabled(); } catch { }
        p.Children.Add(UI.Section("Başlangıç",
            UI.Switch("Windows ile başlat", startup, v => { try { StartupService.Set(v); } catch (Exception ex) { app.Store.Log(ex); } })));
        updateStatus = UI.Wrap("", 12, UI.Muted);
        downloadButton = UI.Button("İndir", () => _ = app.Updates.Download());
        installButton = UI.Button("Kur ve yeniden başlat", async () => { try { await UpdateHandoff.Prepare(app); } catch (Exception ex) { if (updateStatus != null) updateStatus.Text = ex.Message; } }, true);
        var row = new WrapPanel { Margin = new(0, 8, 0, 0) };
        row.Children.Add(UI.Button("Şimdi denetle", () => _ = app.Updates.Check(true)));
        row.Children.Add(downloadButton); row.Children.Add(installButton);
        p.Children.Add(UI.Section("Güncellemeler",
            UI.T("Yüklü sürüm: " + OfficialUpdates.InstalledVersion, 13),
            UI.Switch("Güncellemeleri otomatik denetle", S.AutoCheckUpdates, v => { S.AutoCheckUpdates = v; Now(); }),
            UI.Switch("Her açılışta denetle", S.CheckEveryStartup, v => { S.CheckEveryStartup = v; Now(); }),
            UI.Switch("Kurulu sürümü otomatik indir, kur ve yeniden başlat", S.AutoInstallUpdates, v => { S.AutoInstallUpdates = v; Now(); }),
            UI.Switch("Açılışta doku göster", S.OpenDockOnStartup, v => { S.OpenDockOnStartup = v; Now(); }),
            updateStatus, row));
        RefreshUpdate();
        p.Children.Add(UI.Section("Veriler",
            UI.Wrap("Ayarlar, görevler, notlar, pano ve kısayollar yalnızca bu bilgisayarda saklanır: " + app.Store.DirectoryPath, 12, UI.Muted),
            UI.Button("Veri klasörünü aç", () => { try { Process.Start(new ProcessStartInfo(app.Store.DirectoryPath) { UseShellExecute = true }); } catch (Exception ex) { app.Store.Log(ex); } })));
    }
    private void RefreshUpdate()
    {
        if (updateStatus == null || downloadButton == null || installButton == null) return;
        var u = app.Updates;
        updateStatus.Text = u.Status;
        downloadButton.IsEnabled = !u.Busy && u.Available != null && u.VerifiedSetup == null;
        installButton.IsEnabled = !u.Busy && u.VerifiedSetup != null;
    }

    private void AboutPage(StackPanel p)
    {
        p.Children.Add(UI.Section("Çentik",
            UI.Wrap("Ekranında yaşayan küçük bir bot ve ondan açılan yan dok. Görev geri sayımı, saatler, pil ve bağlantı, altı haftalık seri, su bardağı, yapışkan notlar, pano ve kısayol dosyaları; yalnızca kullandıkların, senin sıranla.", 13),
            UI.T("Sürüm " + OfficialUpdates.InstalledVersion, 12, UI.Muted)));
        p.Children.Add(UI.Section("Kısayollar",
            UI.Wrap("• Bota tıkla: doku aç/kapat\n• Botu sürükle: istediğin yere taşı\n• Bota sağ tıkla: görünüm, renk, dok biçimi\n• Kartı sürükle: sırala · × ya da sağ tık: kaldır · +: widget ekle\n• Esc: doku kapat", 13)));
        p.Children.Add(UI.Section("Kaynak kodu ve lisans",
            UI.Wrap("MIT lisanslı. Kaynak kodu ve sürümler: github.com/gokhangeo/centik", 13),
            UI.Button("Sürümler sayfasını aç", () => { try { Process.Start(new ProcessStartInfo("https://github.com/gokhangeo/centik/releases") { UseShellExecute = true }); } catch { } })));
    }
}
