using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Centik;

// Battery + connection in one frame. The outline itself is the battery: it fills and
// drains around the figure, blue while charging. Hiding both the percentage and the
// symbol closes it into a ring. Desktops without a battery show the connection only.
internal sealed class PowerWidget : DockWidget
{
    private const double Size = 120, Thickness = 7;
    private readonly Path track = new() { Stroke = UI.Track, StrokeThickness = Thickness };
    private readonly Path fill = new() { StrokeThickness = Thickness, StrokeDashCap = PenLineCap.Flat };
    private readonly TextBlock percent = UI.T("", 26, UI.Ink), label = UI.T("", 11, UI.Muted);
    private readonly Path netIcon = new() { Width = 16, Height = 16, Stretch = Stretch.Uniform }, chargeIcon = new() { Width = 10, Height = 14, Stretch = Stretch.Uniform, Data = Geometry.Parse(Icons.Bolt), Fill = UI.Blue, Margin = new(0, 0, 5, 0) };
    private PowerReading power; private NetworkReading net; private DateTime lastNet = DateTime.MinValue;

    public PowerWidget(App app, WidgetEntry entry) : base(app, entry)
    {
        var grid = new Grid { Width = Size, Height = Size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        grid.Children.Add(track); grid.Children.Add(fill);
        var center = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        percent.FontFamily = UI.Display; percent.HorizontalAlignment = HorizontalAlignment.Center;
        var icons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 3, 0, 0) };
        icons.Children.Add(chargeIcon); icons.Children.Add(netIcon);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        center.Children.Add(percent); center.Children.Add(icons); center.Children.Add(label);
        grid.Children.Add(center);
        Padding = new(0); Child = grid;
        System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged += NetworkChanged;
        Refresh();
    }
    private void NetworkChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() => { lastNet = DateTime.MinValue; Refresh(); });
    public override void Detach() => System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged -= NetworkChanged;
    public override void Refresh()
    {
        power = SystemStatus.Power();
        if ((DateTime.UtcNow - lastNet).TotalSeconds > 20) { net = SystemStatus.Network(); lastNet = DateTime.UtcNow; }
        var s = App.Settings;
        bool ring = power.HasBattery && s.PowerHidePercent && s.PowerHideSymbol;
        var geometry = Outline(ring, out double perimeter);
        track.Data = geometry; fill.Data = geometry;
        double fraction = power.HasBattery ? power.Percent : (net.Online ? 1 : 0);
        Brush color = !power.HasBattery ? (net.Online ? UI.Green : UI.Faint) : power.Charging ? UI.Blue : power.Percent <= 0.2 ? UI.Red : UI.Green;
        fill.Stroke = color;
        double units = perimeter / Thickness;
        fill.StrokeDashArray = new DoubleCollection { Math.Max(0.0001, units * fraction), units * 2 };

        netIcon.Data = Geometry.Parse(!net.Online ? Icons.Offline : net.Kind == "Ethernet" ? Icons.Ethernet : Icons.Wifi);
        netIcon.Fill = net.Online ? UI.Ink : UI.Muted;
        if (power.HasBattery)
        {
            percent.Text = "%" + Math.Round(power.Percent * 100);
            percent.Visibility = s.PowerHidePercent ? Visibility.Collapsed : Visibility.Visible;
            netIcon.Visibility = s.PowerHideSymbol ? Visibility.Collapsed : Visibility.Visible;
            chargeIcon.Visibility = power.Charging && !s.PowerHideSymbol ? Visibility.Visible : Visibility.Collapsed;
            label.Visibility = Visibility.Collapsed;
            netIcon.Width = netIcon.Height = 16;
        }
        else
        {
            percent.Visibility = Visibility.Collapsed; chargeIcon.Visibility = Visibility.Collapsed;
            netIcon.Visibility = Visibility.Visible; netIcon.Width = netIcon.Height = 30;
            label.Visibility = Visibility.Visible; label.Margin = new(0, 6, 0, 0);
            label.Text = net.Online ? (net.Kind.Length > 0 ? net.Kind + " · çevrimiçi" : "Çevrimiçi") : "Çevrimdışı";
        }
        ToolTip = (power.HasBattery ? $"Pil %{Math.Round(power.Percent * 100)}" + (power.Charging ? " · şarj oluyor" : power.PluggedIn ? " · prize takılı" : "") + "\n" : "")
            + (net.Online ? (net.Kind.Length > 0 ? net.Kind + " bağlı" : "İnternete bağlı") : "Bağlantı yok");
    }
    // Closed outline that starts at 12 o'clock and runs clockwise, so dashes fill from the top.
    private static Geometry Outline(bool ring, out double perimeter)
    {
        double inset = Thickness / 2, w = Size - Thickness, h = Size - Thickness, left = inset, top = inset, right = left + w, bottom = top + h, cx = Size / 2;
        var fig = new PathFigure { StartPoint = new Point(cx, top), IsClosed = false, IsFilled = false };
        if (ring)
        {
            double r = w / 2;
            fig.Segments.Add(new ArcSegment(new Point(cx, bottom), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
            fig.Segments.Add(new ArcSegment(new Point(cx, top), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
            perimeter = Math.PI * w;
        }
        else
        {
            double r = 30;
            void Line(double x, double y) => fig.Segments.Add(new LineSegment(new Point(x, y), true));
            void Corner(double x, double y) => fig.Segments.Add(new ArcSegment(new Point(x, y), new Size(r, r), 0, false, SweepDirection.Clockwise, true));
            Line(right - r, top); Corner(right, top + r); Line(right, bottom - r); Corner(right - r, bottom);
            Line(left + r, bottom); Corner(left, bottom - r); Line(left, top + r); Corner(left + r, top); Line(cx, top);
            perimeter = 2 * (w + h) - (8 - 2 * Math.PI) * r;
        }
        var g = new PathGeometry(); g.Figures.Add(fig); g.Freeze(); return g;
    }
}
