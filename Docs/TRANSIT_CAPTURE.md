# Sinematik Stüdyo

Dahili Android sürümünde **HİLE → SİNEMATİK STÜDYO**. Genel sürümde geliştirici menüsünü ve stüdyoyu kapatmak için mevcut `DeveloperTestSession.MenuEnabled` ayarını `false` yapın.

- **Android** — Sol alanda sürükleyerek uçun. Sağ alanda sürükleyerek bakın. Yükselmek ve alçalmak için alt tuşları basılı tutun.
- **Klavye ve fare** — WASD ve Q/E ile hareket, sağ fare tuşuyla bakış. Shift hızlandırır, Ctrl yavaşlatır.
- **Görünüm** — 20–100° lens, hız, hassasiyet, arayüz, altyazılar, oyuncu modeli ve eller, siyah sinema şeritleri ve oynanış kadrajına dönüş. Stüdyo başlangıçta sahneyi dondurur. Normal hız ve %25 ağır çekim aynı panelde.
- **Kamera yolu** — İki uç nokta kaydedin, süreyi 1–30 saniye arasında ayarlayın ve yumuşak geçişi oynatın. Temiz çekim seçeneği, kamera yolu başladığı anda stüdyo kumandalarını saklar. Üç kadraj yuvası oyun oturumu boyunca konumu, yönü ve lensi saklar.
- **Temiz çekim** — Android'de iki parmağınızı en az yarım saniye basılı tutarak kumandaları geri getirin. Masaüstünde F9 veya Esc aynı işi görür.
- **Konumlar** — Mevcut HİLE ışınlanma akışını kullanır. Geçici test oturumu seçilen mekânın ilerleme durumunu hazırlar. Gerekirse yükleme ekranı açılır, konuma ulaştıktan sonra stüdyo yeniden açılır.
- **Çıkış** — Oyun arayüzünü, giriş durumunu, imleci ve önceki zaman ayarını geri yükler.

Stüdyo kamera pozunu Built-in Render Pipeline'da culling öncesinde uygular ve kare çizildikten sonra geri alır. Çekim pozisyonu sis ve tozun hangi bölgeye ait olduğunun belirlenmesinde kullanılır. Karakter, etkileşim, fener ve hikâye kameralarının hedefleri ayrı kalır. Donma, ölçekli oyun zamanını, fizik adımlarını ve dünya sesini durdurur. Ölçeklenmemiş zamana bağlı çizim ve stüdyo kontrolleri çalışmaya devam eder. Stüdyo görüntüyü oyun ekranına verir. Video kaydı cihazın ekran kaydedicisiyle yapılır.

## Metro sahne temizliği

- **ANA MERKEZ** — Kahverengi hareketli kaplamalar, eski yan söveler ve çıkıntılı birleşim şeritleri yerini galvanizli çelik kapak yüzlerine, iki sabit cep yüzüne, kılavuz raya ve gömülü sensörlere bıraktı. İstasyon tarafındaki beton yüz kapakların hareket boşluğunun arkasına alındı.
- **Koridor ve peron** — Koridorun dış cebindeki eski dağıtım ve ray kutuları Poly Haven [Utility Box 02](https://polyhaven.com/a/utility_box_02) ile değiştirildi. Park edilmiş arama feneri ve dekoratif boru lambası kaldırıldı. Perondaki eski servis arabası, sehpa üstünde havada duran takım çantası, temsili yük kasası, saat ve çöp kutusu kaldırıldı. Daha önce içe alınmış [Industrial Storage Cart](https://polyhaven.com/a/industrial_storage_cart) bakım alanına eklendi. Ray makası motoru ray açıklığının dışına alındı.
- **Aydınlatma ve tesisat** — Koridor güvenlik noktalarında [Industrial Wall Sconce](https://polyhaven.com/a/industrial_wall_sconce), istasyon ve ANA MERKEZ üzerinde [Mounted Fluorescent Lights](https://polyhaven.com/a/mounted_fluorescent_lights) kullanıldı. Ana istasyondaki çift tüplü armatürler iki çelik askıyla taşınıyor. MATEN ışıkları [Hanging Industrial Lamp](https://polyhaven.com/a/hanging_industrial_lamp) modellerinden çıkıyor. Eski üst kanal parçalarının yerini askılı havalandırma ve tavan besleme hatları aldı.
- Kullanılan modeller mevcut Poly Haven dosyalarından ve [CC0 arşivinden](https://polyhaven.com/license) geliyor. Bu güncelleme yeni bir harici model dosyası eklemez. Metro varlıklarının kaynakları [metro manifestinde](FORGOTTEN_TRANSIT_METRO_ASSETS.md) kayıtlı.

Mevcut metro treninin atfı **Modern Metro Car / Metro Middle Car — vinish.dev, CC BY 4.0**. Dönüştürülmüş model, kademeli geometri ve Unity malzeme bağlantıları oyun için uyarlanmıştır. [Kaynak](https://vinish.dev/free-3d-models/subway-trains) · [Lisans](https://creativecommons.org/licenses/by/4.0/)
