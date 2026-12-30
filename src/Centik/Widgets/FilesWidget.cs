using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Centik;

// "Kısayol dosyaları": a shelf of shortcuts to files and folders (paths, never copies),
// modelled on the Ataç shelf. Drop files on the card, click to copy for Ctrl+V,
// double-click to open, drag an item out to Explorer or another app.
internal sealed class FilesWidget : DockWidget
{
    private static readonly Dictionary<string, ImageSource?> iconCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly WrapPanel items = new();
    private readonly TextBlock status = UI.T("", 10.5, UI.Accent);
    private readonly DispatcherTimer statusTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool menuOpen;
    private Point dragStart; private string? dragPath;

    public FilesWidget(App app, WidgetEntry entry) : base(app, entry, 216)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); root.RowDefinitions.Add(new());
        var header = new DockPanel { Margin = new(0, 0, 0, 6) };
        var add = UI.IconButton(Icons.Plus, "Dosya veya klasör ekle", () => { }, 24);
        var addMenu = new ContextMenu();
        addMenu.Opened += (_, _) => menuOpen = true; addMenu.Closed += (_, _) => menuOpen = false;
        var addFiles = new MenuItem { Header = "Dosya ekle…" }; addFiles.Click += (_, _) => PickFiles();
        var addFolder = new MenuItem { Header = "Klasör ekle…" }; addFolder.Click += (_, _) => PickFolder();
        addMenu.Items.Add(addFiles); addMenu.Items.Add(addFolder);
        add.Click += (_, _) => { addMenu.PlacementTarget = add; addMenu.IsOpen = true; };
        var all = UI.IconButton(Icons.Copy, "Tümünü panoya kopyala (Ctrl+V ile yapıştır)", () => Copy(App.Data.Files), 24);
        all.Margin = new(0, 0, 4, 0);
        DockPanel.SetDock(add, Dock.Right); DockPanel.SetDock(all, Dock.Right);
        header.Children.Add(add); header.Children.Add(all);
        var titles = new StackPanel(); titles.Children.Add(Caption("Kısayollar")); titles.Children.Add(status);
        header.Children.Add(titles);
        root.Children.Add(header);
        var scroll = new ScrollViewer { Content = items, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new(-4, 0, -8, 0) };
        Grid.SetRow(scroll, 1); root.Children.Add(scroll);
        Child = root;
        AllowDrop = true;
        DragEnter += OnDragOver; DragOver += OnDragOver; DragLeave += (_, _) => BorderBrush = UI.Line;
        Drop += OnDrop;
        statusTimer.Tick += (_, _) => { statusTimer.Stop(); status.Text = ""; };
        Refresh();
    }
    public override bool Busy => menuOpen;
    private void Flash(string text) { status.Text = text; statusTimer.Stop(); statusTimer.Start(); }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop) || App.Dock?.DraggingOut == true) return;
        e.Effects = DragDropEffects.Link | DragDropEffects.Copy; BorderBrush = UI.Accent; e.Handled = true;
    }
    private void OnDrop(object sender, DragEventArgs e)
    {
        BorderBrush = UI.Line;
        if (!e.Data.GetDataPresent(DataFormats.FileDrop) || App.Dock?.DraggingOut == true) return;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths) AddPaths(paths);
        e.Handled = true;
    }
    internal void AddPaths(IEnumerable<string> paths)
    {
        int added = 0;
        foreach (var p in paths)
        {
            if (string.IsNullOrWhiteSpace(p)) continue;
            string full; try { full = Path.GetFullPath(p); } catch { continue; }
            if (App.Data.Files.Any(f => string.Equals(f, full, StringComparison.OrdinalIgnoreCase))) continue;
            App.Data.Files.Add(full); added++;
        }
        if (added > 0) { App.DataChangedSave(); Flash(added == 1 ? "Eklendi" : added + " öğe eklendi"); }
    }
    private void PickFiles()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = "Kısayol olarak eklenecek dosyaları seç" };
        App.Dock?.Hold(true);
        try { if (dialog.ShowDialog() == true) AddPaths(dialog.FileNames); } finally { App.Dock?.Hold(false); }
    }
    private void PickFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Multiselect = true, Title = "Kısayol olarak eklenecek klasörleri seç" };
        App.Dock?.Hold(true);
        try { if (dialog.ShowDialog() == true) AddPaths(dialog.FolderNames); } finally { App.Dock?.Hold(false); }
    }
    private void Copy(IEnumerable<string> paths)
    {
        var existing = paths.Where(p => File.Exists(p) || Directory.Exists(p)).ToList();
        if (existing.Count == 0) { Flash("Kopyalanacak dosya yok"); return; }
        var collection = new StringCollection(); collection.AddRange(existing.ToArray());
        if (App.CopyFiles(collection)) Flash(existing.Count == 1 ? "Kopyalandı · Ctrl+V" : existing.Count + " öğe kopyalandı · Ctrl+V");
        else Flash("Pano meşgul");
    }
    private static bool Exists(string p) => File.Exists(p) || Directory.Exists(p);
    private static ImageSource? IconFor(string path, bool exists)
    {
        string key = exists ? path : "?" + Path.GetExtension(path);
        if (iconCache.TryGetValue(key, out var icon)) return icon;
        try { icon = Native.ShellIcon(path, exists); } catch { icon = null; }
        if (iconCache.Count > 300) iconCache.Clear();
        iconCache[key] = icon; return icon;
    }
    public override void Refresh()
    {
        items.Children.Clear();
        if (App.Data.Files.Count == 0)
        {
            var hint = UI.Wrap("Dosya veya klasörleri buraya sürükle ya da + ile ekle.", 11.5, UI.Faint); hint.Margin = new(4, 0, 0, 0);
            items.Children.Add(hint); return;
        }
        foreach (var path in App.Data.Files.ToList()) items.Children.Add(Item(path));
    }
    private FrameworkElement Item(string path)
    {
        bool exists = Exists(path);
        string name = Path.GetFileName(path.TrimEnd('\\', '/')); if (name.Length == 0) name = path;
        var stack = new StackPanel { Width = 42 };
        var icon = IconFor(path, exists);
        if (icon != null) stack.Children.Add(new Image { Source = icon, Width = 28, Height = 28, HorizontalAlignment = HorizontalAlignment.Center });
        else stack.Children.Add(UI.Icon(Icons.Folder, 26, UI.Muted));
        var label = UI.T(name, 9.5, exists ? UI.Ink : UI.Muted); label.HorizontalAlignment = HorizontalAlignment.Center; label.MaxWidth = 42; label.Margin = new(0, 3, 0, 0);
        stack.Children.Add(label);
        var cell = new Border { Child = stack, Padding = new(0, 4, 0, 3), Margin = new(1), CornerRadius = new(8), Background = Brushes.Transparent, Cursor = Cursors.Hand, Opacity = exists ? 1 : 0.4, Tag = "nodrag" };
        cell.ToolTip = (exists ? "" : "Bulunamadı · ") + path + "\nTıkla: kopyala · Çift tıkla: aç · Sürükle: dışarı taşı";
        cell.MouseEnter += (_, _) => cell.Background = UI.Brush("#1CFFFFFF");
        cell.MouseLeave += (_, _) => cell.Background = Brushes.Transparent;
        cell.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) { Open(path); e.Handled = true; dragPath = null; return; }
            dragStart = e.GetPosition(this); dragPath = path;
        };
        cell.PreviewMouseMove += (_, e) =>
        {
            if (dragPath != path || e.LeftButton != MouseButtonState.Pressed || !Exists(path)) return;
            var p = e.GetPosition(this);
            if (Math.Abs(p.X - dragStart.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(p.Y - dragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            dragPath = null; e.Handled = true;
            App.Dock?.BeginDragOut();
            try { DragDrop.DoDragDrop(cell, new DataObject(DataFormats.FileDrop, new[] { path }), DragDropEffects.Copy | DragDropEffects.Link | DragDropEffects.Move); }
            catch (Exception ex) { App.Store.Log(ex); }
            finally { App.Dock?.EndDragOut(); }
        };
        cell.PreviewMouseLeftButtonUp += (_, _) => { if (dragPath == path) { dragPath = null; Copy(new[] { path }); } };
        var menu = new ContextMenu();
        menu.Opened += (_, _) => menuOpen = true; menu.Closed += (_, _) => menuOpen = false;
        void MenuItem(string header, Action action, bool enabled = true) { var m = new MenuItem { Header = header, IsEnabled = enabled }; m.Click += (_, _) => action(); menu.Items.Add(m); }
        MenuItem("Aç", () => Open(path), exists);
        MenuItem("Konumu aç", () => Reveal(path));
        MenuItem("Panoya kopyala", () => Copy(new[] { path }), exists);
        MenuItem("Yolu kopyala", () => { if (App.CopyText(path)) Flash("Yol kopyalandı"); });
        menu.Items.Add(new Separator());
        MenuItem("Kaldır", () => { App.Data.Files.RemoveAll(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase)); App.DataChangedSave(); });
        MenuItem("Bulunamayanları kaldır", () => { App.Data.Files.RemoveAll(f => !Exists(f)); App.DataChangedSave(); });
        cell.ContextMenu = menu;
        return cell;
    }
    private void Open(string path)
    {
        if (!Exists(path)) { Flash("Bulunamadı"); return; }
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) { App.Store.Log(ex); Flash("Açılamadı"); }
    }
    private void Reveal(string path)
    {
        try
        {
            if (Exists(path)) Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true });
            else { var dir = Path.GetDirectoryName(path); if (dir != null && Directory.Exists(dir)) Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true }); else Flash("Konum bulunamadı"); }
        }
        catch (Exception ex) { App.Store.Log(ex); Flash("Konum açılamadı"); }
    }
}
