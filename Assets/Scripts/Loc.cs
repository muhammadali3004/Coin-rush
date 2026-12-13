using System;
using System.Collections.Generic;
using UnityEngine;

public enum Lang { UZ, EN, RU }

/// <summary>
/// Tiny localization: the Uzbek text is the key, English and Russian are looked up from it.
/// A missing translation falls back to Uzbek. Format strings use {0}, {1}.
/// </summary>
public static class Loc
{
    public static event Action Changed;

    public static Lang Current
    {
        get => (Lang)Mathf.Clamp(PlayerPrefs.GetInt("CR.lang", 0), 0, 2);
        set
        {
            PlayerPrefs.SetInt("CR.lang", (int)value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static string T(string uz)
    {
        if (string.IsNullOrEmpty(uz) || Current == Lang.UZ) return uz;
        return Table.TryGetValue(uz, out var tr) ? tr[(int)Current - 1] : uz;
    }

    /// <summary>True if text is the key in any language.</summary>
    public static bool IsAnyOf(string uz, string text)
    {
        if (text == uz) return true;
        return Table.TryGetValue(uz, out var tr) && (text == tr[0] || text == tr[1]);
    }

    public static string F(string uzFormat, params object[] args) => string.Format(T(uzFormat), args);

    // uz → { en, ru }
    static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        // ----- menu and common -----
        { "Yugur • Ter • Sakra", new[] { "Run • Collect • Jump", "Беги • Собирай • Прыгай" } },
        { "BOSHLASH", new[] { "PLAY", "ИГРАТЬ" } },
        { "PERSONAJLAR", new[] { "CHARACTERS", "ПЕРСОНАЖИ" } },
        { "KUCHLAR", new[] { "POWER-UPS", "УСИЛЕНИЯ" } },
        { "VAZIFALAR", new[] { "TASKS", "ЗАДАНИЯ" } },
        { "REYTING", new[] { "RANKING", "РЕЙТИНГ" } },
        { "SOZLAMALAR", new[] { "SETTINGS", "НАСТРОЙКИ" } },
        { "ORQAGA", new[] { "BACK", "НАЗАД" } },
        { "DAVOM ETISH", new[] { "CONTINUE", "ПРОДОЛЖИТЬ" } },
        { "MENYU", new[] { "MENU", "МЕНЮ" } },
        { "Xush kelibsiz!", new[] { "Welcome!", "Добро пожаловать!" } },
        { "Ismingizni kiriting", new[] { "Enter your name", "Введите имя" } },
        { "Masalan: Ali", new[] { "e.g. Ali", "Например: Али" } },
        { "Ism 2 dan 14 tagacha harf bo'lsin", new[] { "The name must be 2 to 14 letters", "Имя должно быть от 2 до 14 букв" } },
        { "DARAJA {0}", new[] { "LEVEL {0}", "УРОВЕНЬ {0}" } },
        { "Rekord: {0}   •   Eng uzoq: {1} m", new[] { "Best: {0}   •   Farthest: {1} m", "Рекорд: {0}   •   Дальше всего: {1} м" } },
        { "Birinchi yugurishingizga omad!", new[] { "Good luck on your first run!", "Удачи в первом забеге!" } },
        { "Teging — sakrash   •   Pastga suring — sirpanish   •   Ikki marta teging — qo'sh sakrash",
            new[] { "Tap — jump   •   Swipe down — slide   •   Tap twice — double jump", "Нажми — прыжок   •   Свайп вниз — подкат   •   Два нажатия — двойной прыжок" } },

        // ----- settings -----
        { "Ovoz", new[] { "Sound", "Звук" } },
        { "Musiqa", new[] { "Music", "Музыка" } },
        { "Tebranish", new[] { "Vibration", "Вибрация" } },
        { "YONIQ", new[] { "ON", "ВКЛ" } },
        { "O'CHIQ", new[] { "OFF", "ВЫКЛ" } },
        { "Musiqa turi", new[] { "Music style", "Стиль музыки" } },
        { "Avtomatik", new[] { "Auto (by world)", "Авто (по миру)" } },
        { "Sokin", new[] { "Calm", "Спокойная" } },
        { "Quvnoq", new[] { "Cheerful", "Весёлая" } },
        { "Yozgi", new[] { "Summer", "Летняя" } },
        { "Kuzgi", new[] { "Autumn", "Осенняя" } },
        { "Sharqona", new[] { "Oriental", "Восточная" } },
        { "Ertak", new[] { "Fairy tale", "Сказочная" } },
        { "Sirli", new[] { "Mysterious", "Таинственная" } },
        { "Shiddatli", new[] { "Intense", "Энергичная" } },
        { "Til", new[] { "Language", "Язык" } },
        { "Ismni o'zgartirish", new[] { "Change name", "Сменить имя" } },
        { "Progressni o'chirish", new[] { "Reset progress", "Сбросить прогресс" } },
        { "Rostdan o'chirilsinmi? Yana bosing", new[] { "Really reset? Tap again", "Точно сбросить? Нажмите ещё раз" } },

        // ----- worlds -----
        { "DUNYONI TANLANG", new[] { "CHOOSE A WORLD", "ВЫБЕРИТЕ МИР" } },
        { "FASLLAR  •  bepul", new[] { "SEASONS  •  free", "СЕЗОНЫ  •  бесплатно" } },
        { "ZONALAR  •  tanga bilan, ko'proq tanga", new[] { "ZONES  •  for coins, more coins", "ЗОНЫ  •  за монеты, больше монет" } },
        { "Fasllar bepul. Zonalar tanga bilan ochiladi va ko'proq tanga beradi.",
            new[] { "Seasons are free. Zones are unlocked with coins and give more coins.", "Сезоны бесплатны. Зоны открываются за монеты и дают больше монет." } },
        { "{0} tanga", new[] { "{0} coins", "{0} монет" } },
        { "{0} ochildi!", new[] { "{0} unlocked!", "{0}: открыто!" } },
        { "Bosib o'ynang.", new[] { "Tap to play.", "Нажмите, чтобы играть." } },
        { "{0} uchun yana <color=#FFD23F>{1} tanga</color> kerak.", new[] { "You need <color=#FFD23F>{1} more coins</color> for {0}.", "Для «{0}» нужно ещё <color=#FFD23F>{1} монет</color>." } },
        { "{0} bonus", new[] { "{0} bonus", "бонус {0}" } },
        { "Qish", new[] { "Winter", "Зима" } },
        { "Bahor", new[] { "Spring", "Весна" } },
        { "Yoz", new[] { "Summer", "Лето" } },
        { "Kuz", new[] { "Autumn", "Осень" } },
        { "Oltin cho'l", new[] { "Golden Desert", "Золотая пустыня" } },
        { "Qo'ziqorin vodiysi", new[] { "Mushroom Valley", "Грибная долина" } },
        { "Tungi qal'a", new[] { "Night Castle", "Ночной замок" } },
        { "Vulqon", new[] { "Volcano", "Вулкан" } },
        { "Qorli o'rmon", new[] { "Snowy forest", "Снежный лес" } },
        { "Gullagan vodiy", new[] { "Blooming valley", "Цветущая долина" } },
        { "Archazor", new[] { "Pine forest", "Сосновый лес" } },
        { "Oltin o'rmon", new[] { "Golden forest", "Золотой лес" } },
        { "Tanga x1.25", new[] { "Coins x1.25", "Монеты x1.25" } },
        { "Tanga x1.5", new[] { "Coins x1.5", "Монеты x1.5" } },
        { "Tanga x1.75", new[] { "Coins x1.75", "Монеты x1.75" } },
        { "Tanga x2", new[] { "Coins x2", "Монеты x2" } },

        // ----- shop -----
        { "Qalqon: <b>{0}</b> ta", new[] { "Shields: <b>{0}</b>", "Щиты: <b>{0}</b>" } },
        { "yugurish boshida yoqiladi", new[] { "turns on when a run starts", "включается в начале забега" } },
        { "+1 QALQON: 100", new[] { "+1 SHIELD: 100", "+1 ЩИТ: 100" } },
        { "TANLANGAN", new[] { "SELECTED", "ВЫБРАН" } },
        { "Ochiq", new[] { "Unlocked", "Открыт" } },
        { "TANLASH", new[] { "SELECT", "ВЫБРАТЬ" } },
        { "SOTIB OLISH: {0}", new[] { "BUY: {0}", "КУПИТЬ: {0}" } },
        { "YETMAYDI: {0} tanga", new[] { "NEED {0} MORE COINS", "НЕ ХВАТАЕТ: {0}" } },

        // ----- run -----
        { "Ochko: {0}", new[] { "Score: {0}", "Очки: {0}" } },
        { "KOMBO {0}", new[] { "COMBO {0}", "КОМБО {0}" } },
        { "{0}-BOSQICH", new[] { "STAGE {0}", "ЭТАП {0}" } },
        { "Tezlik oshdi!", new[] { "Speed up!", "Скорость выше!" } },
        { "MAGNIT!", new[] { "MAGNET!", "МАГНИТ!" } },
        { "QALQON!", new[] { "SHIELD!", "ЩИТ!" } },
        { "x2 TANGA!", new[] { "x2 COINS!", "x2 МОНЕТЫ!" } },
        { "RAKETA!", new[] { "ROCKET!", "РАКЕТА!" } },
        { "SUPER SAKRASH!", new[] { "SUPER JUMP!", "СУПЕРПРЫЖОК!" } },
        { "OSMON YO'LI!", new[] { "SKY ROAD!", "НЕБЕСНЫЙ ПУТЬ!" } },
        { "YERGA QAYTISH", new[] { "BACK TO EARTH", "НАЗАД НА ЗЕМЛЮ" } },
        { "Pastga tushmang!", new[] { "Don't fall down!", "Не падай вниз!" } },
        { "Endi tushsangiz bo'ladi", new[] { "You can drop down now", "Теперь можно спуститься" } },
        { "PAUZA", new[] { "PAUSE", "ПАУЗА" } },
        { "QAYTA BOSHLASH", new[] { "RESTART", "ЗАНОВО" } },
        { "DAVOM ETASIZMI?", new[] { "CONTINUE?", "ПРОДОЛЖИТЬ?" } },
        { "DAVOM ETISH: {0}", new[] { "CONTINUE: {0}", "ПРОДОЛЖИТЬ: {0}" } },
        { "YO'Q, RAHMAT", new[] { "NO, THANKS", "НЕТ, СПАСИБО" } },

        // ----- game over -----
        { "YANGI REKORD!", new[] { "NEW RECORD!", "НОВЫЙ РЕКОРД!" } },
        { "OSMONDAN YIQILDINGIZ", new[] { "YOU FELL FROM THE SKY", "ВЫ УПАЛИ С НЕБА" } },
        { "O'YIN TUGADI", new[] { "GAME OVER", "ИГРА ОКОНЧЕНА" } },
        { "QAYTA O'YNASH", new[] { "PLAY AGAIN", "ИГРАТЬ СНОВА" } },
        { "Masofa", new[] { "Distance", "Дистанция" } },
        { "Tangalar", new[] { "Coins", "Монеты" } },
        { "Ochko", new[] { "Score", "Очки" } },
        { "Rekord", new[] { "Best", "Рекорд" } },
        { "Eng katta kombo", new[] { "Best combo", "Лучшее комбо" } },
        { "Reytingda {0}-o'rin!", new[] { "#{0} in the ranking!", "{0}-е место в рейтинге!" } },
        { "YANGI DARAJA: {0}!  +{1} tanga", new[] { "NEW LEVEL: {0}!  +{1} coins", "НОВЫЙ УРОВЕНЬ: {0}!  +{1} монет" } },

        // ----- tasks -----
        { "KUNLIK SOVG'A", new[] { "DAILY GIFT", "ЕЖЕДНЕВНЫЙ ПОДАРОК" } },
        { "BUGUNGI VAZIFALAR", new[] { "TODAY'S TASKS", "ЗАДАНИЯ НА СЕГОДНЯ" } },
        { "YUTUQLAR", new[] { "ACHIEVEMENTS", "ДОСТИЖЕНИЯ" } },
        { "{0}-kun", new[] { "Day {0}", "День {0}" } },
        { "OLISH +{0}", new[] { "CLAIM +{0}", "ЗАБРАТЬ +{0}" } },
        { "Ertaga qayting", new[] { "Come back tomorrow", "Приходите завтра" } },
        { "Bajarildi", new[] { "Done", "Выполнено" } },
        { "OLINDI", new[] { "CLAIMED", "ПОЛУЧЕНО" } },
        { "Bugun jami 1 500 m yugur", new[] { "Run 1,500 m today", "Пробеги 1 500 м за день" } },
        { "Bitta yugurishda 600 m", new[] { "600 m in one run", "600 м за один забег" } },
        { "Bugun 150 ta tanga ter", new[] { "Collect 150 coins today", "Собери 150 монет за день" } },
        { "Bitta yugurishda 60 tanga", new[] { "60 coins in one run", "60 монет за один забег" } },
        { "80 marta sakra", new[] { "Jump 80 times", "Прыгни 80 раз" } },
        { "25 marta sirpanib o't", new[] { "Slide 25 times", "Сделай 25 подкатов" } },
        { "5 ta olmos ter", new[] { "Collect 5 gems", "Собери 5 кристаллов" } },
        { "4 ta kuch (bonus) ol", new[] { "Pick up 4 power-ups", "Возьми 4 усиления" } },
        { "5 marta o'yna", new[] { "Play 5 times", "Сыграй 5 раз" } },
        { "30 lik kombo yig'", new[] { "Get a 30 combo", "Сделай комбо 30" } },
        { "Birinchi qadam", new[] { "First step", "Первый шаг" } },
        { "1 marta o'yna", new[] { "Play once", "Сыграй 1 раз" } },
        { "Ming metr", new[] { "Thousand meters", "Тысяча метров" } },
        { "Bitta yugurishda 1 000 m", new[] { "1,000 m in one run", "1 000 м за забег" } },
        { "Marafonchi", new[] { "Marathoner", "Марафонец" } },
        { "Bitta yugurishda 3 000 m", new[] { "3,000 m in one run", "3 000 м за забег" } },
        { "Tanga ovchisi", new[] { "Coin hunter", "Охотник за монетами" } },
        { "Jami 1 000 tanga ter", new[] { "Collect 1,000 coins", "Собери 1 000 монет" } },
        { "Boy-badavlat", new[] { "Rich", "Богач" } },
        { "Jami 10 000 tanga ter", new[] { "Collect 10,000 coins", "Собери 10 000 монет" } },
        { "Sakrovchi", new[] { "Jumper", "Прыгун" } },
        { "Jami 500 marta sakra", new[] { "Jump 500 times", "Прыгни 500 раз" } },
        { "Kombo ustasi", new[] { "Combo master", "Мастер комбо" } },
        { "50 lik kombo yig'", new[] { "Get a 50 combo", "Сделай комбо 50" } },
        { "Jamoa", new[] { "Team", "Команда" } },
        { "3 ta personaj och", new[] { "Unlock 3 characters", "Открой 3 персонажа" } },
        { "Sayyoh", new[] { "Traveler", "Путешественник" } },
        { "Barcha 8 dunyoni och", new[] { "Unlock all 8 worlds", "Открой все 8 миров" } },
        { "Tajribali", new[] { "Experienced", "Опытный" } },
        { "10-darajaga chiq", new[] { "Reach level 10", "Достигни 10 уровня" } },

        // ----- upgrades -----
        { "KUCHLARNI YAXSHILASH", new[] { "UPGRADE POWER-UPS", "УЛУЧШЕНИЕ УСИЛЕНИЙ" } },
        { "Magnit", new[] { "Magnet", "Магнит" } },
        { "Qalqon", new[] { "Shield", "Щит" } },
        { "x2 Tanga", new[] { "x2 Coins", "x2 Монеты" } },
        { "Raketa", new[] { "Rocket", "Ракета" } },
        { "Super sakrash", new[] { "Super jump", "Суперпрыжок" } },
        { "Osmon yo'li", new[] { "Sky road", "Небесный путь" } },
        { "Tangalarni o'ziga tortadi", new[] { "Pulls coins to you", "Притягивает монеты" } },
        { "Bitta urilishdan saqlaydi", new[] { "Saves you from one hit", "Спасает от одного удара" } },
        { "Har bir tanga ikki baravar", new[] { "Every coin counts double", "Каждая монета вдвойне" } },
        { "Osmonda uchib, tanga teradi", new[] { "Fly and collect coins", "Полёт и сбор монет" } },
        { "Balandroq va 3 marta sakrash", new[] { "Higher, triple jump", "Выше, тройной прыжок" } },
        { "{0} soniya", new[] { "{0} sec", "{0} сек" } },
        { "MAKSIMAL", new[] { "MAX", "МАКС" } },
        { "YAXSHILASH: {0}", new[] { "UPGRADE: {0}", "УЛУЧШИТЬ: {0}" } },

        // ----- chase, abilities, weather -----
        { "Quvlovchi", new[] { "Chaser", "Погоня" } },
        { "QUVLOVCHI!", new[] { "THE CHASE!", "ПОГОНЯ!" } },
        { "ARILAR YAQIN!", new[] { "BEES ARE CLOSE!", "ПЧЁЛЫ РЯДОМ!" } },
        { "QUTULDINGIZ!", new[] { "YOU ESCAPED!", "ВЫ УБЕЖАЛИ!" } },
        { "Ari to'dasi ortingizda! 2 marta urilmang", new[] { "A bee swarm is behind you! Don't get hit twice", "За вами рой пчёл! Не ударьтесь дважды" } },
        { "Yana urilsangiz ushlaydi", new[] { "One more hit and they get you", "Ещё удар — и вас поймают" } },
        { "+{0} tanga", new[] { "+{0} coins", "+{0} монет" } },
        { "ARILAR YETIB OLDI!", new[] { "THE BEES GOT YOU!", "ПЧЁЛЫ ДОГНАЛИ!" } },
        { "BEPUL", new[] { "FREE", "БЕСПЛАТНО" } },
        { "Qobiliyat", new[] { "Ability", "Способность" } },
        { "Tangalar +10%", new[] { "Coins +10%", "Монеты +10%" } },
        { "Magnit 40% uzoqroq", new[] { "Magnet lasts 40% longer", "Магнит на 40% дольше" } },
        { "Har o'yin qalqon bilan boshlanadi", new[] { "Every run starts with a shield", "Каждый забег начинается со щитом" } },
        { "10% balandroq sakraydi", new[] { "Jumps 10% higher", "Прыгает на 10% выше" } },
        { "Barcha kuchlar 20% uzoqroq", new[] { "All power-ups last 20% longer", "Все усиления на 20% дольше" } },
        { "Birinchi tirilish bepul", new[] { "First revive is free", "Первое воскрешение бесплатно" } },
        { "Ochiq havo", new[] { "Clear sky", "Ясно" } },
        { "Yomg'ir", new[] { "Rain", "Дождь" } },
        { "Momaqaldiroq", new[] { "Thunderstorm", "Гроза" } },
        { "Tuman", new[] { "Fog", "Туман" } },

        { "Shamol", new[] { "Wind", "Ветер" } },
        { "Jazirama", new[] { "Heat wave", "Жара" } },
        { "Orqa shamol! Tezlashasiz", new[] { "Tailwind! You speed up", "Попутный ветер! Быстрее" } },
        { "Qarshi shamol! Sekinlashasiz", new[] { "Headwind! You slow down", "Встречный ветер! Медленнее" } },

        { "Qorli kech", new[] { "Snowy evening", "Снежный вечер" } },
        { "Bahor sarguzashti", new[] { "Spring adventure", "Весеннее приключение" } },
        { "Yozgi yugurish", new[] { "Summer run", "Летний забег" } },
        { "Kuzgi yo'l", new[] { "Autumn road", "Осенняя дорога" } },
        { "Karvon", new[] { "Caravan", "Караван" } },
        { "Sirli tun", new[] { "Mysterious night", "Таинственная ночь" } },
        { "Vulqon jangi", new[] { "Volcano battle", "Битва у вулкана" } },
        { "Bossa", new[] { "Bossa", "Босса" } },
        { "Karnaval", new[] { "Carnival", "Карнавал" } },

        // ----- ranking -----
        { "Shu telefondagi eng yaxshi 10 natija", new[] { "Top 10 results on this phone", "10 лучших результатов на этом телефоне" } },
        { "Hali natija yo'q. Birinchi yugurishdan keyin shu yerda chiqadi!", new[] { "No results yet. They show up here after your first run!", "Пока нет результатов. Они появятся после первого забега!" } },
    };
}
