using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace Centik;

internal static partial class FeatureWindows
{
    internal static void AI(App app)
    {
        var w=Open("ai","Çentik AI",590,720);if(w==null)return;
        var p=Panel(); var root=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};w.Content=root;
        p.Children.Add(UI.T("Çentik AI",24,UI.Ink,FontWeights.SemiBold));
        p.Children.Add(UI.Wrap("Ollama ile cihazınızda yerel yanıt alın. Bulut asistanları için tarayıcı açılır; metin ve görüntüyü yalnızca siz gönderirsiniz.",12,UI.Muted));
        var model=new ComboBox{IsEditable=true,Text="qwen2.5:3b",Margin=new(0,6,0,5)};
        p.Children.Add(UI.T("Yerel Ollama modeli",12,UI.Accent));p.Children.Add(model);
        var status=UI.Wrap("Ollama çalışıyorsa ücretsiz yerel model kullanabilirsiniz.",12,UI.Muted);
        var input=Field();input.AcceptsReturn=true;input.TextWrapping=TextWrapping.Wrap;input.Height=110;
        var output=Field();output.IsReadOnly=true;output.AcceptsReturn=true;output.TextWrapping=TextWrapping.Wrap;output.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;output.Height=230;
        byte[]? image=null;CancellationTokenSource? request=null;
        var imageStatus=UI.T("Görsel eklenmedi",12,UI.Muted);
        p.Children.Add(ActionButton("Kurulu modelleri yenile",async()=>
        {
            try
            {
                using var http=LocalAi.Client();using var r=await http.GetAsync("api/tags");r.EnsureSuccessStatusCode();
                using var json=JsonDocument.Parse(await r.Content.ReadAsStringAsync());var names=json.RootElement.GetProperty("models").EnumerateArray().Select(m=>m.GetProperty("name").GetString()!).ToArray();
                model.ItemsSource=names;if(names.Length>0&&!names.Contains(model.Text))model.SelectedIndex=0;
                status.Text=names.Length==0?"Model bulunamadı. Ollama üzerinden küçük bir model indirin.":names.Length+" model bulundu.";
            }
            catch{status.Text="Ollama bağlantısı kurulamadı. Ollama'yı başlatıp yeniden deneyin.";}
        }));
        p.Children.Add(UI.T("Sorunuz",12,UI.Accent));p.Children.Add(input);
        p.Children.Add(ActionButton("Ekran kırpma aracını aç (Win+Shift+S)",()=>Browse("ms-screenclip:")));
        p.Children.Add(ActionButton("Panodaki görseli ekle",()=>
        {
            try
            {
                var source=Clipboard.GetImage();if(source==null){imageStatus.Text="Panoda görüntü bulunamadı.";return;}
                if(source.PixelWidth>6000||source.PixelHeight>6000){imageStatus.Text="Görsel çok büyük.";return;}
                var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(source));using var ms=new MemoryStream();enc.Save(ms);
                if(ms.Length>8*1024*1024){imageStatus.Text="8 MB'den küçük bir görüntü seçin.";return;}
                image=ms.ToArray();imageStatus.Text=$"Görsel hazır: {source.PixelWidth} × {source.PixelHeight}";
            }
            catch{imageStatus.Text="Panodaki görüntü okunamadı.";}
        }));
        p.Children.Add(imageStatus);p.Children.Add(ActionButton("Görseli kaldır",()=>{image=null;imageStatus.Text="Görsel eklenmedi";}));
        var ask=ActionButton("Yerel yapay zekâya sor",async()=>
        {
            if(request!=null||string.IsNullOrWhiteSpace(input.Text)||string.IsNullOrWhiteSpace(model.Text))return;
            using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(5));request=cts;status.Text="Yerel model yanıt hazırlıyor…";output.Clear();
            try{output.Text=await LocalAi.Ask(model.Text.Trim(),input.Text,image,cts.Token);status.Text="Yanıt tamamlandı.";}
            catch(OperationCanceledException){status.Text="İstek iptal edildi veya zaman aşımına uğradı.";}
            catch(Exception ex){status.Text="Yerel model yanıt veremedi. Model adını ve Ollama'yı kontrol edin. "+ex.Message;}
            finally{request=null;}
        },true);
        p.Children.Add(ask);p.Children.Add(ActionButton("Yanıtı durdur",()=>request?.Cancel()));p.Children.Add(status);
        p.Children.Add(output);p.Children.Add(ActionButton("Yanıtı kopyala",()=>{if(output.Text.Length>0)app.CopyText(output.Text);}));
        p.Children.Add(UI.T("Web asistanları",13,UI.Accent));
        p.Children.Add(UI.Wrap("Metni kopyalayıp seçtiğiniz servise kendiniz yapıştırın. Görseli eklemek için tarayıcıdaki yükleme aracını kullanın. Servis tarifeleri uygulanabilir.",12,UI.Muted));
        p.Children.Add(ActionButton("Soruyu kopyala",()=>{if(input.Text.Length>0)app.CopyText(input.Text);}));
        foreach(var provider in new[]{("ChatGPT","https://chatgpt.com/"),("Gemini","https://gemini.google.com/"),("Claude","https://claude.ai/"),("DeepSeek","https://chat.deepseek.com/"),("Mistral","https://chat.mistral.ai/")})
            p.Children.Add(ActionButton(provider.Item1+" aç",()=>Browse(provider.Item2)));
        p.Children.Add(ActionButton("Ollama kurulumu",()=>Browse("https://ollama.com/download/windows")));
        w.Closed+=(_,_)=>{request?.Cancel();image=null;};w.Show();w.Activate();
    }
}

internal static class LocalAi
{
    internal static HttpClient Client()
    {
        // Only loopback: do not send prompts to a configurable remote server or follow redirects.
        var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false});
        http.BaseAddress=new Uri("http://127.0.0.1:11434/");http.Timeout=TimeSpan.FromMinutes(5);return http;
    }
    internal static async Task<string> Ask(string model,string prompt,byte[]? image,CancellationToken token)
    {
        if(prompt.Length>24000)throw new InvalidOperationException("Soru çok uzun.");
        using var http=Client();var payload=new Dictionary<string,object>{["model"]=model,["prompt"]=prompt,["stream"]=false};
        if(image!=null)payload["images"]=new[]{Convert.ToBase64String(image)};
        using var response=await http.PostAsJsonAsync("api/generate",payload,token);
        response.EnsureSuccessStatusCode();
        using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        return doc.RootElement.GetProperty("response").GetString()??"";
    }
}
