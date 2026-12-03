# MATEN İlk İletişim varlıkları

Bu bölümün geçici seslendirmesi yapay zekâyla üretilmiştir. Kayıtlar Supertonic 3’ün yerelde çalışan Türkçe modeliyle, MATEN için F3 ve Oyuncu için M2 hazır sesleriyle üretildi. Her replik ayrı mono 24 kHz Ogg Vorbis dosyasıdır. Oyun model, API veya ağ bağlantısı gerektirmez.

Model, OpenRAIL-M lisansı altında dağıtılıyor. Lisansın Bölüm III.6 ve Ek A hükümlerine uygun olarak üretim açıklaması oyunun ilk konuşmasında ve burada yer alır. Model ve ses profili dosyaları APK’ya dahil edilmez. [Model kartı ve lisans](https://huggingface.co/Supertone/supertonic-3/blob/main/LICENSE)

Tarayıcı ve kolon hoparlörleri bu proje için sahne oluşturucuda modellendi. Hareketli metal parçalar ve optik gövde mevcut proje malzemelerini kullanır. Yıpranmış metalin PBR dokusu ambientCG Metal064 (CC0). İniş ışığı tek bir spot kullanır ve toz mevcut mobil shader ile çizilir. [Metal064](https://ambientcg.com/view?id=Metal064) · [CC0 lisansı](https://docs.ambientcg.com/license/)

Tarama sesi bu proje için sentezlendi. Kapak, tesisin mevcut onaylı mekanik kilit kaydını kullanıyor.

## Geçici kayıtları değiştirme

Bir stüdyo kaydını mevcut replik kimliğini koruyarak `Assets/Audio/Chapter2/Maten/Professional/` klasörüne `.wav` olarak koyun. Sahne oluşturucusu aynı kimlikli WAV kaydını tercih eder. İsterseniz geçici Ogg dosyasını ve ona ait meta dosyasını kaldırabilirsiniz. Replik sırası, Türkçe metin, duygu yönergesi ve sahne işaretleri `FirstContact.json` içinde kalır.

Çok sayfalı repliklerde yeni kaydın sayfa bitişlerini `pageEnds` içinde dosya süresinin oranı olarak güncelleyin. Son değer 1 olmalıdır. Sahneyi yeniden üretin veya Android iş akışını çalıştırın. Geçici ses açıklaması, stüdyo sesleri bütün repliklerin yerini aldığında otomatik olarak kalkar.

## Dosya envanteri

| Dosya | Süre |
|---|---:|
| `MATEN_001_Introduction.ogg` | 3.82 sn |
| `PLAYER_001_Confused.ogg` | 4.42 sn |
| `MATEN_002_ScanRequest.ogg` | 12.15 sn |
| `PLAYER_002_Refusal.ogg` | 4.43 sn |
| `MATEN_003_Reassurance.ogg` | 7.17 sn |
| `MATEN_004_Survival.ogg` | 4.13 sn |
| `PLAYER_003_Questions.ogg` | 2.38 sn |
| `MATEN_005_HEAM.ogg` | 28.52 sn |
| `PLAYER_004_LeaveMe.ogg` | 4.37 sn |
| `MATEN_006_GoodLuck.ogg` | 3.07 sn |
| `PLAYER_005_Meaning.ogg` | 1.75 sn |
| `MATEN_007_Tifas.ogg` | 25.17 sn |
| `PLAYER_006_Impatient.ogg` | 1.30 sn |
| `MATEN_008_Warning.ogg` | 14.14 sn |
| `PLAYER_007_DontGo.ogg` | 2.14 sn |
| `MATEN_009_Yes.ogg` | 1.44 sn |
| `PLAYER_008_Help.ogg` | 5.18 sn |
| `MATEN_010_FollowLight.ogg` | 2.37 sn |
| `PLAYER_009_Question.ogg` | 3.01 sn |
| `Scanner_Tone.ogg` | 7.00 sn |
