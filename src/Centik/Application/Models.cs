using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Centik;

public sealed class WidgetEntry
{
    public string Type { get; set; } = "";
    public string Id { get; set; } = "";
    public static WidgetEntry Create(string type) => new() { Type = type, Id = type + "-" + Guid.NewGuid().ToString("N")[..8] };
}

internal sealed record WidgetKind(string Type, string Name, string Description, bool Multi);

internal static class WidgetCatalog
{
    public static readonly WidgetKind[] All =
    {
        new("gorev", "Görev geri sayımı", "Şimşeğe bas; halka zaman geçtikçe boşalır, süre bitince sıradaki görev yukarı çıkar.", false),
        new("dijital-saat", "Dijital saat", "Rakamlarla saat; saniye ve tarih isteğe bağlı.", false),
        new("analog-saat", "Analog saat", "Kadranlı saat; saniye ve tarih isteğe bağlı.", false),
        new("pil", "Pil ve bağlantı", "Şarj ve çevrimiçi durumu tek çerçevede; çerçevenin kendisi pil.", false),
        new("alti-hafta", "Altı hafta", "Son 36 gün; iş bitirdiğin her gün bir nokta yanar.", false),
        new("su", "Su bardağı", "Bardak zamanla boşalır, “İçtim” deyince dolar.", false),
        new("not", "Yapışkan not", "Tıkla, yaz, dışarı tıkla; kendiliğinden kaydedilir.", true),
        new("pano", "Pano", "Kopyaladığın metinler; sabitle, tek tıkla yeniden kopyala.", false),
        new("dosyalar", "Kısayol dosyaları", "Sık kullandığın dosya ve klasörler; sürükle bırak, tıkla kopyala.", false),
        new("personel", "Personel", "Mersin Norm: isim, unvan ve birim araması.", false),
        new("drop", "Çentik Drop", "Bulutsuz Transfer ile telefon ↔ PC şifreli dosya ve metin aktar; aynı Wi-Fi gerekmez.", false),
        new("ai", "Çentik AI", "Yerel Ollama, ekran görüntüsü ve web asistanları.", false),
        new("kontrol", "Kontrol merkezi", "Ses, medya, sistem ve temalar.", false),
    };
    public static WidgetKind? Find(string type) => All.FirstOrDefault(k => k.Type == type);
    public static string Name(string type) => Find(type)?.Name ?? type;
    public static List<WidgetEntry> Defaults() => new[] { "personel", "drop", "ai", "kontrol", "gorev", "dijital-saat", "pil", "alti-hafta", "su", "not", "pano", "dosyalar" }.Select(WidgetEntry.Create).ToList();
    public static IEnumerable<WidgetKind> Addable(IEnumerable<WidgetEntry> current)
    {
        var used = current.Select(w => w.Type).ToHashSet();
        return All.Where(k => k.Multi || !used.Contains(k.Type));
    }
}

internal static class BotLooks
{
    public static readonly (string Id, string Name)[] Shapes =
    {
        ("gece", "Gece (parlak küre)"), ("klasik", "Klasik"), ("damla", "Damla"), ("robot", "Kare robot"), ("kedi", "Kedi"), ("hayalet", "Hayalet"),
    };
    public static readonly (string Hex, string Name)[] Colors =
    {
        ("#0B0B0E", "Gece siyahı"), ("#23262D", "Grafit"), ("#1E3A5F", "Gece mavisi"), ("#2F6F5E", "Nane"), ("#B8503B", "Mercan"),
        ("#5B4FC4", "Lavanta"), ("#B07A22", "Kehribar"), ("#B23F72", "Gül"), ("#E9E6DF", "Kemik beyazı"),
    };
    public static string ShapeName(string id) => Shapes.FirstOrDefault(s => s.Id == id).Name ?? id;
}

public sealed class DockSettings
{
    // "Bot": the dock collapses into a draggable bot. "Kenar": an always-on edge dock.
    public string Mode { get; set; } = "Bot";
    public string Edge { get; set; } = "Right";
    public string Align { get; set; } = "Center";
    public string Monitor { get; set; } = "";
    public int EdgeMargin { get; set; } = 12;
    public bool AutoHide { get; set; }
    public bool HideFullscreen { get; set; } = true;
    public double Scale { get; set; } = 1.0;
    public double CardOpacity { get; set; } = 0.94;
    public bool GlassRail { get; set; } = true;
    public double GlassOpacity { get; set; } = 0.72;
    public bool KeepAboveWindows { get; set; }
    public bool CollapseOnLeave { get; set; } = true;
    public string BotShape { get; set; } = "gece";
    public string BotColor { get; set; } = "#0B0B0E";
    public double BotSize { get; set; } = 60;
    public string BotDirection { get; set; } = "Auto";
    public int? BotX { get; set; }
    public int? BotY { get; set; }
    public bool ReduceMotion { get; set; }
    public List<WidgetEntry> Widgets { get; set; } = WidgetCatalog.Defaults();
    public bool ClockSeconds { get; set; }
    public bool ClockDate { get; set; } = true;
    public bool AnalogSeconds { get; set; } = true;
    public bool AnalogDate { get; set; }
    public bool PowerHidePercent { get; set; }
    public bool PowerHideSymbol { get; set; }
    public int WaterMinutes { get; set; } = 60;
    public bool WaterNotify { get; set; } = true;
    public int TaskDefaultMinutes { get; set; } = 25;
    public bool TaskSound { get; set; } = true;
    public bool ClipboardAutoCapture { get; set; } = true;
    public int ClipboardMax { get; set; } = 30;
    public bool AutoCheckUpdates { get; set; } = true;
    public bool Welcomed { get; set; }
    public int FeatureVersion { get; set; }
    public bool OpenDockOnStartup { get; set; } = true;
    public string CardTheme { get; set; } = "Gece";
    public bool CheckEveryStartup { get; set; } = true;
    public bool AutoInstallUpdates { get; set; } = true;

