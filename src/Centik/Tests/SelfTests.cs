using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Centik;

// Logic checks run by CI: Centik.exe --self-test --report <file>
internal static class SelfTests
{
    public static void Run(string[] args)
    {
        var log = new StringBuilder(); int failed = 0;
        void Check(string name, bool ok) { log.AppendLine((ok ? "GEÇTİ  " : "KALDI  ") + name); if (!ok) failed++; }
        void Safe(string name, Action body) { try { body(); } catch (Exception ex) { Check(name + " (istisna: " + ex.Message + ")", false); } }

        Safe("Ayarlar", () =>
        {
            var s = new DockSettings { Edge = "x", Scale = 9, Widgets = new() { WidgetEntry.Create("pil"), WidgetEntry.Create("pil"), new WidgetEntry { Type = "yok", Id = "a" }, WidgetEntry.Create("not"), WidgetEntry.Create("not") } };
            s.Normalize();
            Check("Bilinmeyen kenar sağa döner", s.Edge == "Right");
            Check("Ölçek sınırlanır", s.Scale == 1.5);
            Check("Tek örnekli widget yinelenmez, notlar çoğalabilir", s.Widgets.Count(w => w.Type == "pil") == 1 && s.Widgets.Count(w => w.Type == "not") == 2 && s.Widgets.All(w => w.Type != "yok"));
            Check("Varsayılan dokta kısayol dosyaları var", WidgetCatalog.Defaults().Any(w => w.Type == "dosyalar"));
            var old = new DockSettings { Widgets = new() { new WidgetEntry { Type = "not", Id = "korunan-not" }, new WidgetEntry { Type = "pano", Id = "korunan-pano" } } };
            old.Normalize();
            Check("Yeni kartlar eklenir, eski kimlikler korunur", old.Widgets.Take(4).Select(w => w.Type).SequenceEqual(new[]{"personel","drop","ai","kontrol"}) && old.Widgets.Any(w=>w.Id=="korunan-not") && old.Widgets.Any(w=>w.Id=="korunan-pano"));
            old.Widgets.RemoveAll(w=>w.Type=="ai"); old.Normalize();
            Check("Kullanıcının kaldırdığı yeni kart yeniden eklenmez", !old.Widgets.Any(w=>w.Type=="ai"));
            var legacy = System.Text.Json.JsonSerializer.Deserialize<DockSettings>("{\"BotSize\":68,\"BotX\":123}")!;
            legacy.Normalize();
            Check("Cam tasarım varsayılan, pencere önü isteğe bağlı, bot ayarları korunur", legacy.GlassRail && !legacy.KeepAboveWindows && legacy.CollapseOnLeave && legacy.BotSize == 68 && legacy.BotX == 123);
            legacy.GlassOpacity = 0; legacy.Normalize();
            Check("Cam opaklığı okunabilir aralıkta", legacy.GlassOpacity == .40);
            Check("Varsayılan bot gece küresi", new DockSettings().BotShape == "gece" && BotLooks.Shapes.Length >= 4);
            Check("Eklenebilir listesi kullanılanları gizler", !WidgetCatalog.Addable(new[] { WidgetEntry.Create("pil") }).Any(k => k.Type == "pil") && WidgetCatalog.Addable(new[] { WidgetEntry.Create("not") }).Any(k => k.Type == "not"));
        });
        Safe("Görevler", () =>
        {
            var d = new DockData(); var now = DateTimeOffset.UtcNow; var today = new DateTime(2026, 10, 26);
            d.Tasks = new() { new TaskItem { Title = "A", Minutes = 1 }, new TaskItem { Title = "B", Minutes = 2 } };
            TaskLogic.Sync(d, 25);
            Check("Zamanlayıcı ilk göreve bağlanır", d.Timer.TotalSeconds == 60 && d.Timer.TaskId == d.Tasks[0].Id);
            TaskLogic.Toggle(d, now);
            Check("Başlatınca sayar", d.Timer.Running && Math.Abs(d.Timer.Remaining(now.AddSeconds(10)) - 50) < .01);
            Check("Süre dolunca bitmiş sayılır", TaskLogic.Due(d, now.AddSeconds(61)));
            var done = TaskLogic.Complete(d, today, 25);
            Check("Tamamlanan görev çıkar, sıradaki yukarı gelir", done?.Title == "A" && d.Tasks.Count == 1 && d.Timer.TotalSeconds == 120 && !d.Timer.Running);
            Check("Tamamlanan iş bugüne yazılır", Streak.Get(d.Activity, today) == 1);
            TaskLogic.Toggle(d, now); TaskLogic.Toggle(d, now.AddSeconds(30));
            Check("Duraklatınca kalan süre korunur", !d.Timer.Running && Math.Abs(d.Timer.RemainingSeconds - 90) < .01);
        });
        Safe("Seri", () =>
        {
            var a = new Dictionary<string, int>(); var t = new DateTime(2026, 10, 26);
            Streak.Add(a, t, 2); Streak.Add(a, t.AddDays(-1), 1); Streak.Add(a, t.AddDays(-3), 5);
            Check("Seri bugünden geriye sayılır", Streak.Current(a, t) == 2);
            Check("Bugün boşsa dünden sayılır", Streak.Current(a, t.AddDays(1)) == 2);
            Check("Parlaklık 4'te tavan yapar", Streak.Level(5) == 4 && Streak.Level(0) == 0);
            Streak.Add(a, t, -5); Check("Sıfıra inen gün silinir", !a.ContainsKey(Streak.Key(t)));
        });
        Safe("Pano", () =>
        {
            var c = new List<ClipItem>();
            ClipLogic.Add(c, "bir", 2); ClipLogic.Add(c, "iki", 2); c[0].Pinned = true; ClipLogic.Add(c, "üç", 2); ClipLogic.Add(c, "dört", 2);
            Check("Sabitlenenler silinmez, sınır sabitlenmemişlere uygulanır", c.Any(x => x.Text == "iki" && x.Pinned) && c.Count(x => !x.Pinned) == 2);
            ClipLogic.Add(c, "üç", 2); Check("Aynı metin başa taşınır", c[0].Text == "üç" && c.Count(x => x.Text == "üç") == 1);
            Check("Boş metin eklenmez", !ClipLogic.Add(c, "   ", 2));
        });
        Safe("Su", () =>
        {
            var now = DateTimeOffset.UtcNow;
            Check("Bardak zamanla boşalır", Math.Abs(WaterLogic.Level(now.AddMinutes(-30), 60, now) - .5) < .001 && WaterLogic.Level(now.AddMinutes(-90), 60, now) == 0);
            Check("Süre biçimi", Fmt.Duration(125) == "02:05" && Fmt.Duration(3725) == "1:02:05");
        });
        Safe("Personel arama", () =>
        {
            var rows = new[] { new PersonnelRow("Işık Çelik", "Mühendis", "Mersin"), new PersonnelRow("Örnek Kişi", "Tekniker", "Tarsus") };
            Check("Boş arama bütün listeyi gösterir", PersonnelCache.Search(rows, "").Length == 2);
            Check("Türkçe harf, isim ve birim araması", PersonnelCache.Search(rows, "isik mersin").Single().Name == "Işık Çelik");
            Check("Unvana göre filtre", PersonnelCache.Search(rows, "muhendis").Length == 1);
        });
        Safe("Drop", () =>
        {
            Check("Yalnız Bulutsuz sayfası açılır", DropFiles.IsHubPage("https://gokhangeo.github.io/hub/") && DropFiles.IsHubPage("https://gokhangeo.github.io/hub/#oda") && !DropFiles.IsHubPage("https://gokhangeo.github.io/mersin-norm/") && !DropFiles.IsHubPage("http://gokhangeo.github.io/hub/") && !DropFiles.IsHubPage("https://evil.example/hub/"));
            Check("İndirme blob'u yalnız Bulutsuz kaynaklı", DropFiles.IsHubBlob("blob:https://gokhangeo.github.io/1234") && !DropFiles.IsHubBlob("blob:https://evil.example/1234"));
            Check("Dosya yolu temizlenir", DropFiles.CleanName("../rapor.pdf") == "rapor.pdf" && DropFiles.CleanName("") == "dosya");
            var dir = Path.Combine(Path.GetTempPath(), "centik-drop-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
            try { File.WriteAllText(Path.Combine(dir, "a.txt"), "x"); Check("Aynı adlı dosya üzerine yazılmaz", Path.GetFileName(DropFiles.UniquePath(dir, "a.txt")) == "a (2).txt"); }
            finally { try { Directory.Delete(dir, true); } catch { } }
        });
        Safe("Güncelleme", () =>
        {
            string json = """[{"tag_name":"centik-v99.0.1","draft":false,"prerelease":false,"html_url":"https://github.com/gokhangeo/centik/releases/tag/centik-v99.0.1","assets":[{"name":"Centik-win-x64-Setup.exe","size":1000,"browser_download_url":"https://github.com/gokhangeo/centik/releases/download/centik-v99.0.1/Centik-win-x64-Setup.exe"},{"name":"SHA256SUMS","size":10,"browser_download_url":"https://github.com/gokhangeo/centik/releases/download/centik-v99.0.1/SHA256SUMS"}]},{"tag_name":"winkeeper-v0.4.1","draft":false,"prerelease":false}]""";
            var r = OfficialUpdates.Parse(json, new Version(3, 0, 1));
            Check("Yalnızca centik-v sürümleri okunur", r?.Version == new Version(99, 0, 1));
            Check("Sağlama toplamı ayrıştırılır", OfficialUpdates.Checksum(new string('a', 64) + "  Centik-win-x64-Setup.exe\n" + new string('b', 64) + "  Centik-win-x64-Portable.zip") == new string('A', 64));
        });

        log.AppendLine(failed == 0 ? "Tüm denetimler geçti." : failed + " denetim kaldı.");
        int reportIndex = Array.IndexOf(args, "--report");
        string report = reportIndex >= 0 && reportIndex + 1 < args.Length ? args[reportIndex + 1] : Path.Combine(Path.GetTempPath(), "centik-self-test.txt");
        try { File.WriteAllText(report, log.ToString(), Encoding.UTF8); } catch { }
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
