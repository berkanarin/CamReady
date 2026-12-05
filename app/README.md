# CamReady 0.2.2

Sunum ve ekran paylaşımı için çerçevesiz, yüzen kamera penceresi.

## Başlatma

ZIP'in tamamını yazılabilir bir klasöre çıkarın. Üst klasördeki **CamReady.bat** dosyasına çift tıklayın. `app` klasörü ile başlatıcı birlikte kalmalıdır. Kurulum, yönetici yetkisi, Python veya ayrıca .NET kurulumu gerekmez.

Windows 10 sürüm 2004 veya üzeri / Windows 11, x64 gerekir. Paket henüz kod imzalı değildir; Windows güvenlik bildirimi gösterebilir.

## Ayarlar

| Bölüm | İçerik |
|---|---|
| Kamera | Kamera kaynağı, ortak / kontrollü erişim, 15 / 30 FPS, dondurma |
| Görünüm | Dört maske, oran, boyut, yakınlaştırma, kadraj, ayna, sığdırma |
| Pencere | Opaklık, fareyle saydamlaşma, üstte tutma, kilit / tıklama geçişi |
| Ekran paylaşımı | Yayında gizle seçeneği |
| Kısayollar | Global tuş atamaları |
| Yardım | Kullanım ve bağlantı sorunları |

Pencereyi sürükleyerek taşıyın; fare tekerleği veya Ctrl + sürükle ile orantılı boyutlandırın. Çift tık paneli, sağ tık hızlı menüyü açar. Dört köşe düğmesi görüntüyü bulunduğu monitörün ilgili köşesine taşır.

## Ekran paylaşımı

Karşı tarafın yüzen kamerayı görmesi için toplantıda **tüm ekranı / monitörü paylaşın**. Tek bir uygulama penceresini paylaşmak CamReady'yi kapsamaz.

**Yayında gizle** açıkken Windows'tan kamera penceresini ekran yakalamalarından hariç tutması istenir. Destekleyen yakalama yöntemlerinde yalnızca siz görürsünüz. Her paylaşım / kayıt yöntemi için garanti yoktur; sunumdan önce toplantı önizlemesiyle doğrulayın. Bu ayar Teams / Webex'in kendi kamera yayınını kapatmaz. CamReady ayar paneli normal kullanımda ekran yakalamalarından hariç tutulur.

Fareyle saydamlaşma Pencere bölümünden açılır. İmleç maskenin üzerine geldiğinde varsayılan olarak mevcut opaklığın %65'ine iner, ayrıldığında geri döner. Kamera paylaşıma dahilse geçiş karşı tarafa da yansır.

## Kamera meşgulse

Varsayılan **Ortak erişim**, Windows MediaCapture SharedReadOnly modunu kullanır. Sürücü ve diğer uygulama destekliyorsa kamera birlikte okunabilir. CamReady başka bir uygulamanın özel kamera kilidini zorla kaldırmaz.

- Önce toplantı kamerasını açıp CamReady'de **Yeniden bağlan** deneyin.
- Ortak erişim tek başına da çalışmıyorsa **Kontrollü erişim** yöntemini deneyin; bu yöntem eşzamanlı kullanım garantisi vermez.
- Gerekirse fiziksel kamerayı OBS gibi tek bir uygulamada açıp iki uygulamada da aynı sanal kamerayı seçin. Sanal kaynağın da çoklu istemci desteği gerekir. Sanal kamera kurulumu bu pakete dahil değildir.
- Kamerayı yeniden bağladıktan sonra **Aygıtları yenile** kullanın.
- İzin hatasında Windows'un masaüstü uygulamaları için kamera erişimi ayarını kontrol edin.

## Varsayılan kısayollar

| İşlem | Kısayol |
|---|---|
| Paneli aç | Ctrl+Alt+C |
| Görüntüyü göster / gizle | Ctrl+Alt+V |
| Yayında gizle | Ctrl+Alt+H |
| Kilitle / kilidi aç | Ctrl+Alt+L |
| Dondur / devam et | Ctrl+Alt+F |

Kısayollar bölümünde değiştirip kaydedebilirsiniz. Kilit her yeniden başlatmada açılır.

## Kapatma ve yerel dosyalar

Paneli kapatmak uygulamayı tepsiye indirir. Tamamen kapatmak için tepsi menüsünden veya Yardım bölümünden **Çıkış** seçin. İkinci kez başlatmak mevcut paneli açar.

Görüntü bellekte işlenir; normal kullanımda sunucuya gönderilmez veya video dosyasına kaydedilmez. Ses alınmaz. İnternet bağlantısı gerekmez. **Gizle** ve **dondur** kamerayı kapatmaz; aygıtı serbest bırakmak için **Kamerayı kapat** kullanın.

- `data/settings.json`: kamera kaynak kimliği ve kullanıcı ayarları.
- `data/camready.log`: hata günlüğü.
- `VERSION.txt`: paket sürümü ve kaynak commit'i.
- `third-party`: çalışma zamanı lisans bildirimleri.

Bu ZIP kullanıcı ayarı veya günlük içermez; `data` ilk çalıştırmada oluşturulur. Arka plan bulanıklaştırma ve arka plan kaldırma bu sürümde bulunmaz.

Kaynak kod, sürüm notları ve güncel paket: [github.com/berkanarin/CamReady](https://github.com/berkanarin/CamReady).