    public void Normalize()
    {
        if (Mode is not ("Bot" or "Kenar")) Mode = "Bot";
        if (Edge is not ("Left" or "Right" or "Top" or "Bottom")) Edge = "Right";
        if (Align is not ("Start" or "Center" or "End")) Align = "Center";
        if (BotDirection is not ("Auto" or "Vertical" or "Horizontal")) BotDirection = "Auto";
        if (BotLooks.Shapes.All(s => s.Id != BotShape)) BotShape = "gece";
        if (string.IsNullOrWhiteSpace(BotColor) || !System.Text.RegularExpressions.Regex.IsMatch(BotColor, "^#[0-9A-Fa-f]{6}$")) BotColor = "#0B0B0E";
        Monitor ??= "";
        EdgeMargin = Math.Clamp(EdgeMargin, 0, 80);
        Scale = Math.Clamp(double.IsFinite(Scale) ? Scale : 1, 0.7, 1.5);
        CardOpacity = Math.Clamp(double.IsFinite(CardOpacity) ? CardOpacity : 0.94, 0.5, 1);
        GlassOpacity = Math.Clamp(double.IsFinite(GlassOpacity) ? GlassOpacity : 0.72, 0.40, 1);
        BotSize = Math.Clamp(double.IsFinite(BotSize) ? BotSize : 60, 40, 120);
        WaterMinutes = Math.Clamp(WaterMinutes, 1, 600);
        TaskDefaultMinutes = Math.Clamp(TaskDefaultMinutes, 1, 600);
        ClipboardMax = Math.Clamp(ClipboardMax, 5, 200);
        Widgets ??= WidgetCatalog.Defaults();
        var seen = new HashSet<string>(); var ids = new HashSet<string>(); var clean = new List<WidgetEntry>();
        foreach (var w in Widgets)
        {
            if (w == null) continue;
            var kind = WidgetCatalog.Find(w.Type ?? "");
            if (kind == null) continue;
            if (!kind.Multi && !seen.Add(kind.Type)) continue;
            if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id)) { w.Id = WidgetEntry.Create(kind.Type).Id; ids.Add(w.Id); }
            clean.Add(w);
        }
        // Migrate once; keep every existing widget ID, its data, and relative order.
        if (FeatureVersion < 1)
        {
            var extra = new[] { "personel", "drop", "ai", "kontrol" }.Where(type => !clean.Any(w => w.Type == type)).Select(WidgetEntry.Create).ToList();
            clean.InsertRange(0, extra);
            FeatureVersion = 1;
        }
        if (!new[] { "Gece", "Kış", "İlkbahar", "Sonbahar", "Fenerbahçe" }.Contains(CardTheme)) CardTheme = "Gece";
        Widgets = clean;
    }
}

public sealed class TaskItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Title { get; set; } = "";
    public int Minutes { get; set; } = 25;
}

