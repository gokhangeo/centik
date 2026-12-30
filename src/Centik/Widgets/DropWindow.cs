using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using QRCoder;

namespace Centik;

internal static partial class FeatureWindows
{
    internal static void Drop(App app)
    {
        var w=Open("drop","Çentik Drop · Telefon ↔ PC",470,710);if(w==null)return;
        var p=Panel();w.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        p.Children.Add(UI.T("Çentik Drop",24,UI.Ink,FontWeights.SemiBold));
        p.Children.Add(UI.Wrap("Telefon ve bilgisayar aynı güvenilir Wi-Fi ağında olmalı. Bağlantı yerel HTTP'dir; şifreli değildir. Hassas bilgiler için kullanmayın.",12,UI.Muted));
        var ips = DropSession.LocalNetworks();
        var ip = new ComboBox{ItemsSource=ips,DisplayMemberPath="Label",SelectedIndex=ips.Length>0?0:-1,Margin=new(0,8,0,5)};
        p.Children.Add(UI.T("Yerel ağ adresi",12,UI.Muted));p.Children.Add(ip);
        var status=UI.Wrap("Oturum kapalı. Başlatınca 10 dakika geçerli QR oluşur.",12,UI.Muted);
        var qr=new Image{Width=190,Height=190,HorizontalAlignment=HorizontalAlignment.Center,Visibility=Visibility.Collapsed};
        var link=Field();link.IsReadOnly=true;
        var outgoing=Field();outgoing.AcceptsReturn=true;outgoing.Height=60;
        var incoming=Field();incoming.IsReadOnly=true;incoming.AcceptsReturn=true;incoming.Height=60;
        DropSession? session=null;bool closed=false,busy=false;
        async Task Stop()
        { var old=session;session=null;if(old!=null)await old.DisposeAsync();if(!closed){qr.Visibility=Visibility.Collapsed;link.Text="";status.Text="Oturum kapalı.";}}
        var start=ActionButton("QR oturumunu başlat",async ()=>
        {
            if(busy)return;
            if(ip.SelectedItem is not DropSession.NetworkChoice network){status.Text="Yerel Wi-Fi veya Ethernet bağlantısı bulunamadı.";return;}
            var address=network.Address;busy=true;
            try
            {
                await Stop();if(closed)return;
                var next=new DropSession(address,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","Centik Drop"),
                    message=>w.Dispatcher.BeginInvoke(new Action(()=>{if(!closed)status.Text=message;})),
                    text=>w.Dispatcher.BeginInvoke(new Action(()=>{if(!closed)incoming.Text=text;})));
                session=next;try{await next.Start();}catch{await next.DisposeAsync();session=null;throw;}
                if(closed || session!=next){await next.DisposeAsync();return;}
                link.Text=next.Url;
                using var generator=new QRCodeGenerator();using var code=generator.CreateQrCode(next.Url,QRCodeGenerator.ECCLevel.M);
                using var png=new PngByteQRCode(code);using var ms=new MemoryStream(png.GetGraphic(5));
                var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=ms;image.EndInit();image.Freeze();qr.Source=image;qr.Visibility=Visibility.Visible;
                status.Text="QR hazır. Telefon aynı Wi-Fi'de olmalı. Safari'de bağlantı http:// olarak açılmalıdır.";
                // Verify that the generated URL actually responds on the selected interface.
                using var client=new HttpClient(new HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(4)};
                try{using var check=await client.GetAsync(next.Url);if(!check.IsSuccessStatusCode)status.Text="Yerel sayfa yanıt vermedi ("+(int)check.StatusCode+"). Ağ adresini değiştirip tekrar başlatın.";}
                catch{if(!closed)status.Text="Bilgisayar da bağlantıya ulaşamadı. Doğru Wi-Fi adresini seçip oturumu yeniden başlatın.";}
            }
            catch(Exception ex){if(!closed)status.Text="Yerel sunucu başlatılamadı: "+ex.Message;}
            finally{busy=false;}
        },true);
        p.Children.Add(start);p.Children.Add(qr);p.Children.Add(link);
        p.Children.Add(ActionButton("Bağlantıyı kopyala",()=>{if(session!=null)app.CopyText(session.Url);}));
        p.Children.Add(ActionButton("Bilgisayarda bağlantıyı dene",()=>{if(session!=null)Browse(session.Url);}));
        p.Children.Add(UI.Wrap("Telefon açmıyorsa: iki cihazın aynı Wi-Fi'de olduğunu doğrulayın. Windows Güvenlik Duvarı'nda Çentik'e yalnızca özel ağda izin verin; misafir Wi-Fi, VPN ve istemci yalıtımı bağlantıyı engelleyebilir. Farklı ağ adresi seçip yeni QR oluşturabilirsiniz.",12,UI.Muted));
        p.Children.Add(status);p.Children.Add(UI.T("Telefona gönderilecek metin",12,UI.Accent));p.Children.Add(outgoing);
        p.Children.Add(ActionButton("Panodan metin al",()=>{if(Clipboard.ContainsText())outgoing.Text=Clipboard.GetText();}));
        p.Children.Add(ActionButton("Metni paylaş",()=>{if(session==null)return;session.SendText(outgoing.Text);status.Text="Metin telefon sayfasında hazır.";}));
        p.Children.Add(ActionButton("Dosya seç ve paylaş",()=>
        {
            if(session==null){status.Text="Önce QR oturumunu başlatın.";return;}
            var dialog=new Microsoft.Win32.OpenFileDialog{Multiselect=false};if(dialog.ShowDialog(w)!=true)return;
            try{session.ShareFile(dialog.FileName);status.Text="Dosya telefon sayfasında hazır: "+Path.GetFileName(dialog.FileName);}
            catch(Exception ex){status.Text=ex.Message;}
        }));
        p.Children.Add(UI.T("Telefondan gelen metin",12,UI.Accent));p.Children.Add(incoming);
        p.Children.Add(ActionButton("Gelen metni kopyala",()=>{if(incoming.Text.Length>0)app.CopyText(incoming.Text);}));
        p.Children.Add(ActionButton("Gelen dosyaları aç",()=>{var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","Centik Drop");Directory.CreateDirectory(folder);Browse(folder);}));
        p.Children.Add(ActionButton("Oturumu kapat",async()=>await Stop()));
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=async(_,_)=>{if(session?.Expired==true && !busy)await Stop();};
        w.Closed+=async(_,_)=>{closed=true;timer.Stop();await Stop();};timer.Start();w.Show();w.Activate();
    }
}

internal sealed class DropSession : IAsyncDisposable
{
    internal const int MaxBytes=32*1024*1024;
    internal sealed record NetworkChoice(IPAddress Address,string Label,int Priority);
    internal static NetworkChoice[] LocalNetworks()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback && n.NetworkInterfaceType!=NetworkInterfaceType.Tunnel)
            .SelectMany(n=>{
                var props=n.GetIPProperties();
                bool gateway=props.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                bool wifi=n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211;
                bool virtualNetwork=(n.Name+" "+n.Description).Contains("virtual",StringComparison.OrdinalIgnoreCase) || (n.Name+" "+n.Description).Contains("VPN",StringComparison.OrdinalIgnoreCase);
                int priority=(gateway?100:0)+(wifi?30:0)-(virtualNetwork?100:0);
                return props.UnicastAddresses.Select(a=>a.Address).Where(PrivateAddress).Select(a=>new NetworkChoice(a,$"{n.Name} · {a}",priority));
            }).OrderByDescending(n=>n.Priority).GroupBy(n=>n.Address).Select(g=>g.First()).ToArray();
    }
    private readonly IPAddress address;
    private readonly string folder;
    private readonly Action<string> notice,receive;
    private readonly string token=Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
    private readonly DateTimeOffset expires=DateTimeOffset.UtcNow.AddMinutes(10);
    private readonly object gate=new();
    private WebApplication? server;
    private string sharedText="",sharedName="";
    private byte[]? sharedFile;
    private int disposed, incomingCount;
    private long incomingBytes;
    internal string Url{get;private set;}="";
    internal bool Expired=>DateTimeOffset.UtcNow>=expires;
    internal DropSession(IPAddress address,string folder,Action<string> notice,Action<string> receive)
    {this.address=address;this.folder=folder;this.notice=notice;this.receive=receive;}
    internal static bool PrivateAddress(IPAddress a)
    {
        if(a.AddressFamily!=AddressFamily.InterNetwork)return false;var b=a.GetAddressBytes();
        return b[0]==10 || (b[0]==172 && b[1]>=16 && b[1]<=31) || (b[0]==192 && b[1]==168);
    }
    internal async Task Start()
    {
        if(!PrivateAddress(address))throw new InvalidOperationException("Yalnızca yerel ağ kullanılabilir.");
        var builder=WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(o=>{o.Listen(address,0);o.Limits.MaxRequestBodySize=MaxBytes;o.Limits.MaxConcurrentConnections=6;o.Limits.RequestHeadersTimeout=TimeSpan.FromSeconds(12);});
        var app=builder.Build();server=app;
        app.Use(async(ctx,next)=>
        {
            ctx.Response.Headers["Cache-Control"]="no-store";
            ctx.Response.Headers["Referrer-Policy"]="no-referrer";
            ctx.Response.Headers["X-Content-Type-Options"]="nosniff";
            ctx.Response.Headers["Content-Security-Policy"]="default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";
            if(Expired || !ctx.Request.Path.StartsWithSegments("/"+token) || ctx.Connection.RemoteIpAddress is not IPAddress remote || !PrivateAddress(remote)){ctx.Response.StatusCode=404;return;}
            // Reject cross-origin requests; the random URL is the short-lived capability.
            if(ctx.Request.Headers.TryGetValue("Origin",out var origin) && origin.ToString()!="http://"+ctx.Request.Host){ctx.Response.StatusCode=403;return;}
            await next(ctx);
        });
        string prefix="/"+token;
        app.MapGet(prefix+"/",(HttpContext ctx)=>{if(ctx.Connection.RemoteIpAddress is IPAddress remote && !remote.Equals(address))notice("Telefon bağlantısı kuruldu.");return Results.Content(Page,"text/html; charset=utf-8");});
        app.MapGet(prefix+"/state",()=>{lock(gate)return Results.Json(new{text=sharedText,file=sharedName});});
        app.MapGet(prefix+"/file",()=>{lock(gate)return sharedFile==null?Results.NotFound():Results.File(sharedFile,"application/octet-stream",sharedName);});
        app.MapPost(prefix+"/text",async(HttpRequest request)=>
        {
            if(request.ContentLength is null or <0 or >65536)return Results.BadRequest("Metin çok uzun.");
            using var reader=new StreamReader(request.Body,Encoding.UTF8);var text=await reader.ReadToEndAsync(request.HttpContext.RequestAborted);
            if(text.Length>20000)return Results.BadRequest("Metin çok uzun.");receive(text);notice("Telefondan metin geldi.");return Results.Ok();
        });
        app.MapPost(prefix+"/upload",async(HttpRequest request)=>
        {
            if(request.ContentLength is null or <=0 or >MaxBytes)return Results.BadRequest("Dosya en fazla 32 MB olabilir.");
            string name=CleanName(request.Query["name"].ToString());if(name.Length==0)return Results.BadRequest("Geçersiz dosya adı.");
            lock(gate)
            {
                if(incomingCount>=16 || incomingBytes+request.ContentLength.Value>128L*1024*1024)return Results.BadRequest("Oturum yükleme sınırı doldu.");
                incomingCount++;incomingBytes+=request.ContentLength.Value;
            }
            Directory.CreateDirectory(folder);
            var target=Path.Combine(folder,Guid.NewGuid().ToString("N")[..8]+"-"+name);
            try{using(var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true)){await request.Body.CopyToAsync(output,request.HttpContext.RequestAborted);if(output.Length!=request.ContentLength)throw new IOException("Incomplete");}}
            catch{lock(gate){incomingCount--;incomingBytes-=request.ContentLength.Value;}try{File.Delete(target);}catch{}return Results.BadRequest("Dosya aktarımı tamamlanmadı.");}
            notice("Dosya alındı: "+Path.GetFileName(target));return Results.Ok();
        });
        await app.StartAsync();var bound=new Uri(app.Urls.Single());Url=$"http://{address}:{bound.Port}{prefix}/";
    }
    internal static string CleanName(string name)
    {
        name=Path.GetFileName(name.Replace('\\','/')).Trim().TrimEnd('.');
        var invalid=Path.GetInvalidFileNameChars();name=new string(name.Where(c=>!invalid.Contains(c)&&!char.IsControl(c)).ToArray());
        return name.Length>120?name[..120]:name;
    }
    internal void SendText(string text){lock(gate)sharedText=text.Length>20000?text[..20000]:text;}
    internal void ShareFile(string path)
    {
        using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(input.Length<=0||input.Length>MaxBytes)throw new IOException("Dosya en fazla 32 MB olabilir.");
        var data=new byte[(int)input.Length];input.ReadExactly(data);lock(gate){sharedName=CleanName(Path.GetFileName(path));sharedFile=data;}
    }
    public async ValueTask DisposeAsync()
    {
        if(Interlocked.Exchange(ref disposed,1)!=0)return;
        lock(gate){sharedFile=null;sharedName=sharedText="";}
        if(server!=null){try{using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(2));await server.StopAsync(timeout.Token);}catch{}await server.DisposeAsync();}
    }
    private const string Page="""
<!doctype html><html lang="tr"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Çentik Drop</title><style>body{font:16px system-ui;background:#141312;color:#f4f1ea;margin:auto;padding:22px;max-width:520px}section{background:#292623;border:1px solid #44403c;border-radius:20px;padding:16px;margin:12px 0}h1{font-size:28px}textarea,input,button,a{font:inherit;box-sizing:border-box}textarea{width:100%;background:#151412;color:white;border:1px solid #555;border-radius:10px;padding:10px}button,a{background:#f5b14c;color:#171512;border:none;padding:12px;border-radius:12px;display:inline-block;margin:6px 0;text-decoration:none;font-weight:600}pre{white-space:pre-wrap;overflow-wrap:anywhere}small{color:#bbb}[hidden]{display:none!important}input{max-width:100%}</style>
<h1>Çentik Drop</h1><small>Aynı ağ üzerinden geçici bağlantı.</small>
<section><strong>PC'den gelenler</strong><pre id="received">Henüz paylaşım yok.</pre><a id="download" hidden href="file">Dosyayı indir</a><button onclick="refresh()">Yenile</button></section>
<section><strong>PC'ye metin gönder</strong><textarea id="text" rows="4" maxlength="20000"></textarea><button onclick="sendText()">Gönder</button></section>
<section><strong>PC'ye dosya gönder</strong><input id="file" type="file"><button onclick="upload()">Dosyayı aktar</button><small>En fazla 32 MB.</small></section><p id="status" role="status"></p>
<script>
const $=id=>document.getElementById(id);async function refresh(){try{let r=await fetch('state');if(!r.ok)throw 0;let d=await r.json();$('received').textContent=d.text||'Henüz metin yok.';$('download').hidden=!d.file;$('download').textContent=d.file?'İndir: '+d.file:'Dosyayı indir';}catch{$('status').textContent='Oturum kapalı veya bağlantı yok.'}}
async function sendText(){try{let r=await fetch('text',{method:'POST',headers:{'Content-Type':'text/plain;charset=UTF-8'},body:$('text').value});$('status').textContent=r.ok?'Metin gönderildi.':'Gönderilemedi.'}catch{$('status').textContent='Bağlantı yok.'}}
async function upload(){let f=$('file').files[0];if(!f||f.size>33554432){$('status').textContent='En fazla 32 MB dosya seçin.';return;}try{$('status').textContent='Aktarılıyor…';let r=await fetch('upload?name='+encodeURIComponent(f.name),{method:'POST',headers:{'Content-Type':'application/octet-stream'},body:f});$('status').textContent=r.ok?'Dosya gönderildi.':'Aktarılamadı.'}catch{$('status').textContent='Bağlantı yok.'}}
refresh();setInterval(refresh,3000);
</script></html>
""";
}
