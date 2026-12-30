using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Centik;

// Clipboard snippets: copied text can be captured automatically; pin the ones you reuse
// (prompts, replies) and click any of them to copy it again.
internal sealed class ClipboardWidget : DockWidget
{
    private readonly StackPanel list = new();
    private readonly TextBlock status = UI.T("", 10.5, UI.Accent);
    private readonly Button auto;
    private readonly DispatcherTimer statusTimer = new() { Interval = TimeSpan.FromSeconds(1.6) };
    private bool menuOpen;

    public ClipboardWidget(App app, WidgetEntry entry) : base(app, entry, 236)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); root.RowDefinitions.Add(new());
        var header = new DockPanel { Margin = new(0, 0, 0, 6) };
        var add = UI.IconButton(Icons.Plus, "Panodaki metni ekle", AddCurrent, 24);
        auto = new Button { MinHeight = 0, Height = 22, Padding = new(8, 0, 8, 0), Margin = new(0, 0, 4, 0), FontSize = 10.5, Tag = new CornerRadius(11) };
        auto.Click += (_, _) => { app.Settings.ClipboardAutoCapture = !app.Settings.ClipboardAutoCapture; app.SaveSettings(); UpdateAuto(); };
        DockPanel.SetDock(add, Dock.Right); DockPanel.SetDock(auto, Dock.Right);
        header.Children.Add(add); header.Children.Add(auto);
        var titles = new StackPanel(); titles.Children.Add(Caption("Pano")); titles.Children.Add(status);
        header.Children.Add(titles);
        root.Children.Add(header);
        var scroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new(0, 0, -8, 0), Padding = new(0, 0, 0, 0) };
        Grid.SetRow(scroll, 1); root.Children.Add(scroll);
        Child = root;
        statusTimer.Tick += (_, _) => { statusTimer.Stop(); status.Text = ""; };
        UpdateAuto(); Refresh();
    }
    public override bool Busy => menuOpen;
    private void UpdateAuto()
    {
        bool on = App.Settings.ClipboardAutoCapture;
        auto.Content = on ? "Oto: açık" : "Oto: kapalı";
        auto.Background = on ? UI.Brush("#33F5B14C") : UI.Brush("#1FFFFFFF");
        auto.Foreground = on ? UI.Accent : UI.Muted;
        auto.ToolTip = on ? "Kopyaladığın metinler otomatik eklenir. Kapatmak için tıkla." : "Otomatik ekleme kapalı. Açmak için tıkla.";
    }
    private void Flash(string text) { status.Text = text; statusTimer.Stop(); statusTimer.Start(); }
    private void AddCurrent()
    {
        try
        {
            if (Clipboard.ContainsText() && ClipLogic.Add(App.Data.Clips, Clipboard.GetText(), App.Settings.ClipboardMax)) { App.DataChangedSave(); Flash("Eklendi"); }
            else Flash("Panoda metin yok");
        }
        catch { Flash("Pano meşgul"); }
    }
    public override void Refresh()
    {
        list.Children.Clear();
        var clips = ClipLogic.Ordered(App.Data.Clips).ToList();
        if (clips.Count == 0)
        {
            list.Children.Add(UI.Wrap(App.Settings.ClipboardAutoCapture ? "Kopyaladığın metinler burada görünür." : "Metin eklemek için + düğmesine bas.", 11.5, UI.Faint));
            return;
        }
        foreach (var clip in clips) list.Children.Add(Row(clip));
    }
    private Border Row(ClipItem clip)
    {
        var text = UI.T(clip.Text.Replace("\r", "").Replace('\n', ' ').Trim(), 11.5, UI.Ink);
        text.TextWrapping = TextWrapping.Wrap; text.MaxHeight = 32; text.TextTrimming = TextTrimming.CharacterEllipsis;
        var row = new DockPanel();
        if (clip.Pinned) { var pin = UI.Icon(Icons.Pin, 10, UI.Accent); pin.Margin = new(0, 2, 5, 0); pin.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(pin, Dock.Left); row.Children.Add(pin); }
        row.Children.Add(text);
        var border = new Border { Child = row, Padding = new(8, 6, 8, 6), Margin = new(0, 0, 0, 4), CornerRadius = new(10), Background = UI.Brush("#12FFFFFF"), Cursor = Cursors.Hand, Tag = "nodrag" };
        border.ToolTip = clip.Text.Length > 400 ? clip.Text[..400] + "…" : clip.Text;
        border.MouseEnter += (_, _) => border.Background = UI.Brush("#22FFFFFF");
        border.MouseLeave += (_, _) => border.Background = UI.Brush("#12FFFFFF");
        border.MouseLeftButtonUp += (_, _) => { if (App.CopyText(clip.Text)) { Flash("Kopyalandı"); border.Background = UI.Brush("#40F5B14C"); } };
        var menu = new ContextMenu();
        menu.Opened += (_, _) => menuOpen = true; menu.Closed += (_, _) => menuOpen = false;
        void Item(string header, Action action) { var m = new MenuItem { Header = header }; m.Click += (_, _) => action(); menu.Items.Add(m); }
        Item("Kopyala", () => { if (App.CopyText(clip.Text)) Flash("Kopyalandı"); });
        Item(clip.Pinned ? "Sabitlemeyi kaldır" : "Sabitle", () => { clip.Pinned = !clip.Pinned; App.DataChangedSave(); });
        Item("Sil", () => { App.Data.Clips.Remove(clip); App.DataChangedSave(); });
        menu.Items.Add(new Separator());
        Item("Sabitlenmemişleri temizle", () => { App.Data.Clips.RemoveAll(c => !c.Pinned); App.DataChangedSave(); });
        border.ContextMenu = menu;
        return border;
    }
}
