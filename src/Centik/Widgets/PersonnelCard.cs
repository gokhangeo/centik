using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Centik;

internal sealed record PersonnelRow(string Name, string Title, string Unit);

internal static class PersonnelCache
{
    private static string PathFor(App app) => Path.Combine(app.Store.DirectoryPath, "personel-local.dpapi");
    internal static PersonnelRow[] Load(App app)
    {
        try
        {
            var path = PathFor(app);
            if (!File.Exists(path)) return Array.Empty<PersonnelRow>();
            return JsonSerializer.Deserialize<PersonnelRow[]>(ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser)) ?? Array.Empty<PersonnelRow>();
        }
        catch { return Array.Empty<PersonnelRow>(); }
    }
    internal static void Save(App app, PersonnelRow[] rows)
    {
        // Keep only the three fields needed for the local directory. No phone, ID, PIN or API token.
        var clean = rows.Where(r => !string.IsNullOrWhiteSpace(r.Name)).Take(5000).ToArray();
        if (clean.Length == 0) return;
        string path = PathFor(app), temp = path + ".tmp";
        Directory.CreateDirectory(app.Store.DirectoryPath);
        File.WriteAllBytes(temp, ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(clean), null, DataProtectionScope.CurrentUser));
        File.Move(temp, path, true);
    }
    internal static void Clear(App app) { File.Delete(PathFor(app)); File.Delete(PathFor(app) + ".tmp"); }
    internal static string Fold(string value)
    {
        var text = value.Trim().ToLower(new CultureInfo("tr-TR")).Replace('ı', 'i').Normalize(NormalizationForm.FormD);
        return new string(text.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC);
    }
    internal static PersonnelRow[] Search(PersonnelRow[] rows, string query)
    {
        var words = Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return rows.Where(r => words.All(q => Fold(r.Name + " " + r.Title + " " + r.Unit).Contains(q, StringComparison.Ordinal)))
            .OrderBy(r => r.Name, StringComparer.Create(new CultureInfo("tr-TR"), true)).ToArray();
    }
}

internal sealed class PersonnelCard : DockWidget
{
    private readonly TextBox search = new() { FontSize = 13, Padding = new(7), Margin = new(0, 8, 0, 5), ToolTip = "Ad, unvan veya birim yazın" };
    private readonly ListBox list = new() { Background = Brushes.Transparent, BorderThickness = new(0), Foreground = UI.Ink, FontSize = 12, HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock status = UI.Wrap("", 11, UI.Muted);
    private PersonnelRow[] rows = Array.Empty<PersonnelRow>();
    internal PersonnelCard(App app, WidgetEntry entry) : base(app, entry, 410, 310)
    {
        var grid = new DockPanel();
        var top = new StackPanel();
        top.Children.Add(UI.T("Personel", 18, UI.Ink, FontWeights.SemiBold));
        top.Children.Add(search); top.Children.Add(status);
        var sync = new Button { Content = "Listeyi güncelle", Margin = new(0, 5, 0, 2), Padding = new(6), ToolTip = "Mersin Norm sayfasından yetkili listeyi al" };
        sync.Click += (_, _) => FeatureWindows.Personnel(app); top.Children.Add(sync);
        var menu = new ContextMenu();
        var clear = new MenuItem { Header = "Yerel personel listesini sil" };
        clear.Click += (_, _) => { PersonnelCache.Clear(App); Refresh(); }; menu.Items.Add(clear);
        sync.ContextMenu = menu;
        DockPanel.SetDock(top, Dock.Top); grid.Children.Add(top);
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        grid.Children.Add(list); Child = grid;
        search.TextChanged += (_, _) => Render();
        Refresh();
    }
    private void Render()
    {
        var found = PersonnelCache.Search(rows, search.Text);
        status.Text = rows.Length == 0 ? "Listeyi güncelle ile ilk aktarımı yapın." : $"{found.Length} / {rows.Length} personel";
        list.ItemsSource = found.Select(r => r.Name + "\n" + r.Title + " · " + r.Unit).ToArray();
    }
    public override void Refresh()
    {
        var next = PersonnelCache.Load(App);
        if (!rows.SequenceEqual(next)) { rows = next; Render(); }
        else if (status.Text.Length == 0) Render();
    }
}
