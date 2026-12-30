using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Centik;

internal sealed class TaskWidget : DockWidget
{
    private const double RingSize = 92, RingThickness = 7;
    private readonly TextBlock title = UI.T("", 13, UI.Ink, FontWeights.SemiBold), count = UI.T("", 11, UI.Muted), time = UI.T("", 20, UI.Ink);
    private readonly Path arc = new() { Width = RingSize, Height = RingSize, StrokeThickness = RingThickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Stroke = UI.Accent };
    private readonly Button bolt;
    private readonly Popup editor = new() { StaysOpen = false, AllowsTransparency = true, Placement = PlacementMode.Mouse, PopupAnimation = PopupAnimation.Fade };

    public TaskWidget(App app, WidgetEntry entry) : base(app, entry, 176)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto }); grid.RowDefinitions.Add(new());
        var header = new DockPanel { Cursor = Cursors.Hand, Background = Brushes.Transparent, ToolTip = "Görev listesini düzenlemek için tıkla" };
        DockPanel.SetDock(count, Dock.Right); count.Margin = new(6, 0, 0, 0); header.Children.Add(count);
        title.TextWrapping = TextWrapping.NoWrap; header.Children.Add(title);
        header.MouseLeftButtonUp += (_, _) => OpenEditor();
        grid.Children.Add(header);

        var ring = new Grid { Width = RingSize, Height = RingSize, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 4, 0, 0) };
        ring.Children.Add(new Ellipse { Stroke = UI.Track, StrokeThickness = RingThickness, Margin = new(RingThickness / 2) });
        ring.Children.Add(arc);
        time.FontFamily = UI.Display; time.HorizontalAlignment = HorizontalAlignment.Center;
        ring.Children.Add(time);
        Grid.SetRow(ring, 1); grid.Children.Add(ring);

        bolt = UI.IconButton(Icons.Bolt, "Başlat / duraklat", () => { app.ToggleTask(); Refresh(); }, 30, UI.Brush("#1A1408"), UI.Accent);
        bolt.HorizontalAlignment = HorizontalAlignment.Right; bolt.VerticalAlignment = VerticalAlignment.Bottom; bolt.Margin = new(0, 0, -4, -4);
        Grid.SetRow(bolt, 1); grid.Children.Add(bolt);
        var list = UI.IconButton(Icons.List, "Görevleri düzenle", OpenEditor, 26);
        list.HorizontalAlignment = HorizontalAlignment.Left; list.VerticalAlignment = VerticalAlignment.Bottom; list.Margin = new(-4, 0, 0, -4);
        Grid.SetRow(list, 1); grid.Children.Add(list);
        Child = grid;
        editor.PlacementTarget = this;
        Refresh();
    }
    public override bool Busy => editor.IsOpen;
    public override void Tick(DateTimeOffset now) => Update(now);
    public override void Refresh() => Update(DateTimeOffset.UtcNow);
    private void Update(DateTimeOffset now)
    {
        var data = App.Data; var top = data.Tasks.FirstOrDefault();
        title.Text = top?.Title is { Length: > 0 } t ? t : top != null ? "Adsız görev" : "Görev yok";
        title.Foreground = top == null ? UI.Muted : UI.Ink;
        count.Text = data.Tasks.Count > 1 ? $"+{data.Tasks.Count - 1}" : "";
        double remaining = data.Timer.Remaining(now), total = Math.Max(1, data.Timer.TotalSeconds);
        time.Text = Fmt.Duration(remaining);
        arc.Data = UI.Arc(RingSize, RingThickness, remaining / total);
        arc.Opacity = data.Timer.Running ? 1 : 0.55;
        bolt.Content = UI.Icon(data.Timer.Running ? Icons.Pause : Icons.Bolt, 13, UI.Brush("#1A1408"));
        bolt.ToolTip = data.Timer.Running ? "Duraklat" : "Başlat";
    }

    private void OpenEditor()
    {
        editor.Child = BuildEditor(); editor.IsOpen = true;
    }
    private Border BuildEditor()
    {
        var data = App.Data;
        var panel = new StackPanel { Width = 300 };
        panel.Children.Add(UI.T("Görevler", 14, UI.Ink, FontWeights.SemiBold));
        var hint = UI.Wrap("Üstteki görev geri sayımda. Süre bitince tamamlanır ve sıradaki yukarı çıkar.", 11, UI.Muted); hint.Margin = new(0, 2, 0, 8); panel.Children.Add(hint);
        for (int i = 0; i < data.Tasks.Count; i++)
        {
            var task = data.Tasks[i]; int index = i;
            var row = new DockPanel { Margin = new(0, 2, 0, 2) };
            var remove = UI.IconButton(Icons.Close, "Görevi sil", () => { data.Tasks.Remove(task); Changed(); OpenEditor(); }, 26);
            DockPanel.SetDock(remove, Dock.Right); row.Children.Add(remove);
            if (index > 0)
            {
                var up = UI.IconButton("M12,6 L18,13 H14 V18 H10 V13 H6 Z", "Yukarı taşı", () => { data.Tasks.RemoveAt(index); data.Tasks.Insert(index - 1, task); Changed(); OpenEditor(); }, 26);
                up.Margin = new(4, 0, 4, 0); DockPanel.SetDock(up, Dock.Right); row.Children.Add(up);
            }
            var minutes = new TextBox { Text = task.Minutes.ToString(), Width = 48, Margin = new(6, 0, 0, 0), ToolTip = "Dakika" };
            minutes.LostFocus += (_, _) => { if (int.TryParse(minutes.Text, out var m) && m is > 0 and <= 600 && m != task.Minutes) { task.Minutes = m; if (index == 0) { App.Data.Timer.TaskId = null; } Changed(); } minutes.Text = task.Minutes.ToString(); };
            DockPanel.SetDock(minutes, Dock.Right); row.Children.Add(minutes);
            var name = new TextBox { Text = task.Title };
            name.LostFocus += (_, _) => { if (name.Text != task.Title) { task.Title = name.Text.Trim(); Changed(); } };
            row.Children.Add(name);
            panel.Children.Add(row);
        }
        var addRow = new DockPanel { Margin = new(0, 8, 0, 0) };
        var newMinutes = new TextBox { Text = App.Settings.TaskDefaultMinutes.ToString(), Width = 48, Margin = new(6, 0, 0, 0), ToolTip = "Dakika" };
        var newTitle = new TextBox();
        void Add()
        {
            if (string.IsNullOrWhiteSpace(newTitle.Text)) return;
            int m = int.TryParse(newMinutes.Text, out var v) && v is > 0 and <= 600 ? v : App.Settings.TaskDefaultMinutes;
            data.Tasks.Add(new TaskItem { Title = newTitle.Text.Trim(), Minutes = m }); Changed(); OpenEditor();
        }
        var add = UI.Button("Ekle", Add, true); add.Margin = new(6, 0, 0, 0); add.MinHeight = 30; add.Padding = new(12, 4, 12, 4);
        DockPanel.SetDock(add, Dock.Right); addRow.Children.Add(add);
        DockPanel.SetDock(newMinutes, Dock.Right); addRow.Children.Add(newMinutes);
        newTitle.KeyDown += (_, e) => { if (e.Key == Key.Enter) Add(); };
        addRow.Children.Add(newTitle);
        panel.Children.Add(UI.T("Yeni görev", 11, UI.Muted)); panel.Children.Add(addRow);
        var actions = new WrapPanel { Margin = new(0, 10, 0, 0) };
        actions.Children.Add(UI.Button("Şimdi tamamla", () => { App.CompleteTask(); OpenEditor(); }));
        actions.Children.Add(UI.Button("Süreyi sıfırla", () => { TaskLogic.Reset(App.Data); Changed(); }));
        actions.Children.Add(UI.Button("Kapat", () => editor.IsOpen = false));
        panel.Children.Add(actions);
        newTitle.Loaded += (_, _) => { if (data.Tasks.Count == 0) newTitle.Focus(); };
        return new Border { Background = UI.Brush("#F2201E1C"), BorderBrush = UI.Line, BorderThickness = new(1), CornerRadius = new(16), Padding = new(14), Child = panel };
    }
    private void Changed() { TaskLogic.Sync(App.Data, App.Settings.TaskDefaultMinutes); App.DataChangedSave(); Refresh(); }
}
