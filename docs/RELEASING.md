# Sürüm yayınlama ve güncellemeler

## Otomatik derleme

`main` dalına yapılan her gönderim (yalnızca belgeler değişmişse hariç)
[`centik.yml`](../.github/workflows/centik.yml) iş akışını çalıştırır. İş akışı elle de başlatılabilir (workflow_dispatch).

1. `windows-latest` üzerinde .NET 10 ile tek dosyalık, bağımsız (self-contained) `win-x64` derlemesi yapılır.
2. Sürüm numarası `3.0.N` olur (N = depodaki en yüksek `centik-v3.0.*` etiketinden bir fazlası, en az 6) ve exe dosya sürümüne yazılır.
3. `Centik.exe --self-test --report …` mantık denetimlerini çalıştırır; biri kalırsa sürüm yayınlanmaz.
4. `centik-v3.0.N` etiketiyle bir GitHub sürümü oluşturulur. Varlıklar:
   - `Centik-win-x64-Setup.exe`: adı `-Setup` ile bittiği için açılınca kurulum ekranını gösterir
   - `Centik-win-x64-Portable.zip`: `Centik.exe` + lisanslar
   - `SHA256SUMS`

## Yerleşik güncelleyici

Uygulama yalnızca herkese açık `gokhangeo/centik` deposundaki, `centik-vX.Y.Z` etiketli kararlı sürümlere bakar (ayar seçimine göre her açılışta veya günde bir kez,
ya da Ayarlar → Genel → Şimdi denetle). İndirilen kurulumun boyutu, SHA-256 değeri, x64 PE başlığı ve dosya sürümü
sürümle eşleşmeden kurulum yapılmaz. Otomatik kurulum ayarı açıksa doğrulama tamamlandıktan sonra mevcut veriler kaydedilir ve uygulama yeniden başlatılır. Kurulum yalnızca `%LOCALAPPDATA%\Programs\Centik` altındaki kurulu kopyada
otomatik yapılır; taşınabilir kopyalar ZIP ile elle güncellenir.

Kurulum ve güncelleme sırasında ayarlar ve veriler (`%LOCALAPPDATA%\Centik\dock-settings.json`, `dock-data.json`)
korunur. Kurulum dosyası şu an imzasızdır.

Depo herkese açıktır; güncelleme denetimi için GitHub anahtarı gerekmez (3.0.6'dan itibaren anahtar ayarı kaldırıldı, eski sürümün kaydettiği anahtar sessizce silinir). Çentik 3.0.5 ve öncesi eski `gokhangeo/rea` deposuna baktığından 3.0.6 bir kez elle kurulmalıdır; sonrası kendiliğinden güncellenir.
