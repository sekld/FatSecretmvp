using System.Text.Json;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;

namespace FatSecretmvp.Views;

public partial class AddToDiaryWindow : Window
{
    private readonly DateTime _selectedDate;
    private readonly DatabaseService _database;
    private readonly Product _product;

    public AddToDiaryWindow( DatabaseService database, Product product, DateTime? selectedDate = null)
    {
        InitializeComponent();

        _database = database;
        _product = product;
        _selectedDate = (selectedDate ?? DateTime.Today).Date;

        ProductNameText.Text = product.Name;
        GramsBox.Text = "100";

        GramsBox.TextChanged += GramsBox_TextChanged;

        CalculateNutrition();
    }
    private List<string> ReadRestrictionList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new List<string>();

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json)
                   ?? new List<string>();
        }
        catch
        {
            return new List<string>();
        }
    }

    private List<string> CheckProductRestrictions(RestrictionProfile profile)
    {
        List<string> warnings = new();

        string productText = $"{_product.Name} {_product.Brand}".ToLowerInvariant();

        Dictionary<string, string[]> keywords = new()
        {
            ["Молоко"] = new[] { "молок", "сыр", "сливк", "творог", "йогурт", "казеин", "сыворот" },
            ["Орехи"] = new[] { "орех", "арахис", "миндал", "фундук", "грецк", "кешью", "фисташ" },
            ["Яйца"] = new[] { "яйц", "меланж" },
            ["Рыба"] = new[] { "рыб", "лосос", "тунец", "треск", "сельд" },
            ["Морепродукты"] = new[] { "кревет", "мид", "кальмар", "краб", "устриц" },
            ["Соя"] = new[] { "соя", "соев" },
            ["Пшеница"] = new[] { "пшениц", "пшеничн" },
            ["Лактоза"] = new[] { "молок", "сливк", "лактоз", "сыворот" },
            ["Глютен"] = new[] { "глютен", "пшениц", "рожь", "ячмен", "солод" },
            ["Фруктоза"] = new[] { "фруктоз" }
        };

        void CheckTags(string? json, string sectionName)
        {
            foreach (string restriction in ReadRestrictionList(json))
            {
                if (keywords.TryGetValue(restriction, out string[]? words) &&
                    words.Any(word => productText.Contains(word)))
                {
                    warnings.Add($"{sectionName}: {restriction}");
                }
            }
        }

        CheckTags(profile.AllergiesJson, "Аллергия");
        CheckTags(profile.IntolerancesJson, "Непереносимость");

        foreach (string excluded in ReadRestrictionList(profile.ExcludeProductsJson))
        {
            if (productText.Contains(excluded.ToLowerInvariant()))
                warnings.Add($"Исключённый продукт: {excluded}");
        }

        foreach (string disliked in ReadRestrictionList(profile.DislikedProductsJson))
        {
            if (productText.Contains(disliked.ToLowerInvariant()))
                warnings.Add($"Нелюбимый продукт: {disliked}");
        }

        return warnings.Distinct().ToList();
    }
    private void GramsBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        CalculateNutrition();
    }

    private void CalculateNutrition()
    {
        if (!double.TryParse(
            GramsBox.Text,
            NumberStyles.Number,
            CultureInfo.CurrentCulture,
            out double grams) || grams < 0)
        {
            CaloriesText.Text = "Калории: 0 ккал";
            ProteinText.Text = "Белки: 0 г";
            FatText.Text = "Жиры: 0 г";
            CarbsText.Text = "Углеводы: 0 г";
            return;
        }

        double multiplier = grams / 100;

        CaloriesText.Text = $"Калории: {_product.Kcal100 * multiplier:0.#} ккал";
        ProteinText.Text = $"Белки: {_product.Protein100 * multiplier:0.#} г";
        FatText.Text = $"Жиры: {_product.Fat100 * multiplier:0.#} г";
        CarbsText.Text = $"Углеводы: {_product.Carbs100 * multiplier:0.#} г";
    }


    private async void AddToDiary_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(
            GramsBox.Text,
            NumberStyles.Number,
            CultureInfo.CurrentCulture,
            out double grams) || grams <= 0)
        {
            MessageBox.Show("Введите корректное количество граммов.");
            return;
        }

        ComboBoxItem? selectedMeal = MealBox.SelectedItem as ComboBoxItem;

        if (selectedMeal == null)
        {
            MessageBox.Show("Выберите приём пищи.");
            return;
        }

        try
        {
            RestrictionProfile? profile =
                await _database.GetRestrictionProfileAsync();

            if (profile != null)
            {
                List<string> warnings = CheckProductRestrictions(profile);

                if (warnings.Count > 0)
                {
                    string message =
                        $"Внимание! Возможное нарушение ограничений:\n\n" +
                        string.Join("\n", warnings) +
                        "\n\nВы уверены, что хотите добавить этот продукт?";

                    MessageBoxResult answer = MessageBox.Show(
                        message,
                        "Проверка питания",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (answer != MessageBoxResult.Yes)
                        return;
                }
            }

            Product savedProduct =
                await _database.GetOrAddProductAsync(_product);

            double multiplier = grams / 100;

            DiaryEntry entry = new DiaryEntry
            {
                ProductId = savedProduct.Id,
                Date = _selectedDate,
                MealType = selectedMeal.Tag?.ToString() ?? "breakfast",
                Grams = grams,
                Calories = savedProduct.Kcal100 * multiplier,
                Protein = savedProduct.Protein100 * multiplier,
                Fat = savedProduct.Fat100 * multiplier,
                Carbs = savedProduct.Carbs100 * multiplier
            };

            await _database.AddDiaryEntryAsync(entry);

            MessageBox.Show("Продукт добавлен в дневник!");
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка сохранения: " + ex.Message);
        }
    }
}
