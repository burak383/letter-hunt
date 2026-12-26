# LETTER HUNT

Harflerin kaçtığı, avcıların kovaladığı ve gizli bir İngilizce kelimenin kazananı belirlediği 3D saklambaç oyunu. 10 harf, 2 avcı, 8 dakika.

**Durum:** Botlara karşı oynanan prototip. Online oyun henüz yok.

## Açmak için

1. Unity **6000.3.25f1** (6.3 LTS) kur.
2. Unity Hub'da **Add > Add project from disk** ile bu klasörü seç.
3. `Assets/Scenes/Forest_Arena.unity` sahnesini aç ve **Play**'e bas.

Sahne yoksa ya da bozulduysa üst menüden **LETTER HUNT > Sahneyi Kur ve Aç**.

## Nasıl kazanılır

- **Harfler:** 5 görevi bitirir, son dakikada 3 harf kapıdan kaçar ya da süre dolana kadar kelime çözülmez.
- **Avcılar:** Harfleri yakalayıp gizli kelimeyi doğru tahmin eder. Yakalanan harflerin bazıları tuzaktır.

## Tuşlar

| Tuş | İş |
| --- | --- |
| WASD, Shift, Boşluk | Yürü, koş, zıpla |
| E | Görev, kurtarma, gizli geçit |
| Q | Harf: görünmezlik. Avcı: radar ya da ağ |
| R | Harf: eşya. Avcı: alan taraması |
| F | Avcı: hızlanma |
| Sol tık | Avcı: yakala |
| Tab | Avcı: bulmaca |
| 1-6 | Dans ve takım mesajları |
| Ctrl veya C | Harf: sessiz yürü |
| V | Kamera omzunu değiştir |
| M | Avcı: beklerken haritayı gez |
| E (avcı) | Görevi boz |
| E'ye hızlı bas | Hapisten kaç (maçta bir kez) |

## Modlar

Klasik, Hızlı Maç, Bulaşma, Tek Avcı, Gece, Saklambaç ve Çılgın. Kuralları `Assets/Scripts/Multiplayer/GameModes.cs` içinde.
Kelimeler İngilizce ya da Türkçe seçilebilir.

Fikir listesi: `docs/FIKIRLER.md`. Online önerileri: `docs/ONLINE_NOTLARI.md`.

## Klasörler

| Klasör | İçerik |
| --- | --- |
| `Assets/Scripts/Multiplayer` | Maç kuralları, botlar ve denge ayarları (`GameConfig.cs`) |
| `Assets/Scripts/Map` | Dört haritanın yerleşimi ve modelleri |
| `Assets/Scripts/Letters`, `Hunters` | Karakter modelleri ve harf güçleri |
| `Assets/Scripts/Puzzle` | Kelime listesi |
| `Assets/Scripts/Player` | Kontroller, kamera, kayıt ve öğretici |
| `Assets/UI`, `Assets/Audio` | Arayüz, ses ve müzik |

Modeller, sesler ve müzik kodla üretilir.
