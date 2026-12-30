using System;
using System.IO;
using System.Text.Json;
using System.Linq;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Centik;

internal static partial class FeatureWindows
{
    private const string PersonnelUrl = "https://gokhangeo.github.io/mersin-norm/";
    private static bool IsPersonnelPage(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
           uri.Host == "gokhangeo.github.io" && uri.IsDefaultPort && uri.UserInfo == "" &&
           uri.AbsolutePath.StartsWith("/mersin-norm/", StringComparison.Ordinal);

    internal static void Personnel(App app)
    {
        var w = Open("personel", "Çentik · Mersin Norm — Personel", 1080, 740); if (w == null) return;
        var root = new DockPanel { Margin = new(12) };
        var bar = new StackPanel();
        var search = Field(); search.ToolTip = "Ad, soyad, unvan veya birim";
        var label = UI.T("Personel ara · Mersin Norm", 20, UI.Ink, FontWeights.SemiBold);
        var status = UI.Wrap("Mersin Norm yükleniyor. Gerekirse PIN'i sayfaya girin.", 12, UI.Muted);
        var web = new WebView2();
        bool ready = false, closed = false, importing = false;
        var importTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        async void Search()
        {
            string query = search.Text.Trim();
            if (!ready || query.Length == 0 || !IsPersonnelPage(web.Source?.AbsoluteUri)) return;
            try
            {
                // Interact with the existing page search only after its own PIN gate is gone.
                // No private data is read, cached in Centik or sent to an AI provider.
                var js = "(()=>{if(document.getElementById('pinGate'))return 'pin'; const input=document.getElementById('main-global-search'); if(!input)return 'missing'; input.value="+JsonSerializer.Serialize(query)+"; input.dispatchEvent(new KeyboardEvent('keypress',{key:'Enter',bubbles:true}));return 'ok';})()";
                var result=await web.CoreWebView2.ExecuteScriptAsync(js);
                status.Text=result.Contains("pin") ? "Önce sayfanın PIN girişini tamamlayın." : result.Contains("missing") ? "Arama alanı hazır değil; sayfadaki aramayı kullanın." : "Sonuçlar Mersin Norm sayfasında.";
            }
            catch { status.Text="Arama yapılamadı. Sayfayı yenileyip tekrar deneyin."; }
        }
        async void ImportList()
        {
            if (!ready || closed || importing || !IsPersonnelPage(web.Source?.AbsoluteUri)) return;
            importing = true;
            try
            {
                // Only read an already authorized and fully loaded page. No PIN or credential is saved.
                const string script = "(()=>{if(document.getElementById('pinGate')||typeof allPersonnelMaster==='undefined'||!Array.isArray(allPersonnelMaster)||!allPersonnelMaster.length)return null;return allPersonnelMaster.map(p=>({Name:String(p.n||''),Title:String(p.t||''),Unit:String(p.gy||'Mersin KM')}));})()";
                var result = await web.CoreWebView2.ExecuteScriptAsync(script);
                if (closed || !IsPersonnelPage(web.Source?.AbsoluteUri)) return;
                var rows = JsonSerializer.Deserialize<PersonnelRow[]?>(result);
                if (rows == null || rows.Length == 0) return;
                PersonnelCache.Save(app, rows);
                app.Dock.RefreshWidgets();
                status.Text = "Personel listesi bu Windows hesabına şifreli kaydedildi. Artık Çentik kartından doğrudan arayabilirsiniz.";
                importTimer.Stop();
            }
            catch { status.Text = "Personel listesi alınamadı; sayfanın yüklenmesini bekleyin veya tekrar deneyin."; }
            finally { importing = false; }
        }
        importTimer.Tick += (_, _) => ImportList();
        bar.Children.Add(label);
        var row = new DockPanel(); var button = ActionButton("Ara", Search, true); button.Width=75; DockPanel.SetDock(button,Dock.Right); row.Children.Add(button); row.Children.Add(search); bar.Children.Add(row);
        search.KeyDown += (_, e) => { if(e.Key==Key.Enter) Search(); };
        var nav = new StackPanel{Orientation=Orientation.Horizontal};
        nav.Children.Add(ActionButton("Yenile",()=>{ if(ready) { importTimer.Start(); web.Reload(); } }));
        nav.Children.Add(ActionButton("Listeyi Çentik'e al",ImportList,true));
        nav.Children.Add(ActionButton("Tarayıcıda aç",()=>Browse(PersonnelUrl)));
        bar.Children.Add(nav);bar.Children.Add(status);
        DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);root.Children.Add(web);w.Content=root;
        w.Closed += (_,_)=>{closed=true;importTimer.Stop();web.Dispose();};
        w.Loaded += async (_,_) =>
        {
            try
            {
                var profile=Path.Combine(app.Store.DirectoryPath,"personel-webview");
                var env=await CoreWebView2Environment.CreateAsync(userDataFolder:profile);
                if(closed)return;
                await web.EnsureCoreWebView2Async(env); if(closed)return;
                var core=web.CoreWebView2;
                core.Settings.IsPasswordAutosaveEnabled=false;
                core.Settings.IsGeneralAutofillEnabled=false;
                core.Settings.AreDevToolsEnabled=false;
                core.NavigationStarting+=(_,e)=>{if(!IsPersonnelPage(e.Uri))e.Cancel=true;};
                core.NewWindowRequested+=(_,e)=>e.Handled=true;
                core.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
                core.NavigationCompleted+=(_,e)=>{ready=e.IsSuccess;status.Text=ready?"PIN gerekiyorsa bir kez giriş yapın; liste otomatik olarak Çentik'e aktarılır.":"Sayfa yüklenemedi; Yenile veya Tarayıcıda aç düğmesini kullanın.";if(ready)importTimer.Start();};
                web.Source=new Uri(PersonnelUrl);
            }
            catch { if(!closed)status.Text="WebView2 başlatılamadı. Tarayıcıda aç seçeneğini kullanın."; }
        };
        w.Show();w.Activate();
    }
}
