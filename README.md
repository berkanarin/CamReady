<p align="center"><img src="app/assets/camready.png" alt="CamReady" width="72"></p>

# CamReady

**Sunum ve ekran paylaşımı için çerçevesiz, yüzen kamera penceresi.**

Kameranı ekranın istediğin yerine taşı, şeklini ve boyutunu ayarla. İstersen tam ekran paylaşımına dahil et, istersen yalnızca kendin gör.

**[Windows x64 portable ZIP indir](https://github.com/berkanarin/CamReady/releases/latest/download/CamReady-win-x64-portable.zip)** · [Tüm sürümler](https://github.com/berkanarin/CamReady/releases) · [Hata bildir](https://github.com/berkanarin/CamReady/issues)

> Windows 10 sürüm 2004 veya üzeri / Windows 11, x64. Kurulum ve yönetici yetkisi gerektirmez. .NET çalışma zamanı pakete dahildir; ayrıca .NET veya Python kurmanıza gerek yoktur. CamReady henüz kod imzalı değildir; Windows güvenlik bildirimi gösterebilir.

## Hemen başla

1. Yukarıdaki **portable ZIP** paketini indirin. GitHub'ın **Code → Download ZIP** seçeneği kaynak kodudur; çalışmaya hazır paket değildir.
2. ZIP'in tamamını yazılabilir bir klasöre çıkarın.
3. İçindeki `CamReady/CamReady.bat` dosyasına çift tıklayın.
4. **Kamera** bölümünde kaynağı seçin. **Görünüm** bölümünden maskeyi ve boyutu ayarlayın.
5. Yüzen görüntüyü sürükleyin. Paneli kapattığınızda CamReady tepside çalışmaya devam eder.

Paketteki `app` klasörü ile `.bat` dosyasını birlikte tutun. Uygulamayı ZIP'in içinden çalıştırmayın.

```text
CamReady/
├── CamReady.bat
└── app/
    ├── bin/          # Uygulama ve beraberindeki çalışma zamanı
    ├── assets/       # Simgeler
    ├── third-party/  # Çalışma zamanı lisans bildirimleri
    ├── README.md     # Kullanım kılavuzu
    └── VERSION.txt   # Sürüm ve kaynak commit'i
```

`app/data` ilk kullanımda oluşturulur. Ayarlar ve günlükler bu klasörde tutulur; başka bir bilgisayara ilk kez dağıtılan pakette bulunmaz.

## Neler yapar?

- Yuvarlak, yuvarlatılmış kare, yuvarlatılmış dikdörtgen ve düz dikdörtgen maske.
- Oranı koruyan boyutlandırma; 16:9, 4:3, 1:1 ve 9:16 oranları.
- Sürükleyerek taşıma ve dört köşeye hızlı konumlandırma.
- Başlık çubuğu ve pencere kenarı olmayan, her zaman üstte kalabilen kamera görüntüsü.
- Ayna, yakınlaştırma, yatay/dikey kadraj ve tüm görüntüyü sığdırma.
- Opaklık ayarı ve fare üzerindeyken yumuşak saydamlaşma.
- Konumu kilitleme ve tıklamaları alttaki pencereye geçirme.
- Görüntüyü dondurma, gizleme veya kamerayı tamamen kapatma.
- Tepsi menüsü ve değiştirilebilir global kısayollar.
- Windows ortak kamera okuma modu ve ekran yakalamasından hariç tutma seçeneği.

Arka plan bulanıklaştırma ve arka plan kaldırma bu sürümde bulunmaz.

![CamReady görünüm ayarları](docs/screenshot.png)

## Ayarlar nerede?

| Bölüm | İçerik |
|---|---|
| Kamera | Kamera kaynağı, erişim yöntemi, kare hızı, dondurma |
| Görünüm | Maske, oran, boyut, yakınlaştırma, kadraj, ayna |
| Pencere | Opaklık, fareyle saydamlaşma, üstte tutma, kilit |
| Ekran paylaşımı | Yayında gizleme |
| Kısayollar | Global tuş atamaları |
| Yardım | Kullanım ve bağlantı sorunları |

## Ekran paylaşımında nasıl görünür?

Karşı tarafın yüzen kamerayı görmesi için toplantıda **tüm ekranı / monitörü paylaşın**. Yalnızca bir PowerPoint veya tarayıcı penceresini paylaşmak, ayrı CamReady penceresini içermez.

**Yayında gizle** açıkken CamReady, Windows'tan kamera penceresini ekran yakalamasından hariç tutmasını ister. Destekleyen yakalama yöntemlerinde yalnızca siz görürsünüz. Bu destek her kayıt veya paylaşım yönteminde garanti edilmez; sunumdan önce toplantı önizlemesini kontrol edin.

Bu seçenek, Teams / Webex gibi uygulamaların kendi kamera yayınını kapatmaz. Toplantı kamerası ayrıca yönetilir. CamReady ayar paneli normal kullanımda ekran yakalamalarından hariç tutulur.

## Aynı kamera Teams / Webex ile kullanılabilir mi?

CamReady varsayılan olarak Windows `MediaCapture` altyapısının **SharedReadOnly** modunu kullanır. Destekleyen sürücülerde aynı kamera birden fazla uygulama tarafından okunabilir; CamReady kameranın donanım ayarlarını değiştirmez.

Başka bir uygulamanın özel kamera kilidini zorla kaldırmaz. Sürücü veya toplantı uygulaması ortak erişimi desteklemiyorsa ikinci akış açılamayabilir. Teams / Webex ile her cihaz için uyumluluk garantisi yoktur.

Bağlantı sorunu olduğunda:

1. Önce toplantı kamerasını açın, ardından CamReady'de **Yeniden bağlan** seçeneğini deneyin.
2. Ortak erişim tek başına da çalışmıyorsa **Kontrollü erişim** yöntemini deneyin. Bu yöntem eşzamanlı kullanım garantisi vermez.
3. Gerekirse fiziksel kamerayı OBS gibi tek bir uygulamada açıp, iki uygulamada da OBS Virtual Camera gibi ortak bir sanal kaynak seçin. Sanal kaynağın da çoklu istemci desteği gerekir. Sanal kamera kurulumu bu pakete dahil değildir.
4. İzin hatasında Windows'un masaüstü uygulamaları için kamera erişimi ayarını kontrol edin.

## Pencereyi kullanma

| Hareket | İşlem |
|---|---|
| Sürükle | Taşı |
| Fare tekerleği | Büyüt / küçült |
| Ctrl + sürükle | Oranı koruyarak boyutlandır |
| Sağ alt köşeden sürükle | Oranı koruyarak boyutlandır |
| Çift tık | Ayar panelini aç |
| Sağ tık | Hızlı menüyü aç |

Fareyle saydamlaşma **Pencere** bölümünden açılır. Varsayılan geçiş seviyesi, mevcut opaklığın %65'idir. Fare ayrılınca eski opaklığa döner. Kamera ekran paylaşımına dahilse bu geçiş karşı tarafa da yansır.

## Varsayılan kısayollar

| İşlem | Kısayol |
|---|---|
| Paneli aç | `Ctrl+Alt+C` |
| Kamerayı göster / gizle | `Ctrl+Alt+V` |
| Yayında gizlemeyi aç / kapat | `Ctrl+Alt+H` |
| Kilitle / kilidi aç | `Ctrl+Alt+L` |
| Dondur / devam et | `Ctrl+Alt+F` |

Kısayollar bölümünden değiştirilip kaydedilebilir. Geçersiz veya çakışan kombinasyonlar reddedilir. Kilit her yeniden başlatmada açılır.

## Gizlilik ve dosyalar

Normal kullanımda görüntü bu cihazın belleğinde işlenir; sunucuya gönderilmez veya video dosyasına kaydedilmez. Mikrofon açılmaz. Çalışmak için internet bağlantısı gerekmez.

- `app/data/settings.json`: görünüm, kamera kaynak kimliği ve kısayollar.
- `app/data/camready.log`: hata günlüğü.
- **Gizle** ve **dondur**, kamerayı kapatmaz. Aygıtı serbest bırakmak için **Kamerayı kapat** kullanın.
- Açık paneli kapatmak uygulamayı sonlandırmaz. **Çıkış** tepsi menüsünde ve Yardım bölümündedir.

Kaynak kod, kişisel ayarlar ve hata günlüklerinden ayrı tutulur. Portable Release paketi kullanıcı ayarı içermez.

## Kaynaktan derleme

Geliştirme için Windows x64 ve **.NET 8 SDK** gerekir.

```powershell
git clone https://github.com/berkanarin/CamReady.git
cd CamReady
dotnet publish app/src/CamReady.csproj -c Release -r win-x64 --self-contained true -o app/bin
.\CamReady.bat
```

Temiz portable ZIP ve SHA-256 dosyası oluşturmak için:

```powershell
.\tools\package.ps1
```

Çıktılar `artifacts/release` klasörüne yazılır. Paketleme yalnızca uygulama dosyalarını, simgeleri ve kullanım / lisans bildirimlerini alır; `app/data`, geliştirme çıktıları ve yerel tasarım dosyaları pakete girmez.

### Doğrulama

Normal CamReady örneği kapalıyken:

```powershell
# Arayüz, maske, köşe konumları, kısayollar ve gerçek kamera akışı
.\app\bin\CamReady.exe --self-test

# Kamera açmadan maske ve pencere kontrolleri
.\app\bin\CamReady.exe --layout-test

# Dört köşe düğmesi
.\app\bin\CamReady.exe --position-test

# Tepsi olay döngüsü, komutlar ve kamera altında tepki
.\app\bin\CamReady.exe --tray-test
```

Sonuçlar `app/data` içine yazılır. Kamera testleri fiziksel kamera erişimi gerektirir; iki eşzamanlı ortak okuyucu da denenir. Maske testindeki kaydedilen görüntü yapay renklerden oluşur, kamera fotoğrafı değildir. Testler ayarları geri yükleyip kapanır.

## Sürüm notları

[CHANGELOG.md](CHANGELOG.md) dosyasına bakın.

Arayüz yerel C# / WPF bileşenleriyle oluşturulmuştur. İlk stil referansı [Basecoat](https://basecoatui.com/), ayarların bölümlenmesi için incelenen örnek ise [Linear ayar ekranıdır](https://mobbin.com/screens/c968b3b2-82a5-4044-8e4a-0bec5683dec5).

Teknik kaynaklar: [Windows ortak kamera erişimi](https://learn.microsoft.com/en-us/uwp/api/windows.media.capture.mediacaptureinitializationsettings.sharingmode), [ekran yakalamasından hariç tutma](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity).