public sealed class TaskTimerState
{
    public bool Running { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public double RemainingSeconds { get; set; }
    public double TotalSeconds { get; set; }
    public string? TaskId { get; set; }
    public double Remaining(DateTimeOffset now) => Running && EndsAt != null ? Math.Max(0, (EndsAt.Value - now).TotalSeconds) : Math.Max(0, RemainingSeconds);
}

public sealed class ClipItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Text { get; set; } = "";
    public bool Pinned { get; set; }
    public DateTimeOffset Added { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class DockData
{
    public List<TaskItem> Tasks { get; set; } = new()
    {
        new TaskItem { Title = "Günün ilk işi", Minutes = 25 },
        new TaskItem { Title = "E-postaları yanıtla", Minutes = 15 },
    };
    public TaskTimerState Timer { get; set; } = new();
    public Dictionary<string, int> Activity { get; set; } = new();
    public DateTimeOffset? LastDrank { get; set; }
    public Dictionary<string, string> Notes { get; set; } = new();
    public List<ClipItem> Clips { get; set; } = new();
    public List<string> Files { get; set; } = new();

    public void Normalize()
    {
        Tasks ??= new(); Tasks.RemoveAll(t => t == null);
        foreach (var t in Tasks) { t.Title ??= ""; t.Minutes = Math.Clamp(t.Minutes, 1, 600); if (string.IsNullOrEmpty(t.Id)) t.Id = Guid.NewGuid().ToString("N")[..10]; }
        Timer ??= new(); Activity ??= new(); Notes ??= new(); Clips ??= new(); Files ??= new();
        Clips.RemoveAll(c => c == null || string.IsNullOrEmpty(c.Text));
        Files = Files.Where(f => !string.IsNullOrWhiteSpace(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        Streak.Prune(Activity, DateTime.Today);
    }
}

internal static class TaskLogic
{
    // Keeps the timer bound to the task at the top of the list.
    public static void Sync(DockData data, int defaultMinutes)
    {
        var top = data.Tasks.FirstOrDefault();
        if (top == null)
        {
            if (data.Timer.TaskId != null || data.Timer.TotalSeconds <= 0) data.Timer = new TaskTimerState { TotalSeconds = defaultMinutes * 60, RemainingSeconds = defaultMinutes * 60 };
            return;
        }
        if (data.Timer.TaskId != top.Id) data.Timer = new TaskTimerState { TaskId = top.Id, TotalSeconds = top.Minutes * 60, RemainingSeconds = top.Minutes * 60 };
    }
    public static void Toggle(DockData data, DateTimeOffset now)
    {
        var t = data.Timer;
        if (t.Running) { t.RemainingSeconds = t.Remaining(now); t.Running = false; t.EndsAt = null; }
        else
        {
            if (t.RemainingSeconds <= 0) t.RemainingSeconds = t.TotalSeconds;
            t.Running = true; t.EndsAt = now.AddSeconds(t.RemainingSeconds);
        }
    }
    public static void Reset(DockData data)
    {
        var t = data.Timer; t.Running = false; t.EndsAt = null; t.RemainingSeconds = t.TotalSeconds;
    }
    public static bool Due(DockData data, DateTimeOffset now) => data.Timer.Running && data.Timer.Remaining(now) <= 0;
    // Finishes the current task: counts it for today, removes it, and lines up the next one.
    public static TaskItem? Complete(DockData data, DateTime today, int defaultMinutes)
    {
        var done = data.Tasks.FirstOrDefault();
        if (done != null) data.Tasks.RemoveAt(0);
        Streak.Add(data.Activity, today, 1);
        data.Timer = new TaskTimerState();
        Sync(data, defaultMinutes);
        return done;
    }
}

internal static class Streak
{
    public const int Days = 36;
    public static string Key(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static int Get(Dictionary<string, int> a, DateTime day) => a.TryGetValue(Key(day), out var v) ? v : 0;
    public static void Add(Dictionary<string, int> a, DateTime day, int delta)
    {
        int v = Math.Max(0, Get(a, day) + delta);
        if (v == 0) a.Remove(Key(day)); else a[Key(day)] = v;
    }
    public static int Level(int count) => count <= 0 ? 0 : count >= 4 ? 4 : count;
    public static int Current(Dictionary<string, int> a, DateTime today)
    {
        var day = today.Date; if (Get(a, day) == 0) day = day.AddDays(-1);
        int n = 0; while (Get(a, day) > 0) { n++; day = day.AddDays(-1); }
        return n;
    }
    public static void Prune(Dictionary<string, int> a, DateTime today)
    {
        foreach (var key in a.Keys.ToList())
            if (!DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) || d < today.Date.AddDays(-120) || a[key] <= 0) a.Remove(key);
    }
}

internal static class ClipLogic
{
    public const int MaxLength = 20000;
    public static bool Add(List<ClipItem> clips, string text, int max)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxLength) return false;
        var existing = clips.FirstOrDefault(c => c.Text == text);
        if (existing != null) { clips.Remove(existing); existing.Added = DateTimeOffset.UtcNow; clips.Insert(0, existing); return true; }
        clips.Insert(0, new ClipItem { Text = text });
        var unpinned = clips.Where(c => !c.Pinned).ToList();
        for (int i = max; i < unpinned.Count; i++) clips.Remove(unpinned[i]);
        return true;
    }
    public static IEnumerable<ClipItem> Ordered(IEnumerable<ClipItem> clips) => clips.Where(c => c.Pinned).Concat(clips.Where(c => !c.Pinned));
}

internal static class WaterLogic
{
    public static double Remaining(DateTimeOffset? last, int minutes, DateTimeOffset now)
        => last == null ? 0 : Math.Max(0, minutes * 60 - (now - last.Value).TotalSeconds);
    public static double Level(DateTimeOffset? last, int minutes, DateTimeOffset now) => Math.Clamp(Remaining(last, minutes, now) / (minutes * 60.0), 0, 1);
}

internal static class Fmt
{
    public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    public static string Duration(double seconds)
    {
        var s = (int)Math.Ceiling(Math.Max(0, seconds));
        return s >= 3600 ? $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}" : $"{s / 60:00}:{s % 60:00}";
    }
}
