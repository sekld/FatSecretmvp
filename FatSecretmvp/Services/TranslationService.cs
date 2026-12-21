using System.IO;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using BergamotTranslatorSharp;

namespace FatSecretmvp.Services;

public class TranslationService
{
    private static readonly string ModelsFolder = Path.Combine(
        AppContext.BaseDirectory,
        "models2");

    private static readonly Lazy<BlockingService> EnglishToRussian =
        new(() => CreateService("en-ru"));

    private static readonly Lazy<BlockingService> RussianToEnglish =
        new(() => CreateService("ru-en"));

    private static readonly SemaphoreSlim TranslationLock = new(1, 1);

    private static readonly ConcurrentDictionary<string, string> Cache =
        new(StringComparer.Ordinal);

    private static readonly Dictionary<string, string> FoodDictionary =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["chicken breast"] = "куриная грудка",
            ["chicken soup"] = "куриный суп",
            ["chicken"] = "курица",
            ["beef"] = "говядина",
            ["ground beef"] = "говяжий фарш",
            ["pork"] = "свинина",
            ["turkey"] = "индейка",
            ["fish"] = "рыба",
            ["salmon"] = "лосось",
            ["tuna"] = "тунец",
            ["shrimp"] = "креветки",
            ["egg"] = "яйцо",
            ["eggs"] = "яйца",
            ["milk"] = "молоко",
            ["cheese"] = "сыр",
            ["butter"] = "сливочное масло",
            ["cream"] = "сливки",
            ["sour cream"] = "сметана",
            ["yogurt"] = "йогурт",
            ["flour"] = "мука",
            ["sugar"] = "сахар",
            ["salt"] = "соль",
            ["black pepper"] = "чёрный перец",
            ["garlic"] = "чеснок",
            ["onion"] = "лук",
            ["tomato"] = "помидор",
            ["tomatoes"] = "помидоры",
            ["potato"] = "картофель",
            ["potatoes"] = "картофель",
            ["carrot"] = "морковь",
            ["carrots"] = "морковь",
            ["cucumber"] = "огурец",
            ["cucumbers"] = "огурцы",
            ["bell pepper"] = "болгарский перец",
            ["mushrooms"] = "грибы",
            ["mushroom"] = "гриб",
            ["broccoli"] = "брокколи",
            ["spinach"] = "шпинат",
            ["cabbage"] = "капуста",
            ["rice"] = "рис",
            ["pasta"] = "макароны",
            ["noodles"] = "лапша",
            ["oats"] = "овсянка",
            ["oatmeal"] = "овсяная каша",
            ["bread"] = "хлеб",
            ["olive oil"] = "оливковое масло",
            ["vegetable oil"] = "растительное масло",
            ["lemon juice"] = "лимонный сок",
            ["lemon"] = "лимон",
            ["parsley"] = "петрушка",
            ["dill"] = "укроп",
            ["basil"] = "базилик",
            ["fresh vegetables"] = "свежие овощи",
            ["vegetables"] = "овощи",
            ["water"] = "вода",
            ["honey"] = "мёд",
            ["baking powder"] = "разрыхлитель",
            ["vanilla"] = "ваниль",
            ["cinnamon"] = "корица"
        };

    public string LastError { get; private set; } = "";

    public Task<string> TranslateAsync(string text)
    {
        return TranslateCoreAsync(text, true);
    }

    public Task<string> TranslateToEnglishAsync(string text)
    {
        return TranslateCoreAsync(text, false);
    }

    private static BlockingService CreateService(string languagePair)
    {
        string languageFolder = Path.Combine(ModelsFolder, languagePair);

        if (!Directory.Exists(languageFolder))
        {
            throw new DirectoryNotFoundException(
                $"Не найдена папка модели: {languageFolder}");
        }

        string? configPath = Directory.GetFiles(
            languageFolder,
            "config.yml",
            SearchOption.AllDirectories).FirstOrDefault();

        if (configPath == null)
        {
            throw new FileNotFoundException(
                $"Не найден config.yml для модели {languagePair}.");
        }

        return new BlockingService(configPath);
    }

    private async Task<string> TranslateCoreAsync(string text, bool toRussian)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        string direction = toRussian ? "en-ru" : "ru-en";
        string cacheKey = direction + "|" + text;

        if (Cache.TryGetValue(cacheKey, out string? cached))
            return cached;

        await TranslationLock.WaitAsync();

        try
        {
            LastError = "";

            if (Cache.TryGetValue(cacheKey, out cached))
                return cached;

            string translated = await Task.Run(() =>
            {
                BlockingService service = toRussian
                    ? EnglishToRussian.Value
                    : RussianToEnglish.Value;

                return service.Translate(text);
            });

            if (string.IsNullOrWhiteSpace(translated))
            {
                LastError = "Переводчик вернул пустой результат.";
                return text;
            }

            if (toRussian)
            {
                translated = FixFoodTerms(translated);
                translated = FixCookingTranslations(translated);
            }

            Cache.TryAdd(cacheKey, translated);

            return translated;

            Cache.TryAdd(cacheKey, translated);

            return translated;
        }
        catch (Exception ex)
        {
            LastError = "Ошибка встроенного переводчика:\n" + ex.Message;
            return text;
        }
        finally
        {
            TranslationLock.Release();
        }
    }

    private static string FixFoodTerms(string text)
    {
        foreach (var item in FoodDictionary.OrderByDescending(x => x.Key.Length))
        {
            string pattern = $@"(?<![a-zA-Z]){Regex.Escape(item.Key)}(?![a-zA-Z])";

            text = Regex.Replace(
                text,
                pattern,
                item.Value,
                RegexOptions.IgnoreCase);
        }

        return text;
    }
    private static string FixCookingTranslations(string text)
    {
        // Исправляем неправильный перевод cloves of garlic
        text = Regex.Replace(
            text,
            @"чеснок\s+(\d+)\s+гвоздик[а-яё]*",
            "$1 зубчиков чеснока",
            RegexOptions.IgnoreCase);

        text = Regex.Replace(
            text,
            @"(\d+)\s+гвоздик[а-яё]*\s+чеснок[а-яё]*",
            "$1 зубчиков чеснока",
            RegexOptions.IgnoreCase);

        text = Regex.Replace(
            text,
            @"гвоздик[а-яё]*\s+чеснок[а-яё]*",
            "зубчик чеснока",
            RegexOptions.IgnoreCase);

        text = Regex.Replace(
            text,
            @"чесночных\s+гвоздик[а-яё]*",
            "зубчиков чеснока",
            RegexOptions.IgnoreCase);

        return text;
    }
}
