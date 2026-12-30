using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Centik;

// A glass that drains as the timer counts down and fills when you press "İçtim".
// Water pours, sloshes and settles; left empty, the card glows.
internal sealed class WaterWidget : DockWidget
{
    private const double GW = 126, GH = 96, TopW = 70, BottomW = 54, GlassTop = 6;
    private readonly Path water = new() { Fill = new LinearGradientBrush(Color.FromArgb(230, 0x6C, 0xB8, 0xFF), Color.FromArgb(230, 0x2E, 0x7D, 0xE0), 90) };
    private readonly Rectangle stream = new() { Width = 5, RadiusX = 2.5, RadiusY = 2.5, Fill = UI.Brush("#CC7CC2FF"), Opacity = 0 };
    private readonly TextBlock time = UI.T("", 15, UI.Ink);
    private readonly DropShadowEffect glow = new() { Color = Color.FromRgb(0x5A, 0xA9, 0xFF), BlurRadius = 22, ShadowDepth = 0, Opacity = 0 };
    private double level, shownLevel, amplitude, phase, animStart = -1, fromLevel;
    private bool rendering, glowing;
    private TimeSpan lastFrame;

    public WaterWidget(App app, WidgetEntry entry) : base(app, entry, 176)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); root.RowDefinitions.Add(new()); root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        root.Children.Add(Caption("Su"));
        var canvas = new Canvas { Width = GW, Height = GH + GlassTop, HorizontalAlignment = HorizontalAlignment.Center };
        var glass = GlassGeometry();
        var waterHost = new Canvas { Width = GW, Height = GH + GlassTop, Clip = glass };
        waterHost.Children.Add(water);
        Canvas.SetLeft(stream, GW / 2 - 2.5); Canvas.SetTop(stream, -8);
        canvas.Children.Add(stream); canvas.Children.Add(waterHost);
        canvas.Children.Add(new Path { Data = glass, Stroke = UI.Brush("#66FFFFFF"), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round });
        canvas.Children.Add(new Line { X1 = GW / 2 - TopW / 2 + 9, Y1 = GlassTop + 12, X2 = GW / 2 - BottomW / 2 + 9, Y2 = GlassTop + GH - 14, Stroke = UI.Brush("#30FFFFFF"), StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        Grid.SetRow(canvas, 1); root.Children.Add(canvas);
        var bottom = new DockPanel { Margin = new(0, 4, 0, 0) };
        var drink = UI.Button("İçtim", () => app.Drink(), true); drink.MinHeight = 28; drink.Padding = new(12, 2, 12, 2); drink.Margin = new(0); drink.Tag = new CornerRadius(14);
        DockPanel.SetDock(drink, Dock.Right); bottom.Children.Add(drink);
        time.FontFamily = UI.Display; bottom.Children.Add(time);
        Grid.SetRow(bottom, 2); root.Children.Add(bottom);
        Child = root;
        level = shownLevel = WaterLogic.Level(app.Data.LastDrank, app.Settings.WaterMinutes, DateTimeOffset.UtcNow);
        Unloaded += (_, _) => StopRendering();
        Draw(); Tick(DateTimeOffset.UtcNow);
    }
    private static Geometry GlassGeometry()
    {
        double l = GW / 2 - TopW / 2, r = GW / 2 + TopW / 2, bl = GW / 2 - BottomW / 2, br = GW / 2 + BottomW / 2, b = GlassTop + GH;
        var g = Geometry.Parse(FormattableString.Invariant($"M{l},{GlassTop} L{bl},{b - 8} Q{bl + 1},{b} {bl + 9},{b} L{br - 9},{b} Q{br - 1},{b} {br},{b - 8} L{r},{GlassTop} Z"));
        g.Freeze(); return g;
    }
    public override void Detach() => StopRendering();
    // Called by the app after "İçtim": pour animation from the current level to full.
    public void Fill()
    {
        fromLevel = shownLevel; level = 1;
        if (!Motion.Enabled) { shownLevel = 1; amplitude = 0; Draw(); return; }
        animStart = -1; amplitude = 6; StartRendering();
        Motion.To(stream, OpacityProperty, 1, 120);
    }
    public override void Tick(DateTimeOffset now)
    {
        var s = App.Settings; var remaining = WaterLogic.Remaining(App.Data.LastDrank, s.WaterMinutes, now);
        time.Text = Fmt.Duration(remaining);
        time.Foreground = remaining <= 0 ? UI.Blue : UI.Ink;
        double target = WaterLogic.Level(App.Data.LastDrank, s.WaterMinutes, now);
        if (!rendering && Math.Abs(target - shownLevel) > 0.0005) { level = shownLevel = target; Draw(); }
        SetGlow(remaining <= 0);
    }
    private void SetGlow(bool on)
    {
        if (glowing == on) return; glowing = on;
        glow.BeginAnimation(DropShadowEffect.OpacityProperty, null);
        Effect = on ? glow : null; // no blur cost while the glass has water
        BorderBrush = on ? UI.Brush("#995AA9FF") : UI.Line;
        if (on && Motion.Enabled)
            glow.BeginAnimation(DropShadowEffect.OpacityProperty, new DoubleAnimation(0.25, 0.9, TimeSpan.FromSeconds(1.2)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() });
        else glow.Opacity = on ? 0.7 : 0;
    }
    private void StartRendering() { if (rendering) return; rendering = true; lastFrame = TimeSpan.Zero; CompositionTarget.Rendering += Frame; }
    private void StopRendering() { if (!rendering) return; rendering = false; CompositionTarget.Rendering -= Frame; }
    private void Frame(object? sender, EventArgs e)
    {
        if (e is not RenderingEventArgs r || r.RenderingTime == lastFrame) return;
        double t = r.RenderingTime.TotalSeconds; double dt = lastFrame == TimeSpan.Zero ? 0 : Math.Min(0.05, (r.RenderingTime - lastFrame).TotalSeconds); lastFrame = r.RenderingTime;
        if (animStart < 0) animStart = t;
        double k = Math.Clamp((t - animStart) / 1.1, 0, 1), eased = 1 - Math.Pow(1 - k, 3);
        shownLevel = fromLevel + (level - fromLevel) * eased;
        phase += dt * 7; amplitude *= Math.Exp(-dt * (k < 1 ? 0.6 : 2.2));
        if (k >= 1 && stream.Opacity > 0.99) Motion.To(stream, OpacityProperty, 0, 260);
        if (k >= 1 && amplitude < 0.15) { amplitude = 0; StopRendering(); }
        Draw();
    }
    private void Draw()
    {
        double surface = GlassTop + GH - shownLevel * GH;
        Canvas.SetTop(stream, -8); stream.Height = Math.Max(0, surface + 8);
        if (shownLevel <= 0.001) { water.Data = Geometry.Empty; return; }
        var fig = new PathFigure { StartPoint = new Point(0, GH + GlassTop + 2), IsClosed = true };
        var points = new PointCollection();
        const int steps = 24;
        double amp = amplitude + 1.1; // a little resting curvature
        for (int i = 0; i <= steps; i++)
        {
            double x = GW * i / steps;
            double y = surface + Math.Sin(i / (double)steps * Math.PI * 2 + phase) * amp * 0.6 + Math.Sin(i / (double)steps * Math.PI * 3.3 - phase * 1.3) * amp * 0.4;
            points.Add(new Point(x, y));
        }
        points.Add(new Point(GW, GH + GlassTop + 2));
        fig.Segments.Add(new PolyLineSegment(points, false));
        var g = new PathGeometry(); g.Figures.Add(fig); g.Freeze(); water.Data = g;
    }
}
