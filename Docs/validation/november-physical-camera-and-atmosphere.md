# Fiziksel animasyon, kamera ve ambiyans güncellemesi

## Oynanış ve animasyon

| İstek | Uygulama |
| --- | --- |
| Doğrudan birinci şahıs | Oyun içi açılış, ilk oynanış karesinde göz kamerasını seçiyor ve giriş bayrağını tamamlıyor. |
| Fener hedefi ve tutuşu | Ekran merkezinden en yakın geçerli yüzeye ışın atılıyor. Işık yönü, fenerin gerçek lensinden bu noktaya çözülüyor. Kol duvar yüzünden kısa kalırsa model ve lens bilekle birlikte düzeltiliyor. Yakın yüzeylerde fener geri çekilip ışık ileri yarımkürede tutuluyor. |
| Sahneye özgü el hareketleri | Yere düşmüş fener çömelerek fiziksel temasla kaldırılıyor. Dolap feneri ayakta alınıyor. Raf kartı, kart okuyucu, rapor kâğıdı, ana giriş, derslik kapıları ve kargo asansörü düğmesi ayrı uzanma ve temas zamanlamaları kullanıyor. Fiziksel kart ve Feştek kendi tutuşlarına bağlı kalıyor. |
| Kapı ve kısa sinematik geçişi | Kapının kendisini gösteren çekim korunuyor. Son çekimden oynanış yönüne yaklaşık 0,44 saniyede dönülüyor. Derslikte ayağa kalkma ve dolaptan çıkış da pozisyon ve yön geçişi kullanıyor. Ölümden sonraki kontrol noktası karanlık ekran altında kuruluyor. |
| Tıfas ve havalandırma | Derslikteki Tıfas ayakta referans ölçüsünde 3,55 m. Açıklık genişletildi. Kapak hâlâ hareket ederken, model geçecek açıklığa ulaşıldığında düşüş başlıyor. Yeni model ölçeğine göre dolap süpürme hacmi ve 12. derslik kapısı da genişletildi. |
| Tekme ve yakalanma | Düşüş ve tekme sırasında tam gövde gizleniyor. Tekme çekiminde sağ bacak ve ayakkabı için ayrılmış, aynı iskelete bağlı kopya yüzey var. Yakalanınca kamera önce zemine kapanıyor, sonra yerde yatarken robota bakıyor. Ağız girişi alt dişlerle çene arasına hizalanıyor. Çene açıklığı modele uygun olarak 24° ile sınırlı. |
| Duvar, zemin ve eklem teması | Oyuncunun göz kamerası, eldeki nesneler ve ayak hedefleri için hacim süpürmeleri eklendi. Tıfas avucunu omzun önünde ve kendi tarafında tutuyor, dirsek yayı da katı engellere karşı kontrol ediliyor. Bu kontroller Unity’nin mevcut fizik ve animasyon sistemleri üzerinde çalışıyor. |
| Dolaptan uzaklaşma | Dolap önünde durup bakma ve koridor boyunca uzaklaşma sırası korunuyor. Sürünmede omuzun arkasına kayabilen avuçlar ve içeri bükülen dirsekler için yön sınırı eklendi. |

## Yerleştirme ve atmosfer

Sahne üreticisi 19 farklı model türünden toplam 345 yeni yerleştirme oluşturur. 16 tür yeni indirildi, üç tür projedeki varlıklardan tekrar kullanıldı. Duvardaki parçalar modelin fiziksel sınırına göre hizalanıyor. Dersliklerdeki kitap, dosya ve notlar masaların yüzeylerinden yükseklik alıyor. Zemin eşyalarının hareketi engelleyen büyük örneklerinde basit kutu çarpıştırıcıları kullanılıyor.

| Alan | Yeni adet |
| --- | ---: |
| Bölüm I üç derslik | 30 |
| Bölüm I personel ve televizyon odası | 11 |
| Okul ana koridoru ve avlu | 20 |
| Bölüm I asansörü | 10 |
| Sürüklenme koridoru | 13 |
| Bölüm II uyanış odası | 11 |
| Teknik servis koridoru | 10 |
| Tıfas’ın yük asansörü | 10 |
| Resepsiyon | 11 |
| İdareci koridoru | 10 |
| Konferans salonu | 10 |
| Feştek güncelleme odası | 10 |
| HATTES bakım arşivi | 10 |
| Derslik koridoru | 10 |
| Bölüm II on üç derslik | 169 |

Mevcut armatürler daha kısa menzilli sıcak ve soğuk tonlarla ayarlandı. Bölgeye göre değişen sis yumuşak geçiş yapıyor. Küçük nesneler uzakta görünümden çıkarılıyor, aynı modeller ağ ve malzeme paylaşabiliyor. Dört yeni mono ses kaydı mevcut ses mikserindeki çevre ve etkileşim kanallarına bağlandı.

## Kaynak ve lisans

