using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Centik;

// The dock's character. Ported from the original Çentik assistant orb: retained WPF
// transforms drive gaze, blinking, breathing and press feedback, so the motion runs on
// the render thread at display rate without per-frame managed work.
internal sealed class BotCharacter : FrameworkElement
{
    private string shape = "gece";
    private Color color = UI.ColorOf("#0B0B0E");
    private bool hovered, pressed, idleAnimating, open;
    private readonly MatrixTransform idlePose = new(), viewport = new();
    private readonly TranslateTransform gaze = new(), lift = new();
    private readonly RotateTransform lean = new(0, 50, 50);
    private readonly ScaleTransform squash = new(1, 1, 50, 50), expression = new(1, 1, 50, 48), leftLid = new(1, 1, 38, 48), rightLid = new(1, 1, 62, 48);
    private readonly SolidColorBrush eyeBrush = new(Colors.White), happyBrush = new(Color.FromArgb(0, 255, 255, 255));
    private readonly RadialGradientBrush glowBrush;
    private readonly Pen happyPen;
    private readonly DispatcherTimer blinkTimer = new() { Interval = TimeSpan.FromSeconds(1.6) };
    private int blinks;
    private double lookX, requestedX = double.NaN, requestedY = double.NaN;

    public BotCharacter()
    {
        Width = Height = 60; Cursor = System.Windows.Input.Cursors.Hand;
        glowBrush = new RadialGradientBrush { Opacity = 0.5 };
        happyPen = new Pen(happyBrush, 5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        RebuildGlow();
        Loaded += (_, _) => Refresh(); Unloaded += (_, _) => { StopIdle(); blinkTimer.Stop(); };
        IsVisibleChanged += (_, _) => Refresh();
        MouseEnter += (_, _) => SetHover(true); MouseLeave += (_, _) => { SetHover(false); Press(false); };
        PreviewMouseLeftButtonDown += (_, _) => Press(true); PreviewMouseLeftButtonUp += (_, _) => Press(false);
        blinkTimer.Tick += (_, _) =>
        {
            Blink(); blinkTimer.Interval = TimeSpan.FromSeconds(2.4 + (++blinks % 4) * .6);
            if (!hovered && Math.Abs(lookX) < .05 && blinks % 3 == 0)
            {
                // Occasional glances when the pointer is far away.
                Animate(gaze, TranslateTransform.XProperty, gaze.X, blinks % 2 == 0 ? 4 : -4, 0, 900, 120);
                Animate(lean, RotateTransform.AngleProperty, lean.Angle, blinks % 2 == 0 ? 3 : -3, 0, 950, 120);
            }
        };
    }

    public string Shape { get => shape; set { if (shape == value) return; shape = value; ApplyEyeCenters(); RebuildGlow(); InvalidateVisual(); } }
    public string BodyColor { set { var c = UI.ColorOf(value); if (c == color) return; color = c; RebuildGlow(); InvalidateVisual(); } }
    // While the dock is open the bot looks happy.
    public bool Open { get => open; set { if (open == value) return; open = value; UpdateMood(); } }

    private double BaseGlow => shape == "gece" ? 0.55 : 0.18;
    private void RebuildGlow()
    {
        var rim = shape == "gece" || Luma(color) < 60 ? Color.FromRgb(150, 175, 255) : Lighten(color, 0.35);
        glowBrush.GradientStops.Clear();
        glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, rim.R, rim.G, rim.B), 0.70));
        glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(150, rim.R, rim.G, rim.B), 0.86));
        glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, rim.R, rim.G, rim.B), 1.0));
        glowBrush.BeginAnimation(Brush.OpacityProperty, null); glowBrush.Opacity = hovered ? BaseGlow + 0.35 : BaseGlow;
    }
    private static double Luma(Color c) => c.R * .2126 + c.G * .7152 + c.B * .0722;
    private static Color Lighten(Color c, double t) => Color.FromRgb((byte)(c.R + (255 - c.R) * t), (byte)(c.G + (255 - c.G) * t), (byte)(c.B + (255 - c.B) * t));
    private static Color Darken(Color c, double t) => Color.FromRgb((byte)(c.R * (1 - t)), (byte)(c.G * (1 - t)), (byte)(c.B * (1 - t)));

    private (double L, double R, double Y, double W, double H, double Rad) Eyes => shape switch
    {
        "klasik" => (35, 65, 41, 16, 30, 8),
        "damla" => (39, 61, 64, 11, 20, 5.5),
        "robot" => (37, 63, 52, 14, 14, 4),
        "kedi" => (38, 62, 58, 11, 18, 5.5),
        "hayalet" => (39, 61, 50, 11, 19, 5.5),
        _ => (38, 62, 48, 12, 22, 6),
    };
    private void ApplyEyeCenters()
    {
        var e = Eyes;
        leftLid.CenterX = e.L; rightLid.CenterX = e.R; leftLid.CenterY = rightLid.CenterY = expression.CenterY = e.Y;
    }

    public void LookAt(double x, double y)
    {
        x = Math.Clamp(double.IsFinite(x) ? x : 0, -1, 1); y = Math.Clamp(double.IsFinite(y) ? y : 0, -1, 1); lookX = x;
        if (Math.Abs(x - requestedX) < .01 && Math.Abs(y - requestedY) < .01) return; requestedX = x; requestedY = y;
        Move(gaze, TranslateTransform.XProperty, x * 6, 140); Move(gaze, TranslateTransform.YProperty, y * 4.5, 140); Move(lean, RotateTransform.AngleProperty, x * 5, 200);
    }
    public void SetHover(bool value)
    {
        if (hovered == value) return; hovered = value;
        RefreshIdle();
        if (!pressed) { Move(squash, ScaleTransform.ScaleXProperty, value ? 1.06 : 1, 200); Move(squash, ScaleTransform.ScaleYProperty, value ? 1.06 : 1, 200); }
        Move(lift, TranslateTransform.YProperty, value ? -2 : 0, 200);
        Motion.To(glowBrush, Brush.OpacityProperty, value ? BaseGlow + 0.35 : BaseGlow, 260);
        UpdateMood();
    }
    public void Press(bool value)
    {
        if (pressed == value) return; pressed = value;
        RefreshIdle();
        if (value) { Move(squash, ScaleTransform.ScaleXProperty, 1.08, 90); Move(squash, ScaleTransform.ScaleYProperty, .93, 90); }
        else { Bounce(); Pulse(); }
        UpdateMood();
    }
    private void UpdateMood()
    {
        // Happy arcs on hover/open, a squint while pressed, plain eyes otherwise.
        bool happy = (hovered || open) && !pressed;
        Motion.To(eyeBrush, Brush.OpacityProperty, happy ? 0 : 1, 180);
        Motion.To(happyBrush, Brush.OpacityProperty, happy ? 1 : 0, 180);
        happyBrush.Color = Colors.White;
        Move(expression, ScaleTransform.ScaleYProperty, pressed ? .55 : 1, 120);
    }
    public void Pulse()
    {
        if (!Motion.Enabled) return;
        double end = hovered ? BaseGlow + 0.35 : BaseGlow;
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(700), FillBehavior = FillBehavior.Stop };
        a.KeyFrames.Add(new EasingDoubleKeyFrame(glowBrush.Opacity, KeyTime.FromPercent(0)));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromPercent(0.3), new CubicEase { EasingMode = EasingMode.EaseOut }));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(end, KeyTime.FromPercent(1), new CubicEase { EasingMode = EasingMode.EaseInOut }));
        glowBrush.Opacity = end; glowBrush.BeginAnimation(Brush.OpacityProperty, a);
    }
    public void Blink()
    {
        if (!IsLoaded || !IsVisible || !Motion.Enabled) return;
        Animate(leftLid, ScaleTransform.ScaleYProperty, leftLid.ScaleY, .06, 1, 230); Animate(rightLid, ScaleTransform.ScaleYProperty, rightLid.ScaleY, .06, 1, 230, 18);
    }
    private void Move(Animatable target, DependencyProperty property, double value, double duration)
    {
        if (!Motion.Enabled || !IsVisible) { target.BeginAnimation(property, null); target.SetValue(property, value); }
        else Motion.To(target, property, value, duration);
    }
    private static void Animate(Animatable target, DependencyProperty property, double start, double middle, double end, double duration, double delay = 0)
    {
        target.BeginAnimation(property, null); target.SetValue(property, end);
        var animation = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(duration), BeginTime = TimeSpan.FromMilliseconds(delay), FillBehavior = FillBehavior.Stop };
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(start, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(middle, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(duration * .42)), new CubicEase { EasingMode = EasingMode.EaseOut }));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(end, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(duration)), new CubicEase { EasingMode = EasingMode.EaseInOut }));
        target.BeginAnimation(property, animation);
    }
    private void Bounce()
    {
        double target = hovered ? 1.06 : 1;
        if (!Motion.Enabled) { Move(squash, ScaleTransform.ScaleXProperty, target, 0); Move(squash, ScaleTransform.ScaleYProperty, target, 0); return; }
        Animate(squash, ScaleTransform.ScaleXProperty, squash.ScaleX, 1.09, target, 300); Animate(squash, ScaleTransform.ScaleYProperty, squash.ScaleY, 1.09, target, 300);
    }
    private void Refresh()
    {
        bool visible = IsLoaded && IsVisible;
        if (visible && Motion.Enabled) { if (!blinkTimer.IsEnabled) blinkTimer.Start(); } else blinkTimer.Stop();
        RefreshIdle(); InvalidateVisual();
    }
    private void RefreshIdle()
    {
        bool animate = IsLoaded && IsVisible && !pressed && Motion.Enabled;
        if (!animate) { StopIdle(); return; }
        if (idleAnimating) return; idleAnimating = true;
        idlePose.ApplyAnimationClock(MatrixTransform.MatrixProperty, BotIdleMotion.Shared.CreateClock());
    }
    private void StopIdle()
    {
        if (!idleAnimating) return; idleAnimating = false;
        idlePose.BeginAnimation(MatrixTransform.MatrixProperty, null); idlePose.Matrix = Matrix.Identity;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight); if (size <= 0) return;
        var matrix = new Matrix(size / 100, 0, 0, size / 100, (ActualWidth - size) / 2, (ActualHeight - size) / 2);
        if (viewport.Matrix != matrix) viewport.Matrix = matrix;
        dc.PushTransform(viewport); dc.PushTransform(idlePose); dc.PushTransform(lift); dc.PushTransform(lean); dc.PushTransform(squash);

        // Soft rim glow behind every shape (strongest on the default glossy orb).
        dc.DrawEllipse(glowBrush, null, new Point(50, shape is "damla" ? 58 : shape == "kedi" ? 56 : 50), 50, 50);

        var light = Lighten(color, Luma(color) < 40 ? 0.22 : 0.18); var dark = Darken(color, 0.45);
        var body = new RadialGradientBrush { GradientOrigin = new Point(.35, .25), Center = new Point(.42, .35), RadiusX = .75, RadiusY = .75 };
        body.GradientStops.Add(new GradientStop(light, 0)); body.GradientStops.Add(new GradientStop(color, .55)); body.GradientStops.Add(new GradientStop(dark, 1)); body.Freeze();
        var rimBrush = new LinearGradientBrush(Color.FromArgb(150, 205, 215, 255), Color.FromArgb(25, 255, 255, 255), 90); rimBrush.Freeze();
        var rim = new Pen(rimBrush, shape == "gece" ? 1.3 : 1.1); rim.Freeze();
        var e = Eyes;

        switch (shape)
        {
            case "klasik":
            {
                var edge = new Pen(UI.Brush("#777D88"), 1); edge.Freeze();
                dc.DrawEllipse(new SolidColorBrush(color), edge, new Point(50, 50), 43, 43);
                break;
            }
            case "damla":
                dc.DrawGeometry(body, rim, Geometry.Parse("M50,8 C50,8 14,46 14,64 A36,34 0 0 0 86,64 C86,46 50,8 50,8 Z"));
                break;
            case "robot":
            {
                var antenna = new Pen(new SolidColorBrush(light), 3) { StartLineCap = PenLineCap.Round }; antenna.Freeze();
                dc.DrawLine(antenna, new Point(50, 24), new Point(50, 11));
                dc.DrawEllipse(UI.Accent, null, new Point(50, 9), 4.5, 4.5);
                dc.DrawRoundedRectangle(body, rim, new Rect(14, 24, 72, 60), 18, 18);
                dc.DrawRoundedRectangle(new SolidColorBrush(Darken(color, .25)), null, new Rect(9, 46, 6, 16), 3, 3);
                dc.DrawRoundedRectangle(new SolidColorBrush(Darken(color, .25)), null, new Rect(85, 46, 6, 16), 3, 3);
                break;
            }
            case "kedi":
                dc.DrawGeometry(body, rim, Geometry.Parse("M17,40 L22,12 L40,28 A36,36 0 0 1 60,28 L78,12 L83,40 A36,34 0 1 1 17,40 Z"));
                var nose = new SolidColorBrush(Color.FromRgb(255, 170, 170)); nose.Freeze();
                dc.DrawGeometry(nose, null, Geometry.Parse("M47,69 L53,69 L50,73 Z"));
                break;
            case "hayalet":
                dc.DrawGeometry(body, rim, Geometry.Parse("M16,52 A34,34 0 0 1 84,52 V88 L76,81 L68,88 L59,81 L50,88 L41,81 L32,88 L24,81 L16,88 Z"));
                break;
            default:
            {
                // Glossy night orb with a specular highlight.
                dc.DrawEllipse(body, rim, new Point(50, 50), 42, 42);
                var shine = new RadialGradientBrush(Color.FromArgb(90, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)); shine.Freeze();
                dc.DrawEllipse(shine, null, new Point(42, 24), 20, 9);
                break;
            }
        }

        dc.PushTransform(gaze); dc.PushTransform(expression);
        for (int i = 0; i < 2; i++)
        {
            double x = i == 0 ? e.L : e.R;
            dc.PushTransform(i == 0 ? leftLid : rightLid);
            if (shape == "gece")
            {
                var halo = new SolidColorBrush(Color.FromArgb(40, 200, 215, 255)); halo.Freeze();
                dc.PushOpacity(1); dc.DrawRoundedRectangle(halo, null, new Rect(x - e.W / 2 - 3, e.Y - e.H / 2 - 3, e.W + 6, e.H + 6), e.Rad + 3, e.Rad + 3); dc.Pop();
            }
            dc.DrawRoundedRectangle(eyeBrush, null, new Rect(x - e.W / 2, e.Y - e.H / 2, e.W, e.H), e.Rad, e.Rad);
            var arc = new PathGeometry(new[] { new PathFigure(new Point(x - e.W / 2 - 1, e.Y + 2), new[] { new ArcSegment(new Point(x + e.W / 2 + 1, e.Y + 2), new Size(e.W / 2 + 1, e.W / 2 + 2), 0, false, SweepDirection.Clockwise, true) }, false) });
            happyPen.Thickness = Math.Max(3.5, e.W * .42);
            dc.DrawGeometry(null, happyPen, arc);
            dc.Pop();
        }
        dc.Pop(); dc.Pop();
        dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
    }
}

// One retained clock composes breathing, floating and swaying.
internal sealed class BotIdleMotion : MatrixAnimationBase
{
    public static readonly BotIdleMotion Shared = Create();
    private static BotIdleMotion Create() { var m = new BotIdleMotion(); m.Freeze(); return m; }
    private BotIdleMotion() { Duration = Duration.Forever; }
    protected override Freezable CreateInstanceCore() => new BotIdleMotion();
    protected override Matrix GetCurrentValueCore(Matrix from, Matrix to, AnimationClock clock) => Pose(clock.CurrentTime?.TotalSeconds ?? 0);
    internal static double Sine(double seconds, double halfPeriod) => (1 - Math.Cos(Math.PI * (seconds % (halfPeriod * 2)) / halfPeriod)) / 2;
    internal static Matrix Pose(double seconds)
    {
        double scale = 1 + .035 * Sine(seconds, 2.4), angle = -3 * Sine(seconds, 3.4);
        var m = Matrix.Identity; m.ScaleAt(scale, scale, 50, 50); m.RotateAt(angle, 50, 50); m.Translate(0, -3.5 * Sine(seconds, 2.1)); return m;
    }
}
