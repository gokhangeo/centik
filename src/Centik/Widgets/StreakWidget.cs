using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Centik;

// Six weeks: 36 dots, one per day. Each day you finish something fills a dot,
// brighter the more you did.
internal sealed class StreakWidget : DockWidget
{
    private readonly UniformGrid grid = new() { Rows = 6, Columns = 6, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock streak = UI.T("", 11, UI.Accent, FontWeights.SemiBold);
    private DateTime shownDay;

    public StreakWidget(App app, WidgetEntry entry) : base(app, entry)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); root.RowDefinitions.Add(new());
        var header = new DockPanel();
        DockPanel.SetDock(streak, Dock.Right); header.Children.Add(streak); header.Children.Add(Caption("Altı hafta"));
        root.Children.Add(header);
        grid.Margin = new(0, 6, 0, 0); Grid.SetRow(grid, 1); root.Children.Add(grid);
        Child = root;
        var menu = new ContextMenu();
        var add = new MenuItem { Header = "Bugüne bir iş ekle" }; add.Click += (_, _) => Change(1);
        var remove = new MenuItem { Header = "Bugünden bir iş çıkar" }; remove.Click += (_, _) => Change(-1);
        menu.Items.Add(add); menu.Items.Add(remove);
        ContextMenu = menu;
        Refresh();
    }
    private void Change(int delta) { Streak.Add(App.Data.Activity, DateTime.Today, delta); App.DataChangedSave(); Refresh(); }
    public override void Tick(DateTimeOffset now) { if (DateTime.Today != shownDay) Refresh(); }
    public override void Refresh()
    {
        shownDay = DateTime.Today; grid.Children.Clear();
        var a = App.Data.Activity;
        for (int i = Streak.Days - 1; i >= 0; i--)
        {
            var day = shownDay.AddDays(-i); int count = Streak.Get(a, day); int level = Streak.Level(count);
            var dot = new Ellipse { Width = 12, Height = 12, Margin = new(3.5), Fill = level == 0 ? UI.Track : new SolidColorBrush(Color.FromArgb((byte)(70 + level * 46), 0xF5, 0xB1, 0x4C)) };
            if (i == 0) { dot.Stroke = UI.Ink; dot.StrokeThickness = 1.2; dot.Cursor = Cursors.Hand; dot.MouseLeftButtonUp += (_, _) => Change(1); }
            dot.ToolTip = day.ToString("d MMMM dddd", Fmt.Tr) + ": " + (count == 0 ? "iş yok" : count + " iş") + (i == 0 ? "\nTıkla: bugüne bir iş ekle" : "");
            grid.Children.Add(dot);
        }
        int s = Streak.Current(a, shownDay);
        streak.Text = s > 0 ? s + " gün" : "";
        streak.ToolTip = s > 0 ? $"{s} günlük seri" : null;
    }
}
