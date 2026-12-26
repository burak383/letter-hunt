# Online oyun: öneri notları

Bu dosya öneridir; online kısım için **hiç kod yazılmadı**. Projeyi geliştiren kişi ve Claude'u inceleyip kendi kararını versin.

## Mevcut durum neden uygun

- `MatchSim` Unity sahnesine dokunmaz, yalnızca `Mathf` ve `Vector2` kullanır. Unity olmadan derlenip 28 mod/harita birleşiminde bot maçı oynatıldı.
- Oyuncunun tek girdisi `PlayerInput`. Ağdan gidecek şey hazır.
- Boş koltukları `BotBrain` doldurabiliyor.

## Önerilen yapı

1. **Kurucu oyuncu yetkili olsun.** `MatchSim` yalnızca kurucuda çalışır; diğerleri `PlayerInput` gönderir, durum alır. Dereceli lig gelirse yetki ayrı sunucuya taşınmalı, çünkü kurucu hile yapabilir.
2. **Paketler:** oda ve katılma kodu için Unity Multiplayer Services (sessions), eşitleme için Netcode for GameObjects. 12 oyunculu, fiziksiz bu oyuna yeter. Kendi hareketinde gecikme hissedilirse tahminli çözüm (Netcode for Entities) ayrıca değerlendirilsin. Sürümleri ve ücretsiz kotaları başlamadan önce resmi belgelerden kontrol edin.
3. **Sabit adım:** `sim.Tick` şu an kare süresiyle çağrılıyor. Online'da 30 Hz sabit adım, istemcide ara değerleme kullanılsın.
4. **Aynı girdiyi her cihazda ayrı ayrı hesaplatmayın (lockstep).** Kayan noktalı sayılar telefon ve bilgisayarda farklı sonuç verebilir. Durum gönderin.

## Başlamadan önce düzeltilmesi gerekenler

| Konu | Neden | Öneri |
|---|---|---|
| Gizli kelime harita seed'inden üretiliyor | Seed'i alan istemci kelimeyi hesaplayabilir | Kelimeye ayrı, yalnızca kurucuda duran bir seed verin |
| `Word` herkesin belleğinde | Hile | İstemciye uzunluk, ipucu ve `Known` ile açılan harfler gitsin |
| Saklanan ve görünmez harflerin konumu | Hile | Avcı istemcisine görmediği harfin konumu gönderilmesin |
| Yakalamada ağır çekim (`GameManager.slow`) ve duraklatma | `sim.Tick`'in süresini değiştiriyor | Online'da ikisi yalnızca görüntüde kalsın |
| `WinRound` (mini oyun) | Sonucu istemci bildiriyor | Kurucu tur süresini ve sıklığını denetlesin |
| `Agent.Human` | Tek insan varsayıyor; `humanRole` zorluğu da buna bağlı | Oyuncu kimliği ekleyin, online'da `SkillSpeed` kapalı olsun |
| `TickBotGuess` | Takımda insan avcı varsa bot tahmin etmez | İki insan avcıda tahmin sırası ve ortak pano gerekir |
| Tek basışlık tuşlar | Kaybolan pakette basış kaçabilir | Basışları sıra numarasıyla gönderin |

## Gönderilecek veri

- **Sık:** konum, yön, yükseklik ve durum bayrakları (koşuyor, gizli, yakalandı).
- **Değiştikçe:** görevler, mahkûmlar, puanlar, `Known`, kutular, tuzak, duman, zıplatıcı, faz ve süre.
- **Olay:** `GameEvent` listesi. Ses, parçacık ve yazılar istemcide üretilsin.
- **Maç başında:** harita türü, harita seed'i, `GameMode`, kelime dili.

## Önerilen sıra

1. Aynı bilgisayarda iki pencere: bağlan, yürü, birbirini gör.
2. Oda kodu, hazır düğmesi, rol dağıtımı. Boş koltuklara bot.
3. Yakalama, kurtarma, görev ve kelime.
4. Kopan oyuncunun yerine bot, geri dönünce koltuğunu geri alma.
5. Telefon ve bilgisayar birlikte; gerçek mobil bağlantıda gecikme testi.
6. Hızlı eşleştirme, arkadaş listesi, dereceli lig.

## Güvenlik

- Serbest yazı yerine hazır mesajlar kalsın (oyunda zaten var).
- Şikâyet ve engelleme, herkese açık eşleştirmeden **önce** gelsin.
- Oyuncular çocuk olabilir. Hesap, reklam ve veri toplama kuralları mağazaya çıkmadan incelensin.
