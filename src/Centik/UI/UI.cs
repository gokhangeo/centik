using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Centik;

internal static class UI
{
    private static readonly Dictionary<string, SolidColorBrush> brushes = new(StringComparer.OrdinalIgnoreCase);
    public static SolidColorBrush Brush(string color)
    {
        lock (brushes)
        {
            if (brushes.TryGetValue(color, out var cached)) return cached;
            var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!; brush.Freeze();
            if (brushes.Count > 256) brushes.Clear();
            brushes[color] = brush; return brush;
        }
    }
    public static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    public static readonly SolidColorBrush Ink = Brush("#F4F1EA"), Muted = Brush("#9C978E"), Faint = Brush("#5E5A54"),
        Accent = Brush("#F5B14C"), Blue = Brush("#5AA9FF"), Green = Brush("#7BD88F"), Red = Brush("#FF6B5E"), Track = Brush("#24FFFFFF"),
        Hover = Brush("#14FFFFFF"), Line = Brush("#1EFFFFFF");
    public static readonly FontFamily Display = new("Segoe UI Variable Display, Segoe UI");
    public static readonly FontFamily Body = new("Segoe UI Variable Text, Segoe UI");

    public static TextBlock T(string text, double size = 13, Brush? color = null, FontWeight? weight = null)
        => new() { Text = text, FontSize = size, Foreground = color ?? Ink, FontWeight = weight ?? FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    public static TextBlock Wrap(string text, double size = 13, Brush? color = null)
    { var t = T(text, size, color); t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.None; return t; }

    public static Button Button(string text, Action action, bool primary = false)
    {
        var b = new Button { Content = text, Tag = new CornerRadius(9) };
        AutomationProperties.SetName(b, text);
        if (primary) { b.Background = Accent; b.Foreground = Brush("#1A1408"); b.FontWeight = FontWeights.SemiBold; }
        b.Click += (_, _) => action(); return b;
    }

    // A small round icon button used on dock cards.
    public static Button IconButton(string geometry, string tooltip, Action action, double size = 30, Brush? fill = null, Brush? background = null, bool stroke = false)
    {
        var path = Icon(geometry, size * 0.42, fill ?? Ink, stroke);
        var b = new Button { Content = path, Width = size, Height = size, MinHeight = 0, Padding = new(0), Margin = new(0), ToolTip = tooltip, Tag = new CornerRadius(size / 2), Background = background ?? Brush("#1FFFFFFF") };
        AutomationProperties.SetName(b, tooltip);
        b.Click += (_, _) => action(); return b;
    }
    public static Path Icon(string geometry, double size, Brush brush, bool stroke = false)
    {
        var p = new Path { Data = Geometry.Parse(geometry), Width = size, Height = size, Stretch = Stretch.Uniform, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (stroke) { p.Stroke = brush; p.StrokeThickness = 1.6; p.StrokeStartLineCap = p.StrokeEndLineCap = PenLineCap.Round; p.StrokeLineJoin = PenLineJoin.Round; }
        else p.Fill = brush;
        return p;
    }

    // Arc starting at 12 o'clock, clockwise, covering the given fraction.
    public static Geometry Arc(double size, double thickness, double fraction)
    {
        fraction = Math.Clamp(double.IsFinite(fraction) ? fraction : 0, 0, 1);
        double r = (size - thickness) / 2, c = size / 2;
        if (fraction <= 0.0005) return Geometry.Empty;
        if (fraction >= 0.9995) { var e = new EllipseGeometry(new Point(c, c), r, r); e.Freeze(); return e; }
        double a = fraction * 2 * Math.PI;
        var fig = new PathFigure { StartPoint = new Point(c, c - r), IsClosed = false, IsFilled = false };
        fig.Segments.Add(new ArcSegment(new Point(c + r * Math.Sin(a), c - r * Math.Cos(a)), new Size(r, r), 0, fraction > 0.5, SweepDirection.Clockwise, true));
        var g = new PathGeometry(); g.Figures.Add(fig); g.Freeze(); return g;
    }

    public static Border Section(string title, params UIElement[] content)
    {
        var panel = new StackPanel();
        var h = T(title, 12, Muted, FontWeights.SemiBold); h.Margin = new(0, 0, 0, 8); panel.Children.Add(h);
        foreach (var c in content) panel.Children.Add(c);
        return new Border { Background = Brush("#1B1A19"), CornerRadius = new(16), Padding = new(16), Margin = new(0, 0, 0, 12), Child = panel };
    }
    public static CheckBox Switch(string text, bool value, Action<bool> changed)
    {
        var c = new CheckBox { Content = text, IsChecked = value, Style = (Style)Application.Current.FindResource("SettingsSwitch") };
        c.Checked += (_, _) => changed(true); c.Unchecked += (_, _) => changed(false); return c;
    }
    public static FrameworkElement Labeled(string label, FrameworkElement control)
    {
        var g = new Grid { Margin = new(0, 3, 0, 3) };
        g.ColumnDefinitions.Add(new() { Width = new GridLength(170) }); g.ColumnDefinitions.Add(new());
        var t = T(label, 13); g.Children.Add(t); Grid.SetColumn(control, 1); g.Children.Add(control); return g;
    }
    public static ComboBox Choice<T>(IEnumerable<(T Value, string Name)> items, T current, Action<T> changed)
    {
        var box = new ComboBox();
        foreach (var (value, name) in items) { var item = new ComboBoxItem { Content = name, Tag = value }; box.Items.Add(item); if (Equals(value, current)) box.SelectedItem = item; }
        box.SelectionChanged += (_, _) => { if (box.SelectedItem is ComboBoxItem { Tag: T v }) changed(v); };
        return box;
    }
    public static Slider Slider(double min, double max, double value, double step, Action<double> changed)
    {
        var s = new Slider { Minimum = min, Maximum = max, Value = value, SmallChange = step, LargeChange = step, IsSnapToTickEnabled = true, TickFrequency = step };
        s.ValueChanged += (_, e) => changed(e.NewValue); return s;
    }
}

internal static class Icons
{
    public const string Bolt = "M13,2 L4,14 H11 L10,22 L20,9 H13 Z";
    public const string Plus = "M11,4 H13 V11 H20 V13 H13 V20 H11 V13 H4 V11 H11 Z";
    public const string Close = "M6.4,5 L12,10.6 17.6,5 19,6.4 13.4,12 19,17.6 17.6,19 12,13.4 6.4,19 5,17.6 10.6,12 5,6.4 Z";
    public const string List = "M4,6 H20 V8 H4 Z M4,11 H20 V13 H4 Z M4,16 H14 V18 H4 Z";
    public const string Pause = "M7,5 H10 V19 H7 Z M14,5 H17 V19 H14 Z";
    public const string Pin = "M15,3 L21,9 19.6,10.4 18.2,9.8 14.5,13.5 15,17 13.6,18.4 10,14.8 5,19.8 4.2,19 9.2,14 5.6,10.4 7,9 10.5,9.5 14.2,5.8 13.6,4.4 Z";
    public const string Copy = "M8,3 H19 A2,2 0 0 1 21,5 V16 H19 V5 H8 Z M5,7 H15 A2,2 0 0 1 17,9 V19 A2,2 0 0 1 15,21 H5 A2,2 0 0 1 3,19 V9 A2,2 0 0 1 5,7 Z";
    public const string Check = "M9,16.2 L4.8,12 3.4,13.4 9,19 21,7 19.6,5.6 Z";
    public const string Reset = "M12,5 V2 L7,6 12,10 V7 A5,5 0 1 1 7,12 H5 A7,7 0 1 0 12,5 Z";
    public const string Gear = "M12,8.5 A3.5,3.5 0 1 0 12,15.5 A3.5,3.5 0 1 0 12,8.5 Z M10.6,2 H13.4 L13.9,4.6 15.6,5.4 17.8,3.9 19.8,5.9 18.3,8.1 19.1,9.8 21.7,10.3 V13.1 L19.1,13.6 18.3,15.3 19.8,17.5 17.8,19.5 15.6,18 13.9,18.8 13.4,21.4 H10.6 L10.1,18.8 8.4,18 6.2,19.5 4.2,17.5 5.7,15.3 4.9,13.6 2.3,13.1 V10.3 L4.9,9.8 5.7,8.1 4.2,5.9 6.2,3.9 8.4,5.4 10.1,4.6 Z";
    public const string Wifi = "M12,18.5 A1.6,1.6 0 1 1 12,21.7 A1.6,1.6 0 1 1 12,18.5 Z M7.8,15.6 A6,6 0 0 1 16.2,15.6 L14.8,17 A4,4 0 0 0 9.2,17 Z M4.9,12.7 A10,10 0 0 1 19.1,12.7 L17.7,14.1 A8,8 0 0 0 6.3,14.1 Z M2,9.8 A14,14 0 0 1 22,9.8 L20.6,11.2 A12,12 0 0 0 3.4,11.2 Z";
    public const string Ethernet = "M10,3 H14 V8 H18 V12 H20 V21 H4 V12 H6 V8 H10 Z M8,14 V18 H9.6 V14 Z M11.2,14 V18 H12.8 V14 Z M14.4,14 V18 H16 V14 Z";
    public const string Offline = "M3.3,2 L22,20.7 20.7,22 15.4,16.7 A4,4 0 0 0 9.2,17 L7.8,15.6 A6,6 0 0 1 12.6,13.9 L10.2,11.5 A8,8 0 0 0 6.3,14.1 L4.9,12.7 A10,10 0 0 1 8.6,10 L6.3,7.6 A12,12 0 0 0 3.4,11.2 L2,9.8 A14,14 0 0 1 4.9,6.3 L2,3.3 Z M12,18.5 A1.6,1.6 0 1 1 12,21.7 A1.6,1.6 0 1 1 12,18.5 Z";
    public const string Folder = "M3,6 A2,2 0 0 1 5,4 H10 L12,6 H19 A2,2 0 0 1 21,8 V18 A2,2 0 0 1 19,20 H5 A2,2 0 0 1 3,18 Z";
    public const string Drop = "M12,2 C12,2 5,10 5,15 A7,7 0 0 0 19,15 C19,10 12,2 12,2 Z";
}

internal static class Motion
{
    private static readonly ExponentialEase easeOut = Frozen(new ExponentialEase { Exponent = 5, EasingMode = EasingMode.EaseOut });
    private static T Frozen<T>(T value) where T : Freezable { value.Freeze(); return value; }
    public static bool Enabled { get; set; } = true;
    internal static int FrameLimit { get; set; } = 60;
    public static void Configure(DockSettings s) => Enabled = !s.ReduceMotion && SystemParameters.ClientAreaAnimation;
    public static void To(Animatable target, DependencyProperty property, double value, double milliseconds = 180, double delay = 0, Action? completed = null, IEasingFunction? ease = null)
    {
        var current = (double)target.GetValue(property);
        target.BeginAnimation(property, null); target.SetValue(property, value);
        if (!Enabled || Math.Abs(current - value) < .001) { completed?.Invoke(); return; }
        var animation = new DoubleAnimation(current, value, TimeSpan.FromMilliseconds(milliseconds)) { BeginTime = TimeSpan.FromMilliseconds(delay), EasingFunction = ease ?? easeOut, FillBehavior = FillBehavior.Stop };
        if (completed != null) animation.Completed += (_, _) => completed();
        target.BeginAnimation(property, animation);
    }
    public static void To(UIElement target, DependencyProperty property, double value, double milliseconds = 180, Action? completed = null, IEasingFunction? ease = null)
    {
        var current = (double)target.GetValue(property);
        target.BeginAnimation(property, null); target.SetValue(property, value);
        if (!Enabled || Math.Abs(current - value) < .001) { completed?.Invoke(); return; }
        var animation = new DoubleAnimation(current, value, TimeSpan.FromMilliseconds(milliseconds)) { EasingFunction = ease ?? easeOut, FillBehavior = FillBehavior.Stop };
        if (completed != null) animation.Completed += (_, _) => completed();
        target.BeginAnimation(property, animation);
    }
}

internal sealed class FramePacer
{
    private double next = -1; private int previousCap;
    public bool Accept(TimeSpan time, int cap)
    {
        double now = time.TotalSeconds, interval = 1d / Math.Clamp(cap, 15, 360);
        if (next < 0 || previousCap != cap || now > next + 1) { previousCap = cap; next = now + interval; return true; }
        if (now + .0007 < next) return false;
        do { next += interval; } while (next <= now + .0007); return true;
    }
    public void Reset() { next = -1; }
}
