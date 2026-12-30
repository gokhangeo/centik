using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Centik;

internal abstract class DockWidget : Border
{
    public const double CardWidth = 150;
    protected readonly App App;
    public WidgetEntry Entry { get; }
    protected DockWidget(App app, WidgetEntry entry, double height = 150, double width = CardWidth)
    {
        App = app; Entry = entry;
        Width = width; Height = height; CornerRadius = new(24); Padding = new(12);
        BorderThickness = new(1); BorderBrush = UI.Line; SnapsToDevicePixels = true;
        Background = FeatureTheme.Card(app.Settings);
        ClipToBounds = false;
    }
    public static Brush CardBrush(double opacity)
    {
        byte a = (byte)Math.Round(255 * Math.Clamp(opacity, 0, 1));
        var b = new LinearGradientBrush(Color.FromArgb(a, 0x2B, 0x28, 0x25), Color.FromArgb(a, 0x17, 0x16, 0x15), 90); b.Freeze(); return b;
    }
    protected static TextBlock Caption(string text) { var t = UI.T(text, 11, UI.Muted, FontWeights.SemiBold); return t; }
    // Called every second while the dock is visible.
    public virtual void Tick(DateTimeOffset now) { }
    // Called every ten seconds and after data changes.
    public virtual void Refresh() { }
    public virtual void Detach() { }
    // True while the widget has an editor or menu open; the dock stays expanded.
    public virtual bool Busy => false;

    public static DockWidget Create(App app, WidgetEntry entry) => entry.Type switch
    {
        "gorev" => new TaskWidget(app, entry),
        "dijital-saat" => new DigitalClockWidget(app, entry),
        "analog-saat" => new AnalogClockWidget(app, entry),
        "pil" => new PowerWidget(app, entry),
        "alti-hafta" => new StreakWidget(app, entry),
        "su" => new WaterWidget(app, entry),
        "not" => new NoteWidget(app, entry),
        "pano" => new ClipboardWidget(app, entry),
        "dosyalar" => new FilesWidget(app, entry),
        "personel" => new PersonnelCard(app, entry),
        "drop" => new LaunchWidget(app, entry, "Çentik Drop", "Bulutsuz · Telefon ↔ PC", "QR ile aktar", () => FeatureWindows.Drop(app)),
        "ai" => new LaunchWidget(app, entry, "Çentik AI", "Yerel ve web", "Asistana sor", () => FeatureWindows.AI(app)),
        "kontrol" => new LaunchWidget(app, entry, "Kontrol", "Ses · Sistem", "Kontrol merkezi", () => FeatureWindows.Control(app)),
        _ => throw new ArgumentException(entry.Type),
    };
}

internal sealed class DigitalClockWidget : DockWidget
{
    private readonly TextBlock time = UI.T("", 42, UI.Ink, FontWeights.Light), seconds = UI.T("", 16, UI.Muted), date = UI.T("", 12, UI.Muted);
    public DigitalClockWidget(App app, WidgetEntry entry) : base(app, entry, 110)
    {
        time.FontFamily = UI.Display; seconds.FontFamily = UI.Display;
        seconds.VerticalAlignment = VerticalAlignment.Bottom; seconds.Margin = new(3, 0, 0, 9);
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        row.Children.Add(time); row.Children.Add(seconds);
        date.HorizontalAlignment = HorizontalAlignment.Center;
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(row); stack.Children.Add(date);
        Child = stack; Tick(DateTimeOffset.Now);
    }
    public override void Tick(DateTimeOffset now)
    {
        var t = DateTime.Now;
        time.Text = t.ToString("HH:mm");
        seconds.Text = t.ToString("ss"); seconds.Visibility = App.Settings.ClockSeconds ? Visibility.Visible : Visibility.Collapsed;
        date.Text = t.ToString("d MMMM dddd", Fmt.Tr); date.Visibility = App.Settings.ClockDate ? Visibility.Visible : Visibility.Collapsed;
        Height = App.Settings.ClockDate ? 110 : 92;
    }
}

internal sealed class AnalogClockWidget : DockWidget
{
    private readonly RotateTransform hour = new(0, 50, 50), minute = new(0, 50, 50), second = new(0, 50, 50);
    private readonly System.Windows.Shapes.Line secondHand;
    private readonly TextBlock date = UI.T("", 10, UI.Accent, FontWeights.SemiBold);
    public AnalogClockWidget(App app, WidgetEntry entry) : base(app, entry)
    {
        var canvas = new Canvas { Width = 100, Height = 100 };
        canvas.Children.Add(new System.Windows.Shapes.Ellipse { Width = 100, Height = 100, Fill = UI.Brush("#14FFFFFF") });
        for (int i = 0; i < 12; i++)
        {
            bool major = i % 3 == 0;
            var tick = new System.Windows.Shapes.Line { X1 = 50, Y1 = 5, X2 = 50, Y2 = major ? 13 : 10, Stroke = major ? UI.Ink : UI.Muted, StrokeThickness = major ? 2.2 : 1.4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = new RotateTransform(i * 30, 50, 50) };
            canvas.Children.Add(tick);
        }
        Canvas.SetLeft(date, 0); Canvas.SetTop(date, 62); date.Width = 100; date.TextAlignment = TextAlignment.Center;
        canvas.Children.Add(date);
        canvas.Children.Add(Hand(26, 3.6, UI.Ink, hour));
        canvas.Children.Add(Hand(38, 2.4, UI.Ink, minute));
        secondHand = Hand(40, 1.2, UI.Accent, second); secondHand.Y2 = 60; canvas.Children.Add(secondHand);
        canvas.Children.Add(Dot());
        Child = new Viewbox { Child = canvas, Stretch = Stretch.Uniform };
        Tick(DateTimeOffset.Now);
    }
    private static System.Windows.Shapes.Line Hand(double length, double thickness, Brush brush, RotateTransform rotate)
        => new() { X1 = 50, Y1 = 50 - length, X2 = 50, Y2 = 54, Stroke = brush, StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = rotate };
    private static UIElement Dot() { var e = new System.Windows.Shapes.Ellipse { Width = 6, Height = 6, Fill = UI.Accent }; Canvas.SetLeft(e, 47); Canvas.SetTop(e, 47); return e; }
    public override void Tick(DateTimeOffset now)
    {
        var t = DateTime.Now;
        second.Angle = t.Second * 6; minute.Angle = t.Minute * 6 + t.Second * .1; hour.Angle = t.Hour % 12 * 30 + t.Minute * .5;
        secondHand.Visibility = App.Settings.AnalogSeconds ? Visibility.Visible : Visibility.Collapsed;
        date.Text = t.ToString("d MMM", Fmt.Tr).ToUpper(Fmt.Tr); date.Visibility = App.Settings.AnalogDate ? Visibility.Visible : Visibility.Collapsed;
    }
}
