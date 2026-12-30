using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Centik;

// Sticky note: click, write, click away; saved automatically.
internal sealed class NoteWidget : DockWidget
{
    private readonly TextBox box = new()
    {
        AcceptsReturn = true, AcceptsTab = false, TextWrapping = TextWrapping.Wrap, Background = Brushes.Transparent, BorderThickness = new(0),
        Padding = new(0), Margin = new(0), VerticalContentAlignment = VerticalAlignment.Top, FontSize = 13, Foreground = UI.Ink,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
    };
    private readonly TextBlock placeholder = UI.Wrap("Yazmak için tıkla…", 13, UI.Faint);
    private readonly DispatcherTimer save = new() { Interval = TimeSpan.FromMilliseconds(600) };

    public NoteWidget(App app, WidgetEntry entry) : base(app, entry, 160)
    {
        Background = NoteBrush(app.Settings.CardOpacity);
        var root = new Grid();
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); root.RowDefinitions.Add(new());
        var caption = Caption("Not"); caption.Foreground = UI.Accent; caption.Margin = new(0, 0, 0, 4);
        root.Children.Add(caption);
        box.Text = app.Data.Notes.TryGetValue(entry.Id, out var text) ? text : "";
        System.Windows.Automation.AutomationProperties.SetName(box, "Yapışkan not");
        placeholder.IsHitTestVisible = false; placeholder.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetRow(box, 1); Grid.SetRow(placeholder, 1);
        root.Children.Add(box); root.Children.Add(placeholder);
        Child = root;
        box.TextChanged += (_, _) => { save.Stop(); save.Start(); UpdatePlaceholder(); };
        box.GotKeyboardFocus += (_, _) => UpdatePlaceholder();
        box.LostKeyboardFocus += (_, _) => { Save(); UpdatePlaceholder(); };
        box.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Keyboard.ClearFocus(); e.Handled = true; } };
        save.Tick += (_, _) => Save();
        MouseLeftButtonDown += (_, _) => box.Focus();
        UpdatePlaceholder();
    }
    private static Brush NoteBrush(double opacity)
    {
        byte a = (byte)Math.Round(255 * Math.Clamp(opacity, 0, 1));
        var b = new LinearGradientBrush(Color.FromArgb(a, 0x33, 0x2D, 0x22), Color.FromArgb(a, 0x1F, 0x1C, 0x17), 90); b.Freeze(); return b;
    }
    private void UpdatePlaceholder() => placeholder.Visibility = box.Text.Length == 0 && !box.IsKeyboardFocused ? Visibility.Visible : Visibility.Collapsed;
    private void Save()
    {
        save.Stop();
        string current = App.Data.Notes.TryGetValue(Entry.Id, out var t) ? t : "";
        if (current == box.Text) return;
        App.Data.Notes[Entry.Id] = box.Text; App.SaveDataSoon();
    }
    public override void Detach() => Save();
}
