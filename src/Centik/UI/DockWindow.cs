using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Centik;

// The dock: a stack of widget cards. In "Bot" mode it grows out of the bot when
// clicked and folds back into it; in "Kenar" mode it stays on a screen edge
// (optionally hiding until the pointer reaches that edge).
internal sealed class DockWindow : Window
{
    private const string CardFormat = "CentikCard";
    private readonly App app;
    private readonly Grid root = new() { Margin = new(10) };
    private readonly ScaleTransform zoom = new(1, 1);
    private readonly TranslateTransform slide = new();
    private readonly ScrollViewer scroller = new() { Focusable = false, Padding = new(0) };
    private readonly StackPanel stack = new();
    private readonly List<DockWidget> widgets = new();
    private readonly Popup gallery = new() { StaysOpen = false, AllowsTransparency = true, Placement = PlacementMode.Mouse, PopupAnimation = PopupAnimation.Fade };
    private readonly DispatcherTimer pointer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private BotCharacter? headerBot;
    private Border? railSurface, detailSurface;
    private ContentControl? detailContent;
    private readonly Dictionary<string, FrameworkElement> glassHosts = new();
    private readonly Dictionary<string, Button> railButtons = new();
    private string? selectedId;
    private bool Glass => app.Settings.GlassRail;
    private int holds, repositioning;
    private bool draggingOut, horizontal, edgeShown = true, suppressed, collapsing, menuOpen, wasDown = true;
    private DateTime? leftAt, botHoverAt, railHoverAt;
    private string? hoveredRail;
    private bool edgeCompact, hoverBlocked;
    private Point? edgeAnchor;
    private FrameworkElement? headerTile;
    private string? dragCardId;
    private Point cardDragStart; private FrameworkElement? cardDragHost;

