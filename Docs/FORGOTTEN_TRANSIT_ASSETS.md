# The Forgotten Transit

- Resepsiyonun mevcut kuzey kapısı, MATEN’in ilk konuşmasının sonunda otomatik olarak açılır. Yol boyunca 11 fiziksel spot sırayla yanar. Işık geçişleri örtüşür ve düşük güçlü kafesli emniyet armatürleri geri dönüş yolunu görünür tutar.
- Koridor 100 m uzunluğunda, yürünebilir ana kesiti yaklaşık 5,1 m genişliğinde ve tavanı 4,33 m yüksekliğindedir. Dağıtım panoları, tesisat askıları, bakım oyukları ve havalandırma bağlantıları farklı bölümlere dağıtılmıştır.
- İstasyon 78 × 31 × 13 m. Sağda kapalı ray alanı, sabit bir vagon, arka tampon ve yaklaşık 44 m basitleştirilmiş ileri tünel var. Solda dört mühürlü kapı, ileride görüş veren çelik parmaklık bulunuyor.
- Resepsiyon, koridor ve istasyon ayrı mevcut etkinleştirme zincirini kullanır. İstasyon son kapıdan hemen önce hazırlanır. Vagon ve ray modülü için LOD kullanılır. Uzak raylar sade modellerden oluşur. Yalnızca yakın yönlendirme spotları ile seçili peron armatürleri gölge üretir.
- İstasyon kabuğu güçlendirilmiş kirişler, kolonlar ve ray hendeğiyle modellendi. Hoparlörlere bağlı konuşma, kısa yansımalar ve mevcut tesisin kayıtlı havalandırma, röle, motor ve metal seslerini kullanır.

## Model ve lisans

Blender modeli kaynak dosyası `Tools/build_transit_models.py`. 27 ayrı model ve iki LOD, bu proje için üretildi. Ticari model indirilmedi. Metal ve beton için repodaki mevcut PBR dokuları kullanılıyor. Dokuların kaynağı mevcut varlık manifestinde kayıtlı.

Referanslar: [Unity ışıklar](https://docs.unity3d.com/6000.0/Documentation/Manual/Lights.html) · [Unity LOD](https://docs.unity3d.com/6000.0/Documentation/Manual/LevelOfDetail.html) · [NYC metro ray planları](https://www.nycsubway.org/wiki/New_York_City_Subway_Track_Maps) · [Poly Haven CC0 katalogu](https://polyhaven.com/models) · [Mevcut malzeme kaynakları](../Assets/Environment/ASSET_PROVENANCE.md)

| Özgün FBX veya sade LOD | Üçgen |
|---|---:|
| `TR_Railcar.fbx` | 13272 |
| `TR_RailBay.fbx` | 7168 |
| `TR_EndBuffer.fbx` | 436 |
| `TR_TrackJunction.fbx` | 1316 |
| `TR_SignalMast.fbx` | 716 |
| `TR_IndustrialFlood.fbx` | 952 |
| `TR_CagedBulkhead.fbx` | 552 |
| `TR_PA_Horn.fbx` | 500 |
| `TR_PlatformGuard.fbx` | 588 |
| `TR_SecurityScreen.fbx` | 1288 |
| `TR_ServiceTrolley.fbx` | 1196 |
| `TR_TrackToolcase.fbx` | 564 |
| `TR_ExtractTurbine.fbx` | 916 |
| `TR_DuctTee.fbx` | 628 |
| `TR_Distribution.fbx` | 1560 |
| `TR_TractionControl.fbx` | 1560 |
| `TR_CableDrum.fbx` | 780 |
| `TR_PlatformBench.fbx` | 1536 |
| `TR_DrainGrating.fbx` | 1620 |
| `TR_HatchDrive.fbx` | 528 |
| `TR_CableTrayHanger.fbx` | 936 |
| `TR_StationClock.fbx` | 544 |
| `TR_TransitCargo.fbx` | 972 |
| `TR_EmergencyPhone.fbx` | 1788 |
| `TR_ScrapBin.fbx` | 476 |
| `TR_FireCabinet.fbx` | 500 |
| `TR_SwitchMotor.fbx` | 628 |
| `TR_RailBayLow.fbx` | 144 |
| `TR_RailcarLow.fbx` | 672 |

## Geçici ses kayıtları

Geçici seslendirme yapay zekâyla üretilmiştir. Yerel Supertonic 3 Türkçe modelinin F3 (MATEN) ve M2 (Oyuncu) profilleri, İlk İletişim ile aynıdır. 24 kHz mono Ogg Vorbis dosyaları oyun içinde çevrimdışı oynatılır. [Model lisansı, OpenRAIL-M](https://huggingface.co/Supertone/supertonic-3/blob/main/LICENSE) · [İlk İletişim ses altyapısı](MATEN_FIRST_CONTACT_ASSETS.md)

Her kimlik için `Assets/Audio/Chapter2/Maten/Transit/Professional/<kimlik>.wav` eklemek geçici kaydın yerini alır. Yeni kaydın sayfa zamanlarını `Dialogue.json` içindeki `pageEnds` alanına, oyuncunun sözü kesilen repliğinin kesme anını saniye cinsinden `interruptAt` alanına yazın.

| Kayıt | Dosya süresi |
|---|---:|
| `TRANSIT_MATEN_01.ogg` | 3.44 sn |
| `TRANSIT_PLAYER_01.ogg` | 3.05 sn |
| `TRANSIT_MATEN_02.ogg` | 1.44 sn |
| `TRANSIT_PLAYER_02.ogg` | 2.44 sn |
| `TRANSIT_MATEN_03.ogg` | 2.65 sn |
| `TRANSIT_PLAYER_03.ogg` | 11.73 sn |
| `TRANSIT_MATEN_04.ogg` | 2.11 sn |
| `TRANSIT_PLAYER_04.ogg` | 1.87 sn |
| `TRANSIT_MATEN_05.ogg` | 1.90 sn |
| `TRANSIT_PLAYER_05.ogg` | 11.46 sn |
| `TRANSIT_MATEN_06.ogg` | 3.98 sn |
| `TRANSIT_PLAYER_06.ogg` | 4.88 sn |
| `TRANSIT_MATEN_07.ogg` | 6.73 sn |
| `TRANSIT_PLAYER_07.ogg` | 1.44 sn |
| `TRANSIT_MATEN_08.ogg` | 4.99 sn |
| `TRANSIT_PLAYER_08.ogg` | 4.40 sn |
| `TRANSIT_MATEN_09.ogg` | 5.62 sn |
| `TRANSIT_PLAYER_09.ogg` | 2.62 sn |

18 kayıt toplam 76.75 saniye. Oyuncunun sözü altıncı replikte 11.12 saniyede kesiliyor.
