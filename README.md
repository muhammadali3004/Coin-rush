# Coin Rush

Unity'da yaratilgan 2D mobil endless-runner o'yin (Android). Qahramon to'xtovsiz yuguradi, o'yinchi to'siqlardan qochadi va tanga yig'adi. Masofa oshgani sari tezlik va qiyinchilik ortadi.

## Boshqaruv
| Harakat | Natija |
|---|---|
| Ekranga teging | Sakrash |
| Ikki marta teging | Qo'sh sakrash |
| Pastga suring | Sirpanish |

## Imkoniyatlar
- 3 ta jon, tanga evaziga qayta tirilish
- 8 ta dunyo (Qish, Bahor, Yoz, Kuz, Oltin cho'l, Qo'ziqorin vodiysi, Tungi qal'a, Vulqon); har bir dunyoning o'z foni va musiqasi bor
- Fasllarga xos to'siqlar: muz yo'lak va sumalaklar (qish), yumalab keladigan qamish va kaktus (yoz), shamol (kuz)
- Ob-havo: yomg'ir, momaqaldiroq, tuman, shamol, jazirama
- 7 xil kuch: magnit, qalqon, x2 tanga, raketa, etik, osmon yo'li, ari quvlovchi
- 6 ta personaj, har birining o'z qobiliyati bor
- Do'kon, kunlik mukofot, reyting, rekordni qurilmada saqlash
- 3 til: O'zbek, English, Русский

## Texnologiyalar
- Unity 6 (6000.6), C#, 2D URP
- Input System (sensorli boshqaruv), uGUI + TextMeshPro
- Ma'lumotlar PlayerPrefs orqali qurilmada saqlanadi

## Kod tuzilishi (`Assets/Scripts`)
| Fayl | Vazifasi |
|---|---|
| `PlayerController.cs` | Qahramon: sakrash, sirpanish, to'qnashuv |
| `GameManager.cs` | O'yin holati, tezlik, jonlar, kuchlar |
| `Spawner.cs` | To'siqlar, tangalar va kuchlarni chiqarish |
| `WorldVisuals.cs`, `Weather.cs` | Dunyolar, fon qatlamlari, ob-havo |
| `UI/UIManager.cs` | Menyu, HUD, do'kon, sozlamalar |
| `Sfx.cs` | Musiqa va ovoz effektlari |
| `SaveData.cs`, `Progress.cs` | Natijalarni saqlash, yutuqlar |
| `Loc.cs` | Tarjimalar (UZ/EN/RU) |

Sahna `AgentScripts/Build.cs` skripti yordamida yaratiladi.

## O'rnatish
APK fayl ushbu repozitoriyning **Releases** bo'limida joylashgan.

## Resurslar (barchasi CC0, ya'ni bepul)
- Grafika: Kenney.nl, bevouliin.com, OpenGameArt.org mualliflari (Lexatchison, Cpt_Flash)
- Musiqa: OpenGameArt.org mualliflari: Juhani Junkala, Kistol, yd, cynicmusic, Joth, Écrivain

Batafsil ma'lumot `Assets/Art/*/LICENSE.txt` va `Assets/Audio/Music/LICENSE.txt` fayllarida.
