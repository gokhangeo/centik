# Çentik kullanım kılavuzu

En yeni sürümü [Çentik sürümleri](https://github.com/gokhangeo/centik/releases/latest) sayfasından indir (`centik-v3.0.…` etiketleri).
Kurulum için **Centik-win-x64-Setup.exe**, kurulumsuz kullanım için **Centik-win-x64-Portable.zip**.

## İlk açılış

Çentik açıldığında ekranın sağ kenarında, ortada küçük bir bot belirir ve sistem tepsisine bir simge eklenir.

- **Bota tıkla:** dok bottan açılır. Dışarı tıkla, bota yeniden bas ya da **Esc**'ye bas: dok bota geri kapanır.
- **Botu sürükle:** istediğin ekranın istediğin yerine taşı. Bırakınca yeri kaydedilir. Bot kaybolursa tepsi menüsünden **Botu ekranın ortasına getir**.
- **Bota sağ tıkla:** Görünüm, Renk, Dok biçimi, Widget ekle, Ayarlar, Çık.
- **Dosyaları bota sürükle:** dok açılır; dosyaları Kısayol dosyaları kartına bırak.

### Dok nereye açılır?

Ayarlar → Bot → **Dokun açılış yönü**:

- **Otomatik** (varsayılan): bot ekranın üst ya da alt kenarına yakınsa dok yatay bir satır olarak aşağı/yukarı açılır; değilse yanına dikey bir sütun olarak, ekranın daha geniş tarafına (sağa ya da sola) açılır.
- **Dikey sütun** ya da **Yatay satır**: her zaman o biçimde.

Dok hiçbir zaman ekrandan taşmaz; çok widget varsa kaydırılabilir.

## Bot görünümleri

| Şekil | Açıklama |
|---|---|
| Gece | Varsayılan. Parlak, koyu küre; yumuşak parlayan kenar ve parlak gözler. |
| Klasik | Önceki Çentik sürümlerindeki yuvarlak karakter. |
| Damla | Su damlası. |
| Kare robot | Antenli, kare gövdeli robot. |
| Kedi | Kulaklı yuvarlak kedi. |
| Hayalet | Dalgalı etekli hayalet. |

Hepsi fareyi gözleriyle takip eder, göz kırpar, süzülür; üzerine gelince ve dok açıkken mutlu gözlerle bakar. Renkler:
Gece siyahı, Grafit, Gece mavisi, Nane, Mercan, Lavanta, Kehribar, Gül, Kemik beyazı. **Hareketleri azalt** açıksa animasyonlar durur.

## Dok'u düzenleme

Dokun kendisinde:

- **Sırala:** bir kartı boş bir yerinden tutup başka bir kartın üstüne sürükle (önüne ya da arkasına bırakılır).
- **Kaldır:** kartın üzerine gel, sağ üstteki **×**'e bas; ya da karta sağ tıkla → **Kaldır**.
- **Ekle:** dokun sonundaki **+** düğmesi → galeriden bir widget seç.

Ayarlar → **Widget'lar** sayfasında aynı işlemler iki liste ile yapılır: sağdaki “Eklenebilir” listesinden soldaki “Dokta”
listesine sürükle, listede sürükleyerek sırala, sağa geri sürükleyerek kaldır. Yukarı/Aşağı/Kaldır/Seçileni ekle düğmeleri de var.

## Widget'lar

### Görev geri sayımı
Kartın üstünde sıradaki görev yazar. **Şimşek** düğmesi geri sayımı başlatır/duraklatır; halka zaman geçtikçe boşalır.
Süre bitince görev tamamlanır, bildirim gelir (istersen ses çalar), Altı hafta kartına bir iş eklenir ve sıradaki görev yukarı çıkar.
Görev adına ya da **≡** düğmesine tıklayınca liste açılır: görev ekle, adını/süresini değiştir, yukarı taşı, sil, **Şimdi tamamla**, **Süreyi sıfırla**.

### Dijital saat / Analog saat
İki ayrı widget. Ayarlar → Widget ayarları'ndan saniye ve tarih gösterimi açılıp kapatılır.

### Pil ve bağlantı
Kartın çerçevesi pilin kendisidir: yüzdeye göre dolar, şarj olurken mavi, %20'nin altında kırmızı. Ortada yüzde ve
Wi-Fi/Ethernet simgesi durur. Yüzdeyi ve simgeleri gizlersen çerçeve bir halkaya dönüşür. Pili olmayan bilgisayarlarda yalnızca
bağlantı durumu (Çevrimiçi/Çevrimdışı) gösterilir.

### Altı hafta
Son 36 gün, 6×6 nokta. Her tamamlanan görev o günün noktasını biraz daha parlatır. Bugünün noktasına tıklayarak ya da karta
sağ tıklayarak elle iş ekleyip çıkarabilirsin. Sağ üstte kaç günlük seride olduğun yazar.

### Su bardağı
Bardak, seçtiğin aralıkta (varsayılan 60 dk) yavaşça boşalır. Su içince **İçtim**'e bas: su dökülür, çalkalanır ve durulur.
Bardak boşaldığında kart mavi parlar ve (isteğe bağlı) bildirim gelir.

### Yapışkan not
Karta tıkla ve yaz; dışarı tıklayınca ya da yazmayı bırakınca kendiliğinden kaydedilir. **Esc** düzenlemeyi bitirir.
Birden fazla not kartı ekleyebilirsin; not kartını kaldırırsan içindeki yazı da silinir.

### Pano
Kopyaladığın metinler kendiliğinden listeye eklenir (**Oto: açık/kapalı** düğmesiyle değiştir). **+** panodaki metni elle ekler.
Bir kayda tıkla: yeniden panoya kopyalanır. Sağ tık: Sabitle, Sil, Sabitlenmemişleri temizle. Sabitlenen kayıtlar en üstte
durur ve hiç silinmez; yapay zekâ istemleri gibi tekrar kullandığın metinler için idealdir.

### Kısayol dosyaları
Gezgin'den dosya ya da klasörleri karta sürükle ya da **+** → Dosya ekle… / Klasör ekle…. Dosyaların kopyası alınmaz, yalnızca yolları saklanır.

- **Tıkla:** dosyayı panoya kopyala; hedef klasörde **Ctrl+V** ile yapıştır.
- **Tümü** (kopyala simgesi): kartın tüm dosyalarını birlikte kopyala.
- **Çift tıkla:** dosyayı/klasörü aç.
- **Dışarı sürükle:** bir öğeyi Gezgin'e, masaüstüne, e-postaya ya da başka bir uygulamaya bırak.
- **Sağ tık:** Aç, Konumu aç, Panoya kopyala, Yolu kopyala, Kaldır, Bulunamayanları kaldır.

Taşınmış ya da silinmiş dosyalar soluk görünür.


## Yeni araçlar

- **Personel:** Mersin Norm sayfası Çentik içinde açılır. Sayfanın mevcut PIN girişi korunur; personeli isim, unvan veya birim ile arayın. Çentik personel tablosunu kendi veri dosyalarına kopyalamaz.
- **Çentik Drop:** Bulutsuz Transfer (gokhangeo.github.io/hub) Çentik penceresinde açılır. PC'de QR'ı gösterin, telefonda Bulutsuz uygulaması veya sayfasıyla okutun; dosya ve metin iki yönlü, uçtan uca şifreli ve doğrudan (WebRTC) gider, buluta yüklenmez. Telefon ve PC farklı ağlarda olabilir; Çentik yerel port açmaz. Dosyaları pencereye sürükleyip bırakabilirsiniz; gelenler otomatik olarak Downloads/Centik Drop klasörüne kaydedilir (çok büyük dosyalarda sayfa kayıt yeri sorabilir).
- **Çentik AI:** Ollama `127.0.0.1:11434` üzerindeki yerel modelleri kullanır. Ekran kırpma ve panodan görsel ekleme vardır; görüntü için görsel destekli model seçin. Web asistanları tarayıcıda açılır, veriler otomatik gönderilmez.
- **Kontrol merkezi:** ses/medya düğmeleri, Windows bağlantı/ekran ayarları, CPU/RAM göstergesi, GPU için Görev Yöneticisi ve dört yeni renk teması. Tam ekran algılandığında bot takibi durur.
- Yeni kartlar mevcut widget sırası ve kimlikleri korunarak bir kez eklenir; isterseniz kaldırabilirsiniz. Açılışta dok gösterimi, sık güncelleme denetimi ve otomatik kurulum Ayarlar → Genel'den değiştirilebilir.


## Kenara sabit dok

Ayarlar → Dok → **Biçim: Kenara sabit dok**. Dok seçtiğin ekranın **Sol / Sağ / Üst / Alt** kenarında sürekli durur.
Hizalama (Başta/Ortada/Sonda) ve kenar boşluğu ayarlanabilir. **Otomatik gizle** açıksa dok kaybolur; fareyi o kenara
götürünce geri gelir. Bu biçimde bot dokun başında durur; bota tıklayınca menüsü açılır.

> Not: iki monitörün birleştiği bir kenarda otomatik gizleme kullanırsan, fareyi o kenarda yavaşça gezdirmen gerekir;
> imleç diğer ekrana geçtiği için kenara “çarpmaz”.

## Diğer ayarlar

- **Boyut** ve **Kart opaklığı** (Ayarlar → Dok)
- **Tam ekran uygulamalarda gizle**: oyun ya da tam ekran video sırasında bot ve dok gizlenir.
- **Windows ile başlat** (Ayarlar → Genel)
- **Güncellemeler**: Her açılışta denetim ve kurulu kopyalarda otomatik doğrulanmış kurulum; istenirse Şimdi denetle → İndir → Kur ve yeniden başlat. Taşınabilir kopyada yeni ZIP'i elle indir.

## Veriler

Her şey `%LOCALAPPDATA%\Centik` klasöründedir: `dock-settings.json` (ayarlar, widget sırası, bot konumu/görünümü) ve
`dock-data.json` (görevler, seri, notlar, pano, kısayollar). Hata kayıtları `errors.log` dosyasına yazılır.
Ayarlar → Genel → **Veri klasörünü aç**.