    public DockWindow(App app)
    {
        this.app = app;
        Title = "Çentik"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = app.Settings.KeepAboveWindows; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight; ShowActivated = false;
        FontFamily = UI.Body; UseLayoutRounding = true; Foreground = UI.Ink;
        var group = new TransformGroup(); group.Children.Add(zoom); group.Children.Add(slide);
        root.RenderTransform = group;
        scroller.Content = stack; root.Children.Add(scroller);
        Content = root;
        SourceInitialized += (_, _) => Native.MakeToolWindow(this);
        SizeChanged += (_, _) => QueueReposition();
        DpiChanged += (_, _) => QueueReposition();
        // PointerTick controls dismissal, so opening a widget or popup does not close the rail prematurely.
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && BotMode && Expanded && Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase) Collapse(); };
        scroller.PreviewMouseWheel += HorizontalWheel;
        pointer.Tick += (_, _) => PointerTick();
        ContextMenuOpening += (_, _) => menuOpen = true; ContextMenuClosing += (_, _) => menuOpen = false;
    }

    public bool BotMode => app.Settings.Mode == "Bot";
    public bool Expanded { get; private set; }
    public DateTime LastCollapse { get; private set; }
    public bool DraggingOut => draggingOut;
    public void Hold(bool on) { holds = Math.Max(0, holds + (on ? 1 : -1)); }
    public void BeginDragOut() { draggingOut = true; Hold(true); }
    public void EndDragOut() { draggingOut = false; Hold(false); }
    private bool Busy => holds > 0 || gallery.IsOpen || menuOpen || dragCardId != null || widgets.Any(w => w.Busy);
    public IEnumerable<DockWidget> Widgets => widgets;
    public BotCharacter? HeaderBot => headerBot;

    // ---------- building ----------
    public void Rebuild()
    {
        foreach (var w in widgets) w.Detach();
        if (detailContent != null) detailContent.Content = null;
        if (railSurface != null) railSurface.Child = null;
        root.Children.Clear();
        railSurface = detailSurface = null; detailContent = null;
        glassHosts.Clear(); railButtons.Clear();
        widgets.Clear(); stack.Children.Clear(); headerBot = null; headerTile = null; hoveredRail = null; railHoverAt = null;
        var s = app.Settings;
        horizontal = BotMode ? ChooseHorizontal() : s.Edge is "Top" or "Bottom";
        Topmost = s.KeepAboveWindows;
        stack.Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical;
        stack.LayoutTransform = new ScaleTransform(s.Scale, s.Scale);
        scroller.VerticalScrollBarVisibility = horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Hidden;
        scroller.HorizontalScrollBarVisibility = horizontal ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled;
        ApplyMaxSize();
        if (Glass) BuildGlassLayout(); else root.Children.Add(scroller);
        if (!BotMode) { headerTile = HeaderBotTile(); stack.Children.Add(Spaced(headerTile)); }
        foreach (var entry in s.Widgets)
        {
            DockWidget widget;
            try { widget = DockWidget.Create(app, entry); }
            catch (Exception ex) { app.Store.Log(ex); continue; }
            widgets.Add(widget);
            if (Glass)
            {
                widget.Background = Brushes.Transparent;
                widget.BorderThickness = new(0);
                glassHosts[entry.Id] = Host(widget);
                var button = RailButton(Glyph(entry.Type), WidgetCatalog.Name(entry.Type), () => SelectGlass(entry.Id, true, false));
                railButtons[entry.Id] = button;
                AttachRailDrag(button, widget);
                stack.Children.Add(button);
            }
            else stack.Children.Add(Spaced(Host(widget)));
        }
        if (Glass)
        {
            stack.Children.Add(RailButton("M 12,4 L 12,20 M 4,12 L 20,12", "Widget ekle", OpenGallery));
            stack.Children.Add(RailButton("M 12,3 L 14,7 L 18,6 L 21,10 L 18,13 L 19,17 L 15,21 L 12,18 L 8,21 L 5,17 L 6,13 L 3,10 L 6,6 L 10,7 Z M 15,12 A 3,3 0 1 1 9,12 A 3,3 0 1 1 15,12", "Ayarlar", app.ShowSettings));
            if (BotMode) stack.Children.Add(RailButton("M 5,7 L 12,14 L 19,7 M 5,12 L 12,19 L 19,12", "Bota küçült", Collapse));
            if (selectedId != null && glassHosts.ContainsKey(selectedId)) SelectGlass(selectedId, false);
            else { selectedId = null; UpdateRailSelection(); }
        }
        else stack.Children.Add(Spaced(AddTile()));
        if (!BotMode && edgeCompact) ApplyEdgeCompact();
        if (IsVisible) { UpdateLayout(); Reposition(); }
    }
    private Brush GlassBrush()
    {
        byte alpha = (byte)Math.Round(255 * app.Settings.GlassOpacity);
        var brush = new LinearGradientBrush(Color.FromArgb(alpha, 30, 44, 65), Color.FromArgb(alpha, 15, 21, 35), 125);
        brush.Freeze(); return brush;
    }
    private Border GlassSurface(double radius, double padding) => new()
    {
        CornerRadius = new(radius), Padding = new(padding), Background = GlassBrush(),
        BorderBrush = UI.Brush("#65C6DDFB"), BorderThickness = new(1),
    };
    private void BuildGlassLayout()
    {
        // The rail always faces the bot; the details grow toward free desktop space.
        var screen = TargetScreen(); var wa = screen.WorkingArea; var b = app.Bot.PixelRect;
        bool nearStart = BotMode
            ? (horizontal ? (b.Top + b.Bottom) / 2 < wa.Top + wa.Height / 2 : (b.Left + b.Right) / 2 < wa.Left + wa.Width / 2)
            : app.Settings.Edge is "Left" or "Top";
        var layout = new StackPanel { Orientation = horizontal ? Orientation.Vertical : Orientation.Horizontal };
        railSurface = GlassSurface(25, 4);
        railSurface.Child = scroller;
        var scale = app.Settings.Scale;
        detailContent = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, LayoutTransform = new ScaleTransform(scale, scale) };
        detailSurface = GlassSurface(23, 8); detailSurface.Child = detailContent;
        detailSurface.Visibility = Visibility.Collapsed;
        railSurface.HorizontalAlignment = detailSurface.HorizontalAlignment = HorizontalAlignment.Center;
        railSurface.VerticalAlignment = detailSurface.VerticalAlignment = VerticalAlignment.Top;
        detailSurface.Margin = horizontal ? new Thickness(0, nearStart ? 7 : 0, 0, nearStart ? 0 : 7) : new Thickness(nearStart ? 7 : 0, 0, nearStart ? 0 : 7, 0);
        if (nearStart) { layout.Children.Add(railSurface); layout.Children.Add(detailSurface); }
        else { layout.Children.Add(detailSurface); layout.Children.Add(railSurface); }
        root.Children.Add(layout);
    }
    private Button RailButton(string path, string tip, Action action)
    {
        var button = UI.IconButton(path, tip, action, 38, UI.Brush("#E9F4FF"), UI.Brush("#12E4F4FF"), true);
        button.Tag = new CornerRadius(13); button.Margin = new(2); button.BorderThickness = new(1);
        button.BorderBrush = Brushes.Transparent; button.Cursor = Cursors.Hand;
        return button;
    }
    private static string Glyph(string type) => type switch
    {
        "personel" => "M 15,7 A 4,4 0 1 1 7,7 A 4,4 0 1 1 15,7 M 3,21 L 3,18 Q 3,14 11,14 Q 19,14 19,18 L 19,21 M 19,4 Q 24,8 19,12",
        "drop" => "M 8,3 L 18,3 L 18,21 L 8,21 Z M 11,18 L 15,18 M 2,9 L 11,9 M 4,6 L 1,9 L 4,12",
        "ai" => "M 12,2 L 14,9 L 21,12 L 14,14 L 12,22 L 10,14 L 3,12 L 10,9 Z M 20,3 L 20,7 M 18,5 L 22,5",
        "kontrol" => "M 3,5 L 21,5 M 3,12 L 21,12 M 3,19 L 21,19 M 8,2 L 8,8 M 16,9 L 16,15 M 10,16 L 10,22",
        "gorev" => "M 13,2 L 4,14 L 11,14 L 10,22 L 20,10 L 13,10 Z",
        "dijital-saat" or "analog-saat" => "M 22,12 A 10,10 0 1 1 2,12 A 10,10 0 1 1 22,12 M 12,6 L 12,12 L 16,14",
        "pil" => "M 2,7 L 19,7 L 19,17 L 2,17 Z M 21,10 L 21,14 M 5,10 L 14,10 L 14,14 L 5,14 Z",
        "alti-hafta" => "M 3,5 L 21,5 L 21,21 L 3,21 Z M 7,2 L 7,8 M 17,2 L 17,8 M 3,10 L 21,10 M 7,14 L 9,14 M 15,14 L 17,14 M 7,18 L 9,18",
        "su" => "M 12,2 Q 4,12 4,15 A 8,8 0 0 0 20,15 Q 20,12 12,2 Z M 8,16 Q 9,19 13,19",
        "not" => "M 5,3 L 19,3 L 19,16 L 14,21 L 5,21 Z M 14,21 L 14,16 L 19,16 M 8,8 L 16,8 M 8,12 L 14,12",
        "pano" => "M 8,5 L 4,5 L 4,22 L 20,22 L 20,5 L 16,5 M 8,2 L 16,2 L 16,7 L 8,7 Z M 8,12 L 16,12 M 8,16 L 16,16",
        "dosyalar" => "M 2,6 L 9,6 L 12,9 L 22,9 L 22,20 L 2,20 Z",
        _ => "M 4,4 L 20,4 L 20,20 L 4,20 Z",
    };
    private void UpdateRailSelection()
    {
        foreach (var (id, button) in railButtons)
        {
            bool selected = id == selectedId;
            button.Background = UI.Brush(selected ? "#6082BAFC" : "#12E4F4FF");
            button.BorderBrush = selected ? UI.Brush("#C0A9D4FF") : Brushes.Transparent;
        }
    }
    private void SelectGlass(string id, bool interactive = true, bool toggle = true)
    {
        if (detailContent == null || detailSurface == null || !glassHosts.TryGetValue(id, out var host)) return;
        if (selectedId == id && !toggle) return;
        if (interactive && selectedId != null)
        {
            if (widgets.FirstOrDefault(w => w.Entry.Id == selectedId) is NoteWidget note) note.Detach();
            if (selectedId == id)
            {
                selectedId = null; detailContent.Content = null; detailSurface.Visibility = Visibility.Collapsed;
                UpdateRailSelection(); UpdateLayout(); Reposition(); return;
            }
        }
        selectedId = id; detailContent.Content = host; detailSurface.Visibility = Visibility.Visible;
        UpdateRailSelection();
        if (interactive)
        {
            detailSurface.Opacity = 0; Motion.To(detailSurface, OpacityProperty, 1, 220);
            UpdateLayout(); Reposition();
        }
    }
    private void AttachRailDrag(Button button, DockWidget widget)
    {
        Point start = default;
        button.PreviewMouseLeftButtonDown += (_, e) => start = e.GetPosition(button);
        button.PreviewMouseMove += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed || !button.IsMouseCaptured) return;
            var p = e.GetPosition(button);
            if (Math.Abs(start.X - p.X) < 7 && Math.Abs(start.Y - p.Y) < 7) return;
            dragCardId = widget.Entry.Id;
            try { DragDrop.DoDragDrop(button, new DataObject(CardFormat, widget.Entry.Id), DragDropEffects.Move); }
            catch (Exception ex) { app.Store.Log(ex); }
            finally { dragCardId = null; UpdateRailSelection(); }
        };
        button.AllowDrop = true;
        button.DragOver += (_, e) =>
        {
            if (widget is FilesWidget && e.Data.GetDataPresent(DataFormats.FileDrop) && !DraggingOut)
            {
                if (selectedId != widget.Entry.Id) SelectGlass(widget.Entry.Id);
                e.Effects = DragDropEffects.Copy; e.Handled = true; return;
            }
            if (!e.Data.GetDataPresent(CardFormat)) return;
            e.Effects = DragDropEffects.Move; e.Handled = true;
            button.BorderBrush = UI.Accent;
        };
        button.DragLeave += (_, _) => UpdateRailSelection();
        button.Drop += (_, e) =>
        {
            if (widget is FilesWidget && e.Data.GetDataPresent(DataFormats.FileDrop) && !DraggingOut)
            {
                if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && widget is FilesWidget files) files.AddPaths(paths);
                e.Handled = true; return;
            }
            if (!e.Data.GetDataPresent(CardFormat)) return;
            e.Handled = true; UpdateRailSelection();
            var id = (string)e.Data.GetData(CardFormat); var target = widget.Entry.Id;
            if (id == target) return;
            var p = e.GetPosition(button); bool after = horizontal ? p.X > button.ActualWidth / 2 : p.Y > button.ActualHeight / 2;
            Dispatcher.BeginInvoke(() => app.MoveWidget(id, target, after));
        };
    }
    private FrameworkElement Spaced(FrameworkElement e)
    {
        e.Margin = horizontal ? new Thickness(0, 0, 10, 0) : new Thickness(0, 0, 0, 10);
        e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = horizontal ? VerticalAlignment.Top : VerticalAlignment.Center;
        return e;
    }
    private FrameworkElement HeaderBotTile()
    {
        headerBot = new BotCharacter { Width = 52, Height = 52, Shape = app.Settings.BotShape, BodyColor = app.Settings.BotColor };
        var tile = new Border { Width = 72, Height = 72, CornerRadius = new(36), Child = headerBot, ToolTip = "Çentik · görünüm ve ayarlar için tıkla" };
        tile.MouseLeftButtonUp += (_, _) => { if (edgeCompact) SetEdgeCompact(false); else { var m = app.BotMenu(); m.PlacementTarget = tile; m.IsOpen = true; } };
        tile.MouseRightButtonUp += (_, _) => { var m = app.BotMenu(); m.PlacementTarget = tile; m.IsOpen = true; };
        return tile;
    }
    private FrameworkElement AddTile()
    {
        var b = UI.IconButton(Icons.Plus, "Widget ekle", () => { }, 40, UI.Ink, DockWidget.CardBrush(app.Settings.CardOpacity));
        b.BorderBrush = UI.Line; b.BorderThickness = new(1);
        b.Click += (_, _) => OpenGallery();
        return b;
    }
    public void OpenGallery()
    {
        if (!BotMode && edgeCompact) SetEdgeCompact(false);
        var panel = new StackPanel { Width = 290 };
        panel.Children.Add(UI.T("Widget ekle", 14, UI.Ink, FontWeights.SemiBold));
        var hint = UI.Wrap("Seçtiğin widget dokun sonuna eklenir. Kartları sürükleyerek sıralayabilirsin.", 11, UI.Muted); hint.Margin = new(0, 2, 0, 8); panel.Children.Add(hint);
        foreach (var kind in WidgetCatalog.Addable(app.Settings.Widgets))
        {
            var text = new StackPanel();
            text.Children.Add(UI.T(kind.Name, 13, UI.Ink, FontWeights.SemiBold));
            text.Children.Add(UI.Wrap(kind.Description, 11, UI.Muted));
            var row = new Button { Content = text, HorizontalContentAlignment = HorizontalAlignment.Left, Background = UI.Brush("#14FFFFFF"), Margin = new(0, 2, 0, 2), Padding = new(12, 8, 12, 8), Tag = new CornerRadius(12) };
            var type = kind.Type;
            row.Click += (_, _) => { gallery.IsOpen = false; app.AddWidget(type); };
            panel.Children.Add(row);
        }
        gallery.Child = new Border { Background = UI.Brush("#F2201E1C"), BorderBrush = UI.Line, BorderThickness = new(1), CornerRadius = new(16), Padding = new(14), Child = new ScrollViewer { Content = panel, MaxHeight = 460 } };
        gallery.PlacementTarget = this; gallery.IsOpen = true;
    }

    private FrameworkElement Host(DockWidget widget)
    {
        var host = new Grid { Tag = widget.Entry.Id, AllowDrop = true, Background = Brushes.Transparent };
        host.Children.Add(widget);
        var close = UI.IconButton(Icons.Close, "Kaldır", () => app.RemoveWidget(widget.Entry.Id), 22, UI.Ink, UI.Brush("#F0353230"));
        close.HorizontalAlignment = HorizontalAlignment.Right; close.VerticalAlignment = VerticalAlignment.Top; close.Margin = new(0, -7, -7, 0);
        close.Visibility = Visibility.Hidden; close.BorderBrush = UI.Line; close.BorderThickness = new(1);
        host.Children.Add(close);
        host.MouseEnter += (_, _) => close.Visibility = Visibility.Visible;
        host.MouseLeave += (_, _) => close.Visibility = Visibility.Hidden;
        var menu = new ContextMenu();
        void Item(string header, Action action) { var m = new MenuItem { Header = header }; m.Click += (_, _) => action(); menu.Items.Add(m); }
        Item("Kaldır", () => app.RemoveWidget(widget.Entry.Id));
        Item("Widget ekle…", OpenGallery);
        menu.Items.Add(new Separator());
        Item("Ayarlar…", app.ShowSettings);
        host.ContextMenu = menu;

        host.PreviewMouseLeftButtonDown += (_, e) =>
        {
            cardDragHost = Interactive(e.OriginalSource as DependencyObject) ? null : host;
            cardDragStart = e.GetPosition(this);
        };
        host.PreviewMouseMove += (_, e) =>
        {
            if (cardDragHost != host || e.LeftButton != MouseButtonState.Pressed) return;
            var p = e.GetPosition(this);
            if (Math.Abs(p.X - cardDragStart.X) < 6 && Math.Abs(p.Y - cardDragStart.Y) < 6) return;
            cardDragHost = null; dragCardId = widget.Entry.Id; host.Opacity = 0.45;
            try { DragDrop.DoDragDrop(host, new DataObject(CardFormat, widget.Entry.Id), DragDropEffects.Move); }
            catch (Exception ex) { app.Store.Log(ex); }
            finally { host.Opacity = 1; dragCardId = null; ClearDropMarks(); }
        };
        host.PreviewMouseLeftButtonUp += (_, _) => cardDragHost = null;
        host.DragOver += (_, e) =>
        {
            if (!e.Data.GetDataPresent(CardFormat)) return;
            e.Effects = DragDropEffects.Move; e.Handled = true;
            ClearDropMarks();
            if ((string)e.Data.GetData(CardFormat) != widget.Entry.Id) widget.BorderBrush = UI.Accent;
        };
        host.DragLeave += (_, _) => widget.BorderBrush = UI.Line;
        host.Drop += (_, e) =>
        {
            if (!e.Data.GetDataPresent(CardFormat)) return;
            e.Handled = true; ClearDropMarks();
            var id = (string)e.Data.GetData(CardFormat);
            if (id == widget.Entry.Id) return;
            var pos = e.GetPosition(host);
            bool after = horizontal ? pos.X > host.ActualWidth / 2 : pos.Y > host.ActualHeight / 2;
            var target = widget.Entry.Id;
            Dispatcher.BeginInvoke(() => app.MoveWidget(id, target, after));
        };
        return host;
    }
    private void ClearDropMarks() { foreach (var w in widgets) if (w is not WaterWidget) w.BorderBrush = UI.Line; }
    private static bool Interactive(DependencyObject? d)
    {
        while (d != null && d is not DockWidget)
        {
            if (d is ButtonBase or System.Windows.Controls.Primitives.TextBoxBase or ScrollBar or Thumb or Slider or ComboBox) return true;
            if (d is FrameworkElement { Tag: "nodrag" }) return true;
            d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        }
        return false;
    }
    private void HorizontalWheel(object sender, MouseWheelEventArgs e)
    {
        if (!horizontal) return;
        for (var d = e.OriginalSource as DependencyObject; d != null && d != scroller; d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is ScrollViewer inner && inner.ScrollableHeight > 0) return;
        scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset - e.Delta * 0.6); e.Handled = true;
    }

    // ---------- geometry ----------
    private Forms.Screen TargetScreen()
    {
        if (BotMode) { var b = app.Bot.PixelRect; return Forms.Screen.FromRectangle(new System.Drawing.Rectangle(b.Left, b.Top, Math.Max(1, b.Width), Math.Max(1, b.Height))); }
        return Forms.Screen.AllScreens.FirstOrDefault(s => s.DeviceName == app.Settings.Monitor) ?? Forms.Screen.PrimaryScreen ?? Forms.Screen.AllScreens[0];
    }
    private bool ChooseHorizontal()
    {
        var d = app.Settings.BotDirection;
        if (d == "Vertical") return false; if (d == "Horizontal") return true;
        var b = app.Bot.PixelRect; var wa = TargetScreen().WorkingArea;
        double cy = (b.Top + b.Bottom) / 2.0;
        return cy < wa.Top + wa.Height * 0.22 || cy > wa.Bottom - wa.Height * 0.22;
    }
    private void ApplyMaxSize()
    {
        var screen = TargetScreen(); double s = Native.Scale(screen); var wa = screen.WorkingArea;
        double reserve = (Glass ? 60 : 40) + (BotMode ? 0 : app.Settings.EdgeMargin * 2);
        scroller.MaxHeight = horizontal ? double.PositiveInfinity : Math.Max(200, wa.Height / s - reserve);
        scroller.MaxWidth = horizontal ? Math.Max(200, wa.Width / s - reserve) : double.PositiveInfinity;
    }
    private void QueueReposition() { if (repositioning++ == 0) Dispatcher.BeginInvoke(DispatcherPriority.Render, () => { repositioning = 0; Reposition(); }); }
    public void Reposition()
    {
        if (!IsVisible) return;
        var r = Native.WindowRect(this); int w = r.Width, h = r.Height;
        var screen = TargetScreen(); var wa = screen.WorkingArea; double s = Native.Scale(screen);
        int x, y;
        if (BotMode)
        {
            var b = app.Bot.PixelRect; int gap = (int)(2 * s);
            int bx = (b.Left + b.Right) / 2, by = (b.Top + b.Bottom) / 2;
            double ox, oy;
            if (!horizontal)
            {
                bool right = bx < wa.Left + wa.Width / 2;
                x = right ? b.Right + gap : b.Left - gap - w;
                y = Clamp(b.Top - (int)(6 * s), wa.Top, wa.Bottom - h);
                ox = right ? 0 : 1; oy = Math.Clamp((by - y) / (double)Math.Max(1, h), 0, 1);
            }
            else
            {
                bool below = by < wa.Top + wa.Height / 2;
                y = below ? b.Bottom + gap : b.Top - gap - h;
                x = Clamp(b.Left - (int)(6 * s), wa.Left, wa.Right - w);
                oy = below ? 0 : 1; ox = Math.Clamp((bx - x) / (double)Math.Max(1, w), 0, 1);
            }
            x = Clamp(x, wa.Left, wa.Right - w); y = Clamp(y, wa.Top, wa.Bottom - h);
            root.RenderTransformOrigin = new Point(ox, oy);
        }
        else
        {
            var st = app.Settings; int m = (int)(st.EdgeMargin * s) - (int)(10 * s);
            int AlongX() => st.Align == "Start" ? wa.Left + m : st.Align == "End" ? wa.Right - m - w : wa.Left + (wa.Width - w) / 2;
            int AlongY() => st.Align == "Start" ? wa.Top + m : st.Align == "End" ? wa.Bottom - m - h : wa.Top + (wa.Height - h) / 2;
            (x, y) = st.Edge switch
            {
                "Left" => (wa.Left + m, AlongY()),
                "Top" => (AlongX(), wa.Top + m),
                "Bottom" => (AlongX(), wa.Bottom - m - h),
                _ => (wa.Right - m - w, AlongY()),
            };
            if (edgeAnchor is Point anchor && headerBot != null && headerBot.IsVisible)
            {
                var point = headerBot.PointToScreen(new Point(0, 0));
                x = Clamp((int)Math.Round(r.Left + anchor.X - point.X), wa.Left, wa.Right - w);
                y = Clamp((int)Math.Round(r.Top + anchor.Y - point.Y), wa.Top, wa.Bottom - h);
            }
            root.RenderTransformOrigin = st.Edge switch { "Left" => new Point(0, .5), "Top" => new Point(.5, 0), "Bottom" => new Point(.5, 1), _ => new Point(1, .5) };
        }
        var current = Native.WindowRect(this);
        if (current.Left != x || current.Top != y) Native.Move(this, x, y);
    }
    private static int Clamp(int v, int min, int max) => max < min ? min : Math.Clamp(v, min, max);

    // ---------- bot mode ----------
    private void ResetMotion()
    {
        root.BeginAnimation(OpacityProperty, null);
        zoom.BeginAnimation(ScaleTransform.ScaleXProperty, null); zoom.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        slide.BeginAnimation(TranslateTransform.XProperty, null); slide.BeginAnimation(TranslateTransform.YProperty, null);
        root.Opacity = 1; zoom.ScaleX = zoom.ScaleY = 1; slide.X = slide.Y = 0;
    }
    private (double X, double Y) FoldScale() => (
        Math.Clamp(app.Settings.BotSize / Math.Max(1, root.ActualWidth), .06, .75),
        Math.Clamp(app.Settings.BotSize / Math.Max(1, root.ActualHeight), .06, .75));
    public void Expand(bool activate = true)
    {
        if (suppressed) return;
        collapsing = false; Expanded = true; leftAt = null; selectedId = null; botHoverAt = null;
        ResetMotion(); Rebuild();
        root.Opacity = 0; Show(); UpdateLayout(); Reposition();
        var size = FoldScale(); zoom.ScaleX = size.X; zoom.ScaleY = size.Y;
        Motion.To(zoom, ScaleTransform.ScaleXProperty, 1, 320); Motion.To(zoom, ScaleTransform.ScaleYProperty, 1, 320);
        Motion.To(root, OpacityProperty, 1, 230);
        if (activate) Activate(); else Native.BehindForeground(this);
        app.Bot.Character.Open = true;
        wasDown = true; pointer.Interval = TimeSpan.FromMilliseconds(40);
        pointer.Start(); Tick(DateTimeOffset.UtcNow);
    }
    public void Collapse()
    {
        if (!Expanded) return;
        Expanded = false; collapsing = true; LastCollapse = DateTime.UtcNow; botHoverAt = null;
        Native.GetCursorPos(out var cursor); hoverBlocked = app.Bot.Contains(cursor);
        gallery.IsOpen = false; app.Bot.Character.Open = false;
        Keyboard.ClearFocus();
        foreach (var w in widgets) if (w is NoteWidget) w.Detach();
        void Done() { if (!collapsing) return; collapsing = false; Hide(); pointer.Stop(); selectedId = null; }
        if (!Motion.Enabled) { Done(); return; }
        var size = FoldScale();
        var ease = new QuadraticEase { EasingMode = EasingMode.EaseInOut };
        Motion.To(zoom, ScaleTransform.ScaleXProperty, size.X, 260, ease: ease);
        Motion.To(zoom, ScaleTransform.ScaleYProperty, size.Y, 260, ease: ease);
        Motion.To(root, OpacityProperty, 0, 260, Done, ease);
    }

    // ---------- edge mode ----------
    public void ShowEdgeDock()
    {
        Expanded = false; collapsing = false; edgeCompact = false; edgeAnchor = null; leftAt = null;
        ResetMotion(); edgeShown = true;
        Rebuild();
        if (!suppressed) { Show(); UpdateLayout(); Reposition(); Native.BehindForeground(this); if (app.Settings.CollapseOnLeave && !app.Settings.AutoHide) SetEdgeCompact(true); }
        pointer.Interval = TimeSpan.FromMilliseconds(100);
        pointer.Start();
    }
    private void ApplyEdgeCompact()
    {
        if (headerTile == null) return;
        foreach (UIElement item in stack.Children)
            item.Visibility = !edgeCompact || item == headerTile ? Visibility.Visible : Visibility.Collapsed;
        headerTile.Margin = edgeCompact ? new Thickness(0) : horizontal ? new Thickness(0, 0, 10, 0) : new Thickness(0, 0, 0, 10);
        if (railSurface != null)
        {
            railSurface.Background = edgeCompact ? Brushes.Transparent : GlassBrush();
            railSurface.BorderBrush = edgeCompact ? Brushes.Transparent : UI.Brush("#65C6DDFB");
        }
        if (headerBot != null) headerBot.Open = !edgeCompact;
    }
    private void SetEdgeCompact(bool compact)
    {
        if (edgeCompact == compact) return;
        if (edgeAnchor == null && headerBot?.IsVisible == true)
            edgeAnchor = headerBot.PointToScreen(new Point(0, 0));
        edgeCompact = compact; leftAt = null; hoveredRail = null; railHoverAt = null;
        if (compact)
        {
            foreach (var w in widgets.OfType<NoteWidget>()) w.Detach();
            selectedId = null;
            if (detailContent != null) detailContent.Content = null;
            if (detailSurface != null) detailSurface.Visibility = Visibility.Collapsed;
            UpdateRailSelection();
            Keyboard.ClearFocus();
        }
        ApplyEdgeCompact(); UpdateLayout(); Reposition();
    }
    public void TrackHover(Native.Point p)
    {
        if (!BotMode || suppressed || !app.Bot.IsVisible) return;
        bool over = app.Bot.Contains(p) && app.Bot.IsMouseOver;
        if (!over) { botHoverAt = null; hoverBlocked = false; return; }
        if (Expanded || collapsing || hoverBlocked || Native.LeftButtonDown()) { botHoverAt = null; return; }
        botHoverAt ??= DateTime.UtcNow;
        if ((DateTime.UtcNow - botHoverAt.Value).TotalMilliseconds >= 160)
            Expand(false);
    }
    private void HoverRail()
    {
        if (!Glass || edgeCompact || Busy || Native.LeftButtonDown()) { hoveredRail = null; railHoverAt = null; return; }
        string? id = railButtons.FirstOrDefault(item => item.Value.IsMouseOver).Key;
        if (id == null || id == selectedId) { hoveredRail = null; railHoverAt = null; return; }
        if (hoveredRail != id) { hoveredRail = id; railHoverAt = DateTime.UtcNow; return; }
        if (railHoverAt != null && (DateTime.UtcNow - railHoverAt.Value).TotalMilliseconds >= 140)
        { SelectGlass(id, true, false); hoveredRail = null; railHoverAt = null; }
    }
    private void SetEdgeShown(bool show)
    {
        if (edgeShown == show) return; edgeShown = show;
        double dx = 0, dy = 0, size = horizontal ? ActualHeight : ActualWidth;
        switch (app.Settings.Edge) { case "Left": dx = -size; break; case "Top": dy = -size; break; case "Bottom": dy = size; break; default: dx = size; break; }
        Motion.To(slide, TranslateTransform.XProperty, show ? 0 : dx, 260); Motion.To(slide, TranslateTransform.YProperty, show ? 0 : dy, 260);
        Motion.To(root, OpacityProperty, show ? 1 : 0, show ? 160 : 240);
        IsHitTestVisible = show;
    }

    private void PointerTick()
    {
        if (!IsVisible) return;
        Native.GetCursorPos(out var p);
        var r = Native.WindowRect(this);
        bool inside = p.X >= r.Left - 16 && p.X < r.Right + 16 && p.Y >= r.Top - 16 && p.Y < r.Bottom + 16;
        if (BotMode)
        {
            // A click anywhere outside the dock and the bot folds it back.
            // Only a fresh press counts, so a drag that opened the dock does not close it.
            bool down = Native.LeftButtonDown();
            if (Expanded && !Busy && down && !wasDown && !inside && !app.Bot.Contains(p)) Collapse();
            wasDown = down;
            if (Expanded) HoverRail();
            bool keepBot = inside || app.Bot.Contains(p) || Busy || down;
            if (!Expanded || !app.Settings.CollapseOnLeave || keepBot) leftAt = null;
            else
            {
                leftAt ??= DateTime.UtcNow;
                if ((DateTime.UtcNow - leftAt.Value).TotalMilliseconds >= 480) Collapse();
            }
            return;
        }
        // Auto-hide wins over the compact bot: the rail slides away and returns when the pointer reaches the edge.
        if (app.Settings.CollapseOnLeave && !app.Settings.AutoHide)
        {
            if (!edgeShown) SetEdgeShown(true);
            if (edgeCompact)
            {
                if (headerBot?.IsMouseOver == true) SetEdgeCompact(false);
                return;
            }
            HoverRail();
            if (inside || Busy || Native.LeftButtonDown()) { leftAt = null; return; }
            leftAt ??= DateTime.UtcNow;
            if ((DateTime.UtcNow - leftAt.Value).TotalMilliseconds >= 480) SetEdgeCompact(true);
            return;
        }
        if (edgeCompact) SetEdgeCompact(false);
        if (!app.Settings.AutoHide) { if (!edgeShown) SetEdgeShown(true); HoverRail(); return; }
        var b = TargetScreen().Bounds;
        bool alongY = p.Y >= r.Top && p.Y < r.Bottom, alongX = p.X >= r.Left && p.X < r.Right;
        bool atEdge = app.Settings.Edge switch
        {
            "Left" => p.X <= b.Left + 1 && alongY,
            "Top" => p.Y <= b.Top + 1 && alongX,
            "Bottom" => p.Y >= b.Bottom - 2 && alongX,
            _ => p.X >= b.Right - 2 && alongY,
        };
        if (!edgeShown) { if (atEdge) SetEdgeShown(true); leftAt = null; return; }
        HoverRail();
        bool keep = inside || Busy || IsActive && IsKeyboardFocusWithin && Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase;
        if (keep) { leftAt = null; return; }
        leftAt ??= DateTime.UtcNow;
        if ((DateTime.UtcNow - leftAt.Value).TotalMilliseconds > 700) { SetEdgeShown(false); leftAt = null; }
    }

    // Hidden while a fullscreen app owns the screen.
    public void SetSuppressed(bool value)
    {
        if (suppressed == value) return; suppressed = value;
        if (value) { if (BotMode) { if (Expanded) Collapse(); } else Hide(); }
        else if (!BotMode) { Show(); UpdateLayout(); Reposition(); Native.BehindForeground(this); if (app.Settings.CollapseOnLeave && !app.Settings.AutoHide) SetEdgeCompact(true); }
    }
    public bool Suppressed => suppressed;

    public void Tick(DateTimeOffset now) { if (!IsVisible) return; foreach (var w in widgets) w.Tick(now); }
    // Periodic refreshes skip the card under the pointer so a click in progress is never rebuilt away.
    public void RefreshWidgets(bool periodic = false) { foreach (var w in widgets) if (!periodic || !w.IsMouseOver) w.Refresh(); }
    public void TrackPointer(Native.Point p)
    {
        if (headerBot == null || !headerBot.IsVisible || !edgeShown) return;
        try { var local = headerBot.PointFromScreen(new Point(p.X, p.Y)); headerBot.LookAt((local.X - headerBot.ActualWidth / 2) / 360, (local.Y - headerBot.ActualHeight / 2) / 280); } catch (InvalidOperationException) { }
    }
    public void Detach() { pointer.Stop(); foreach (var w in widgets) w.Detach(); }
}
