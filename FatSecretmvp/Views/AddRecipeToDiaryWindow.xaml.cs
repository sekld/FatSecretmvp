using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;

namespace FatSecretmvp.Views;

public partial class AddRecipeToDiaryWindow : Window
{
    private readonly DatabaseService _database;
    private readonly Recipe _recipe;
    private readonly List<RecipeIngredient> _ingredients;

    private double _totalCalories;
    private double _totalProtein;
    private double _totalFat;
    private double _totalCarbs;

    public AddRecipeToDiaryWindow(
        DatabaseService database, Recipe recipe)
    {
        InitializeComponent();

        _database = database;
        _recipe = recipe;

        _ingredients =
            JsonSerializer.Deserialize<List<RecipeIngredient>>(
                recipe.ItemsJson) ?? new List<RecipeIngredient>();

        _totalCalories = _ingredients.Sum(i => i.Calories);
        _totalProtein = _ingredients.Sum(i => i.Protein);
        _totalFat = _ingredients.Sum(i => i.Fat);
        _totalCarbs = _ingredients.Sum(i => i.Carbs);

        RecipeNameText.Text = recipe.Name;

        ServingsBox.TextChanged += ServingsBox_TextChanged;

        UpdateNutrition();
    }

    private void ServingsBox_TextChanged(
        object sender, TextChangedEventArgs e)
    {
        UpdateNutrition();
    }

    private void UpdateNutrition()
    {
        if (!double.TryParse(
            ServingsBox.Text,
            NumberStyles.Number,
            CultureInfo.CurrentCulture,
            out double servings) || servings <= 0)
        {
            NutritionText.Text = "Введите корректное количество порций.";
            return;
        }

        NutritionText.Text =
            $"Калории: {_totalCalories * servings:0.#} ккал\n" +
            $"Белки: {_totalProtein * servings:0.#} г\n" +
            $"Жиры: {_totalFat * servings:0.#} г\n" +
            $"Углеводы: {_totalCarbs * servings:0.#} г";
    }
    private async Task<List<string>> CheckRecipeRestrictionsAsync(
    RestrictionProfile profile)
    {
        List<string> warnings = new();

        List<string> allergies = ReadRestrictionList(profile.AllergiesJson);
        List<string> intolerances = ReadRestrictionList(profile.IntolerancesJson);
        List<string> excluded = ReadRestrictionList(profile.ExcludeProductsJson);
        List<string> disliked = ReadRestrictionList(profile.DislikedProductsJson);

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

        foreach (RecipeIngredient ingredient in _ingredients)
        {
            Product? product = await _database.GetProductByIdAsync(ingredient.ProductId);

            string productName = product?.Name ?? ingredient.Name;
            string searchText = productName.ToLowerInvariant();

            foreach (string allergy in allergies)
            {
                if (keywords.TryGetValue(allergy, out string[]? words) &&
                    words.Any(word => searchText.Contains(word)))
                {
                    warnings.Add(
                        $"Возможный аллерген «{allergy}»: {productName}");
                }
            }

            foreach (string intolerance in intolerances)
            {
                if (keywords.TryGetValue(intolerance, out string[]? words) &&
                    words.Any(word => searchText.Contains(word)))
                {
                    warnings.Add(
                        $"Возможная непереносимость «{intolerance}»: {productName}");
                }
            }

            foreach (string word in excluded.Concat(disliked))
            {
                if (!string.IsNullOrWhiteSpace(word) &&
                    searchText.Contains(word.Trim().ToLowerInvariant()))
                {
                    warnings.Add($"Нежелательный продукт: {productName}");
                }
            }
        }

        return warnings.Distinct().ToList();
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
    private async void AddToDiary_Click(
    object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(
            ServingsBox.Text,
            NumberStyles.Number,
            CultureInfo.CurrentCulture,
            out double servings) || servings <= 0)
        {
            MessageBox.Show("Введите корректное количество порций.");
            return;
        }

        if (MealBox.SelectedItem is not ComboBoxItem selectedMeal)
        {
            MessageBox.Show("Выберите приём пищи.");
            return;
        }

        double totalGrams = _recipe.TotalGrams * servings;

        if (totalGrams <= 0)
        {
            MessageBox.Show("У рецепта некорректный общий вес.");
            return;
        }

        try
        {
            RestrictionProfile? profile =
                await _database.GetRestrictionProfileAsync();

            if (profile != null)
            {
                List<string> warnings =
                    await CheckRecipeRestrictionsAsync(profile);

                if (warnings.Count > 0)
                {
                    string message =
                        "В составе рецепта найдены возможные нарушения:\n\n" +
                        string.Join("\n", warnings) +
                        "\n\nВсё равно добавить рецепт?";

                    MessageBoxResult answer = MessageBox.Show(
                        message,
                        "Проверка ограничений",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (answer != MessageBoxResult.Yes)
                        return;
                }
            }

            Product recipeProduct = new()
            {
                Name = _recipe.Name,
                Brand = "Мой рецепт",
                Source = "recipe",
                Kcal100 = _totalCalories / _recipe.TotalGrams * 100,
                Protein100 = _totalProtein / _recipe.TotalGrams * 100,
                Fat100 = _totalFat / _recipe.TotalGrams * 100,
                Carbs100 = _totalCarbs / _recipe.TotalGrams * 100
            };

            await _database.AddProductAsync(recipeProduct);

            DiaryEntry entry = new()
            {
                ProductId = recipeProduct.Id,
                Date = DateTime.Today,
                MealType = selectedMeal.Tag?.ToString() ?? "breakfast",
                Grams = totalGrams,
                Calories = _totalCalories * servings,
                Protein = _totalProtein * servings,
                Fat = _totalFat * servings,
                Carbs = _totalCarbs * servings
            };

            await _database.AddDiaryEntryAsync(entry);

            MessageBox.Show("Рецепт добавлен в дневник!");

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка добавления: " + ex.Message);
        }
    }
}

