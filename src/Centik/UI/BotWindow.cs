using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace Centik;

// The bot floats anywhere on any monitor. Click it to open the dock, drag it to move it,
// right-click for looks and settings. Its position is remembered.
internal sealed class BotWindow : Window
{
    private readonly App app;
    public BotCharacter Character { get; } = new();
    private Native.Point downAt, windowAt; private bool pressed, dragged;

    public BotWindow(App app)
    {
        this.app = app;
        Title = "Çentik"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = app.Settings.KeepAboveWindows; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight; ShowActivated = false;
        Content = new Grid { Margin = new(8), Children = { Character } };
        ToolTip = "Çentik · üzerine gel: dok · sürükle: taşı · sağ tık: menü";
        ApplyLook();
        SourceInitialized += (_, _) => Native.MakeNoActivate(this);
        MouseLeftButtonDown += (_, e) =>
        {
            Native.GetCursorPos(out downAt); var r = PixelRect; windowAt = new Native.Point { X = r.Left, Y = r.Top };
            pressed = true; dragged = false; CaptureMouse(); e.Handled = true;
        };
        MouseMove += (_, _) =>
        {
            if (!pressed || !IsMouseCaptured) return;
            Native.GetCursorPos(out var p);
            int dx = p.X - downAt.X, dy = p.Y - downAt.Y;
            if (!dragged && Math.Abs(dx) < 5 && Math.Abs(dy) < 5) return;
            if (!dragged) { dragged = true; if (app.Dock.Expanded) app.Dock.Collapse(); Character.Press(false); }
            Native.Move(this, windowAt.X + dx, windowAt.Y + dy);
        };
        MouseLeftButtonUp += (_, _) =>
        {
            if (!pressed) return; pressed = false; Character.Press(false);
            if (IsMouseCaptured) ReleaseMouseCapture();
            if (dragged) SavePosition(); else app.ToggleDock();
        };
        LostMouseCapture += (_, _) => { if (pressed && dragged) SavePosition(); pressed = false; };
        MouseRightButtonUp += (_, e) => { var menu = app.BotMenu(); menu.PlacementTarget = this; menu.IsOpen = true; e.Handled = true; };
        // Dragging files onto the bot opens the dock so they can be dropped on the shortcuts card.
        AllowDrop = true;
        DragEnter += (_, e) => { if (app.Settings.Mode == "Bot" && !app.Dock.Expanded) app.Dock.Expand(); e.Effects = DragDropEffects.None; e.Handled = true; };
        DpiChanged += (_, _) => { if (app.Dock.Expanded) app.Dock.Reposition(); };
    }

    public Native.Rect PixelRect => Native.WindowRect(this);
    public bool Contains(Native.Point p) { var r = PixelRect; return p.X >= r.Left && p.X < r.Right && p.Y >= r.Top && p.Y < r.Bottom; }
    public void ApplyLook()
    {
        var s = app.Settings;
        Topmost = s.KeepAboveWindows;
        Character.Width = Character.Height = s.BotSize; Character.Shape = s.BotShape; Character.BodyColor = s.BotColor;
    }
    public void Place()
    {
        var s = app.Settings; var r = PixelRect;
        if (s.BotX is int x && s.BotY is int y && Forms.Screen.AllScreens.Any(sc => sc.WorkingArea.Contains(x + r.Width / 2, y + r.Height / 2)))
        { Native.Move(this, x, y); return; }
        var screen = Forms.Screen.PrimaryScreen ?? Forms.Screen.AllScreens[0]; var wa = screen.WorkingArea;
        Native.Move(this, wa.Right - r.Width - (int)(16 * Native.Scale(screen)), wa.Top + (wa.Height - r.Height) / 2);
    }
    // Keeps the bot fully on the monitor it was dropped on and remembers the spot.
    public void SavePosition()
    {
        var r = PixelRect;
        var screen = Forms.Screen.FromRectangle(new System.Drawing.Rectangle(r.Left, r.Top, Math.Max(1, r.Width), Math.Max(1, r.Height)));
        var wa = screen.WorkingArea;
        int x = Math.Clamp(r.Left, wa.Left, Math.Max(wa.Left, wa.Right - r.Width)), y = Math.Clamp(r.Top, wa.Top, Math.Max(wa.Top, wa.Bottom - r.Height));
        if (x != r.Left || y != r.Top) Native.Move(this, x, y);
        app.Settings.BotX = x; app.Settings.BotY = y; app.SaveSettings();
    }
    public void Track(Native.Point p)
    {
        if (!IsVisible) return;
        try { var local = Character.PointFromScreen(new Point(p.X, p.Y)); Character.LookAt((local.X - Character.ActualWidth / 2) / 360, (local.Y - Character.ActualHeight / 2) / 280); }
        catch (InvalidOperationException) { }
    }
}
