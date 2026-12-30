<h1 align="center">Çentik</h1>
<p align="center">Ekranında yaşayan küçük bir bot ve ondan açılan yan dok.<br>Görevler, saat, pil, su, notlar, pano ve dosyaların, hep bir tık uzakta.</p>
<p align="center">
  <a href="https://github.com/gokhangeo/centik/releases/latest"><b>İndir</b></a> ·
  <a href="docs/guide.md">Kullanım kılavuzu</a> ·
  <a href="https://github.com/gokhangeo/centik/issues">Hata bildir</a>
</p>
<p align="center">
  <img src="https://img.shields.io/badge/Windows_11-x64-34465c?style=flat-square" alt="Windows 11 x64">
  <a href="LICENSE"><img src="https://img.shields.io/badge/lisans-MIT-34465c?style=flat-square" alt="MIT lisansı"></a>
  <a href="https://github.com/gokhangeo/centik/actions/workflows/centik.yml"><img src="https://github.com/gokhangeo/centik/actions/workflows/centik.yml/badge.svg" alt="Derleme durumu"></a>
</p>

Çentik, [Sydedock](https://sydedock.com/) tarzında, sıcak ve sade koyu kartlardan oluşan bir yan dok. Dok kapalıyken ekranda
yalnızca bot durur; bota tıklayınca dok bottan akıcı bir animasyonla açılır, dışarı tıklayınca yeniden bota dönüşür.

## Bot

- **Varsayılan görünüm “Gece”:** parlak, koyu bir küre; yumuşak parlayan kenar ve iki parlak göz.
- **Fareyi takip eder:** gözler imleci izler, göz kırpar, nefes alır gibi süzülür; üzerine gelince ya da dok açıkken mutlu görünür, tıklayınca hafifçe parlar.
- **Şekil ve renk:** Gece, Klasik, Damla, Kare robot, Kedi, Hayalet; dokuz renk. Bota sağ tıkla ya da Ayarlar → Bot.
- **Her yere taşınır:** botu sürükleyip istediğin ekranın istediğin yerine bırak; yeri hatırlanır. Dok, botun bulunduğu yere göre sağa, sola, aşağı ya da yukarı açılır ve ekrandan taşmaz.

## Widget'lar

| Widget | Ne yapar |
|---|---|
| **Görev geri sayımı** | En üstteki görev kartta. Şimşeğe bas, halka zaman geçtikçe boşalır (ör. 25:00). Sıfırda görev biter, sıradaki yukarı çıkar. Liste düzenlenebilir. |
| **Dijital saat** | Büyük rakamlar; saniye ve tarih isteğe bağlı. |
| **Analog saat** | Kadranlı saat; saniye ibresi ve tarih isteğe bağlı. |
| **Pil ve bağlantı** | Şarj ve çevrimiçi durumu tek çerçevede; çerçevenin kendisi pil, şarjda mavi. Yüzde ve simge gizlenince halkaya dönüşür. Pilsiz masaüstlerinde yalnızca bağlantı. |
| **Altı hafta** | 36 nokta; iş bitirdiğin her gün bir nokta yanar, ne kadar çok iş o kadar parlak. Seri sayacı. |
| **Su bardağı** | Bardak zamanla boşalır, “İçtim”e basınca dolar; su dökülür, çalkalanır, durulur. Boş kalınca kart parlar. |
| **Yapışkan not** | Tıkla, yaz, dışarı tıkla; kendiliğinden kaydedilir. Birden fazla not eklenebilir. |
| **Pano** | Kopyaladığın metinler otomatik eklenir (açılıp kapatılabilir). Sık kullandığın istemleri sabitle, tek tıkla yeniden kopyala. |
| **Kısayol dosyaları** | Dosya ve klasörleri karta sürükle (kopya değil, kısayol olarak saklanır). Tıkla: panoya kopyala, Ctrl+V ile yapıştır. Çift tıkla: aç. Dışarı sürükle: Gezgin'e ya da başka uygulamaya bırak. Sağ tık: Konumu aç / Kaldır. Bulunamayanlar soluk görünür. |

**Dok senin:** yalnızca kullandığın widget'lar, senin sıranla. Kartları dokun içinde sürükleyerek sırala, köşedeki **×** ya da
sağ tık → **Kaldır** ile kaldır, dokun sonundaki **+** ile galeriden ekle. Aynısı Ayarlar → Widget'lar'da da var.

**Kenara sabit dok** biçimini seçersen dok seçtiğin ekranın sol/sağ/üst/alt kenarında sürekli durur; istersen fare kenara gelene
kadar gizlenir. Bot da dokun başında durur.


## Yeni araçlar

- **Personel:** Mersin Norm sayfası Çentik içinde açılır. Sayfanın mevcut PIN girişi korunur; personeli isim, unvan veya birim ile arayın. Çentik personel tablosunu kendi veri dosyalarına kopyalamaz.
- **Çentik Drop:** Bulutsuz Transfer (gokhangeo.github.io/hub) Çentik penceresinde açılır. PC'de QR'ı gösterin, telefonda Bulutsuz uygulaması veya sayfasıyla okutun; dosya ve metin iki yönlü, uçtan uca şifreli ve doğrudan (WebRTC) gider, buluta yüklenmez. Telefon ve PC farklı ağlarda olabilir; Çentik yerel port açmaz. Dosyaları pencereye sürükleyip bırakabilirsiniz; gelenler otomatik olarak Downloads/Centik Drop klasörüne kaydedilir (çok büyük dosyalarda sayfa kayıt yeri sorabilir).
- **Çentik AI:** Ollama `127.0.0.1:11434` üzerindeki yerel modelleri kullanır. Ekran kırpma ve panodan görsel ekleme vardır; görüntü için görsel destekli model seçin. Web asistanları tarayıcıda açılır, veriler otomatik gönderilmez.
- **Kontrol merkezi:** ses/medya düğmeleri, Windows bağlantı/ekran ayarları, CPU/RAM göstergesi, GPU için Görev Yöneticisi ve dört yeni renk teması. Tam ekran algılandığında bot takibi durur.
- Yeni kartlar mevcut widget sırası ve kimlikleri korunarak bir kez eklenir; isterseniz kaldırabilirsiniz. Açılışta dok gösterimi, sık güncelleme denetimi ve otomatik kurulum Ayarlar → Genel'den değiştirilebilir.


## Kurulum

1. [Sürümler sayfasından](https://github.com/gokhangeo/centik/releases/latest) en yeni `centik-v3.0.…` sürümünü aç.
2. **Centik-win-x64-Setup.exe** dosyasını indirip çalıştır. Yalnızca senin Windows kullanıcın için kurulur, yönetici izni gerekmez.
3. Kurulumsuz kullanmak istersen **Centik-win-x64-Portable.zip** dosyasını indir, çıkar ve **Centik.exe**'yi aç.

Gereksinim: **Windows 11 x64**. .NET çalışma zamanı pakete dahildir.

Kurulum dosyası henüz imzasız. Windows “Bilgisayarınız korundu” uyarısı verirse **Ek bilgi** → **Yine de çalıştır**'a tıkla.
Dosyayı doğrulamak için sürümdeki `SHA256SUMS` ile karşılaştırabilirsin:

```powershell
Get-FileHash .\Centik-win-x64-Setup.exe -Algorithm SHA256
```

Çentik yeni sürümleri kendisi denetler (açılışta veya günde bir kez; Ayarlar → Genel → Güncellemeler). Çıkmak için sistem
tepsisindeki simgeden ya da bota sağ tıklayıp **Çık**'ı seç. Kaldırmak için: Windows Ayarlar → Uygulamalar → Yüklü uygulamalar → Çentik.

## Gizlilik

Ayarlar, görevler, notlar, pano kayıtları ve kısayollar yalnızca bilgisayarında, `%LOCALAPPDATA%\Centik` klasöründe tutulur.
Pano yalnızca Pano widget'ı dokta ve otomatik ekleme açıkken metin kaydeder; parola yöneticilerinin “izleme dışı” işaretlediği
içerik atlanır. Kısayol dosyaları yalnızca dosya yolunu saklar. Güncelleme denetimi GitHub'a bağlanır; isteğe bağlı Personel Mersin Norm'a, Drop Bulutsuz Transfer sayfasına (gokhangeo.github.io/hub), AI yalnızca yerel Ollama'ya bağlanır (web bağlantıları tarayıcıda açılır).

## Kaynaktan derleme

.NET 10 SDK (Windows masaüstü desteğiyle) kur, sonra depo kökünde:

```powershell
dotnet publish src/Centik/Centik.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false
```

Ya da tek komutla derleyip testleri çalıştır: `.\build.ps1`

`main` dalına yapılan her gönderim GitHub Actions ile otomatik derlenir ve `centik-v3.0.N` etiketiyle yeni bir
sürüm yayınlanır (ayrıntılar: [docs/RELEASING.md](docs/RELEASING.md)).

## Lisans

[MIT](LICENSE). Tasarım Sydedock'tan (Vinz) esinlenmiştir; kod ve görseller Çentik'e aittir. Bot görünümü ilham amaçlıdır,
hiçbir markanın logosunu içermez.
