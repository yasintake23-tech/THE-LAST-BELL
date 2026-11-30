# Atmosfer ve arayüz düzenlemesi

## Kırmızı Android derlemesi

GitHub Actions koşusunda C# derleyicisi, kart okuyucu oluşturulurken tanımlanmadan kullanılan `target` değişkeninde durdu (`CS0103`). Uzak daldaki okuyucu düzeltmesi bu güncellemeye alındı. Okuyucu tek bir temas hedefi oluşturuyor. Bu hedefe okuyucuya özel zamanlama atanıyor ve aynı hedef fiziksel kart etkileşimine aktarılıyor.

## Ortam

- Resepsiyonda bankoya sıcak spot, asansörlerde geniş yönlü armatür, idare koridorunda çalışınca yanan tavan armatürleri, konferans salonunda sahneye doğru sıcak ton ve HATTES tezgâhında görev ışığı.
- Servis ve derslik koridorlarında dönüşümlü sıcak ve soğuk ışık havuzları. Tıfas karşılaşmasının olduğu derslikte yol ve giriş okunabilirliğine ayrılmış ışık.
- Uyanış, idare koridoru ve bakım arşivi için ayrı yerel sis ayarı. Mevcut sis geçişi ve yerel hava kanalı kayıtları kullanılıyor. Kart okuyucudaki kehribar durum göstergesi küçük bir emissive yüzey.
- Önceki sahne üretiminden 79 dekor örneği çıkarıldı. Üç Bölüm I dersliğindeki 15 yerde duran kâğıt, kitap ve eldiven, Bölüm II dersliklerinde her masayı dolduran 52 tekrar, iki asansörde sekiz mükerrer servis kutusu ve sürüklenme koridorunda dört tekrar azaltıldı. Eşya toplama ve etkileşim düğümleri korunuyor.

## Mobil arayüz ve ses

- **ÇANTA** düğmesi, ayrı kaydırılabilir **ENVANTER** ve **NOTLAR** sekmelerini açıyor. Envanter gerçek eşya sahipliğini, cebe koyma ve ele alma işlemlerini kullanıyor. Duraklatma menüsünden açılan Çanta kapandığında oyun duraklatılmış kalıyor. Kuşanma seçimi fiziksel animasyonu oynatmak için oynanışı sürdürüyor.
- Notlarda basılı belge görseli ve kaydırılabilir metin var. Raporun mevcut metni ve sansürlü yazar bilgisi korunuyor.
- Görev, ipucu ve etkileşim panellerinde daha büyük yazı ve daha belirgin zemin. Duraklatma, geliştirici araçları ve Feştek kadranı aynı renk ve düğme stillerini kullanıyor.
- Feştek kadranı daha büyük, derece bilgisi daha okunur ve iptal alanı daha geniş. Mekanik kademe sesi ile tam dönüş onayı ayrıştırıldı. Çanta ve menüde mevcut oyun içi terminal sesleri düşük seviyede yeniden kullanılıyor.

Yeni dış model, ses veya yazı tipi eklenmedi. Mevcut ortam varlıklarının lisansları önceki raporda yer alıyor. Spotlar mevcut ışıkların yerini veya tipini düzenliyor, sahneye yeni gölgeli ışık veya tam ekran efekt eklenmiyor. Mevcut malzeme örnekleme ve dekor LOD düzeni kullanılıyor. [Mevcut kaynaklar ve lisanslar](november-physical-camera-and-atmosphere.md)

## Doğrulama

Altı ekran ve güvenli alanın boyutları, C# sözdizimi ve derslik yapısı yerelde kontrol edildi. Mevcut güvenlik, HATTES ve dolap kuralları için sayısal testler çalıştırıldı. Çanta sekmeleri ve duraklatma durumunun geri yüklenmesi için Unity Play Mode kontrolü eklendi.

Blender resmi bir derslik koridoru ışık ve sis önizlemesidir. Gerçek oyun sahnesi, mobil dokunmatik akışı, Unity derlemesi ve Samsung Galaxy A56 performansı bu ortamda doğrulanmadı. [Koridor önizlemesi](polish-corridor-blender.jpg)