Modellerin geometrileri ve UV’leri kaynak FBX’lerden geldi. Bir kitapçık ile bir kafesli lamba çok parçalı kaynak paketleri içinden seçilip ayrı FBX olarak aktarıldı. Kalabalık sahnelerde tekrarlanan yüksek detaylı parçaların yüz sayıları Blender’da düşürüldü. 1K doku dosyaları gerçek JPEG veya PNG biçiminde. Metal ve pürüzlülük verisi Unity için metalik ve pürüzsüzlük kanallarında birleştirildi. [Poly Haven CC0 lisansı](https://polyhaven.com/license)

| Model | Yapımcı | Lisans |
| --- | --- | --- |
| [plastic_crate_01](https://polyhaven.com/a/plastic_crate_01) | PierreB3D | CC0 1.0 |
| [plastic_crate_02](https://polyhaven.com/a/plastic_crate_02) | Fabi_G | CC0 1.0 |
| [wooden_crate_01](https://polyhaven.com/a/wooden_crate_01) | James Ray Cock | CC0 1.0 |
| [wooden_crate_02](https://polyhaven.com/a/wooden_crate_02) | James Ray Cock, Jurita Burger | CC0 1.0 |
| [decorative_book_set_01](https://polyhaven.com/a/decorative_book_set_01) | James Ray Cock | CC0 1.0 |
| [dustpan](https://polyhaven.com/a/dustpan) | Balen | CC0 1.0 |
| [metal_jerrycan_green](https://polyhaven.com/a/metal_jerrycan_green) | Ulan Cabanilla | CC0 1.0 |
| [bleach_bottle](https://polyhaven.com/a/bleach_bottle) | James Ray Cock | CC0 1.0 |
| [wooden_stool_02](https://polyhaven.com/a/wooden_stool_02) | Kuutti Siitonen | CC0 1.0 |
| [painted_wooden_stool](https://polyhaven.com/a/painted_wooden_stool) | Kirill Sannikov | CC0 1.0 |
| [folding_wooden_stool](https://polyhaven.com/a/folding_wooden_stool) | Ulan Cabanilla | CC0 1.0 |
| [garden_gloves_01](https://polyhaven.com/a/garden_gloves_01) | Satyaki Mandal | CC0 1.0 |
| [pipe_wrench](https://polyhaven.com/a/pipe_wrench) | Will Evarts | CC0 1.0 |
| [industrial_caged_sconce](https://polyhaven.com/a/industrial_caged_sconce) | Ulan Cabanilla | CC0 1.0 |
| [industrial_wall_sconce](https://polyhaven.com/a/industrial_wall_sconce) | Ulan Cabanilla | CC0 1.0 |
| [utility_box_02](https://polyhaven.com/a/utility_box_02) | James Ray Cock | CC0 1.0 |

| Oyundaki ses | Kaynak | Lisans ve işleme |
| --- | --- | --- |
| Tesis makine ortamı | [Factory Ambience – JWS24](https://freesound.org/people/JWS24/sounds/790753/) | CC0 1.0. Saha kaydı mono, filtreli ve çapraz geçişli döngü. |
| Havalandırma | [Pipe/Air Duct Commercial Building Ambience – 0x1d4ae](https://freesound.org/people/0x1d4ae/sounds/865396/) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Saha kaydı mono, filtreli ve çapraz geçişli döngü. |
| Havalandırma kapağı | [Metal_Hatch_Small_Open_01 – Rudmer_Rotteveel](https://freesound.org/people/Rudmer_Rotteveel/sounds/718443/) | CC0 1.0. Açılış bölümü seçildi, filtrelendi ve zamanlandı. |
| Bakım kapısı | [hatch2.wav – Mihacappy](https://freesound.org/people/Mihacappy/sounds/828125/) | CC0 1.0. Filtreli ve mono çevrim. |

## Doğrulama

- Tıfas’ın üretim modeliyle Blender’da 65 örnek düşüş pozu kontrol edildi. Örneklenen pozlarda kapak yüzeyine veya tavandaki açıklığın dışına giren model köşesi bulunmadı.
- Fener geometrisi 600 kamera açısı ve hedef uzaklığı kombinasyonuyla sayısal olarak sınandı. Kamera çıkışı, fener yönü ve kapı geçişi için Unity Play Mode kontrolleri eklendi.
- 6.001 kapak zamanı ve 26.010 dolap çıkış durumu C# mantığıyla sınandı. HATTES testinde 10.000 tur, güvenlik hafıza oyununda 640 tohumla altı tur doğrulandı.
- 16 FBX, 48 PNG/JPEG doku ve dört ses dosyasının gerçek biçimleri kontrol edildi. Unity meta kayıtları ve GUID benzersizliği kontrol edildi.
- [Blender önizleme sayfası](november-physical-camera-previews.jpg) üretim FBX’i ve yeniden kurulan sahne ölçülerini gösterir. Bu ortamda Unity Editor ve Android cihaz yok. Unity derlemesi, sahnede temasların uçtan uca testi, kapı ve dolap geçişlerinin Play Mode görüntüsü, film boyunca cilt deformasyonları ve Galaxy A56 5G performansı doğrulanmadı.
