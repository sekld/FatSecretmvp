using System.Text.Json;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Services;
using FatSecretmvp.Services.Recipes;
using FatSecretmvp.Models;

namespace FatSecretmvp.Views;

public partial class MealPlanWindow : Window
{
    private readonly TranslationService _translationService = new();
    private readonly DatabaseService _database;
    private NutritionResult? _dailyNorm;

    public MealPlanWindow(DatabaseService database)
    {
        InitializeComponent();

        _database = database;

        BreakfastDesiredServingsBox.TextChanged += (s, e) =>
            RecalculateMeal(BreakfastIngredientsPanel,
                BreakfastDesiredServingsBox, BreakfastNutritionText);

        LunchDesiredServingsBox.TextChanged += (s, e) =>
            RecalculateMeal(LunchIngredientsPanel,
                LunchDesiredServingsBox, LunchNutritionText);

        DinnerDesiredServingsBox.TextChanged += (s, e) =>
            RecalculateMeal(DinnerIngredientsPanel,
                DinnerDesiredServingsBox, DinnerNutritionText);

        SnackDesiredServingsBox.TextChanged += (s, e) =>
            RecalculateMeal(SnackIngredientsPanel,
                SnackDesiredServingsBox, SnackNutritionText);

        Loaded += async (sender, e) =>
        {
            await LoadNutritionAsync();
            await LoadFavoriteMealsAsync();
        };
    }

    private async Task LoadNutritionAsync()
    {
        try
        {
            var profile = await _database.GetProfileAsync();

            if (profile == null)
            {
                MessageBox.Show("Сначала заполните профиль.");
                return;
            }

            var nutrition = NutritionCalculator.Calculate(profile);
            _dailyNorm = nutrition;

            CaloriesText.Text = $"{nutrition.Calories:0} ккал";
            ProteinText.Text = $"{nutrition.Protein:0} г";
            FatText.Text = $"{nutrition.Fat:0} г";
            CarbsText.Text = $"{nutrition.Carbs:0} г";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить норму питания: {ex.Message}");
        }
    }

    private async Task LoadFavoriteMealsAsync()
    {
        try
        {
            var favorites = await _database.GetFavoriteRecipesAsync();
            FavoritesPanel.Children.Clear();

            foreach (var favorite in favorites)
            {
                if (string.IsNullOrWhiteSpace(favorite.MealJson))
                    continue;

                try
                {
                    var meal = JsonSerializer.Deserialize<TheMealDbMeal>(
                        favorite.MealJson);

                    if (meal == null || string.IsNullOrWhiteSpace(meal.Name))
                        continue;

                    StackPanel row = new()
                    {
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(0, 5, 0, 5)
                    };

                    string translatedMealName =
                        await _translationService.TranslateAsync(meal.Name);

                    CheckBox checkBox = new()
                    {
                        Content = translatedMealName,
                        Tag = meal,
                        Width = 250,
                        VerticalAlignment = VerticalAlignment.Center,
                        FontSize = 14
                    };

                    ComboBox categoryBox = new()
                    {
                        Width = 160,
                        Height = 40,
                        Margin = new Thickness(12, 0, 0, 0),
                        ItemsSource = new[]
                        {
                            "Автоматически",
                            "Завтрак",
                            "Обед",
                            "Ужин",
                            "Перекус"
                        },
                        SelectedIndex = 0
                    };

                    row.Children.Add(checkBox);
                    row.Children.Add(categoryBox);
                    FavoritesPanel.Children.Add(row);
                }
                catch
                {
                    // Пропускаем повреждённую запись.
                }
            }

            if (FavoritesPanel.Children.Count == 0)
            {
                FavoritesPanel.Children.Add(new TextBlock
                {
                    Text = "В избранном пока нет рецептов.",
                    Foreground = System.Windows.Media.Brushes.Gray
                });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить избранное: {ex.Message}");
        }
    }

    private async void GenerateMenu_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            List<(TheMealDbMeal Meal, string Category)> selectedMeals = new();

            foreach (var row in FavoritesPanel.Children.OfType<StackPanel>())
            {
                var checkBox = row.Children.OfType<CheckBox>().FirstOrDefault();
                var categoryBox = row.Children.OfType<ComboBox>().FirstOrDefault();

                if (checkBox?.IsChecked != true ||
                    checkBox.Tag is not TheMealDbMeal meal)
                    continue;

                string category =
                    categoryBox?.SelectedItem?.ToString() ?? "Автоматически";

                selectedMeals.Add((meal, category));
            }

            if (selectedMeals.Count != 4)
            {
                MessageBox.Show("Выберите ровно четыре блюда для составления меню.");
                return;
            }

            string[] requiredCategories =
            {
                "Завтрак", "Обед", "Ужин", "Перекус"
            };

            Dictionary<string, TheMealDbMeal> assignedMeals = new();
            List<TheMealDbMeal> automaticMeals = new();

            foreach (var item in selectedMeals)
            {
                if (item.Category == "Автоматически")
                {
                    automaticMeals.Add(item.Meal);
                    continue;
                }

                if (!requiredCategories.Contains(item.Category))
                {
                    MessageBox.Show("Выбрана неизвестная категория.");
                    return;
                }

                if (assignedMeals.ContainsKey(item.Category))
                {
                    MessageBox.Show(
                        $"Для категории «{item.Category}» выбрано несколько блюд.");
                    return;
                }

                assignedMeals[item.Category] = item.Meal;
            }

            foreach (var meal in automaticMeals)
            {
                string preferredCategory = ClassifyMeal(meal);

                if (!assignedMeals.ContainsKey(preferredCategory))
                {
                    assignedMeals[preferredCategory] = meal;
                }
                else
                {
                    string? freeCategory = requiredCategories.FirstOrDefault(
                        category => !assignedMeals.ContainsKey(category));

                    if (freeCategory == null)
                    {
                        MessageBox.Show("Не удалось распределить все блюда.");
                        return;
                    }

                    assignedMeals[freeCategory] = meal;
                }
            }

            foreach (string category in requiredCategories)
            {
                if (!assignedMeals.ContainsKey(category))
                {
                    MessageBox.Show(
                        $"Не выбрано блюдо для категории «{category}».");
                    return;
                }
            }

            var products = await _database.GetProductsAsync();

            BreakfastText.Text = await _translationService.TranslateAsync(
                assignedMeals["Завтрак"].Name);

            DisplayIngredients(
                assignedMeals["Завтрак"],
                MatchIngredients(assignedMeals["Завтрак"], products),
                BreakfastIngredientsPanel,
                BreakfastNutritionText,
                BreakfastDesiredServingsBox);

            LunchText.Text = await _translationService.TranslateAsync(
                assignedMeals["Обед"].Name);

            DisplayIngredients(
                assignedMeals["Обед"],
                MatchIngredients(assignedMeals["Обед"], products),
                LunchIngredientsPanel,
                LunchNutritionText,
                LunchDesiredServingsBox);

            DinnerText.Text = await _translationService.TranslateAsync(
                assignedMeals["Ужин"].Name);

            DisplayIngredients(
                assignedMeals["Ужин"],
                MatchIngredients(assignedMeals["Ужин"], products),
                DinnerIngredientsPanel,
                DinnerNutritionText,
                DinnerDesiredServingsBox);

            SnackText.Text = await _translationService.TranslateAsync(
                assignedMeals["Перекус"].Name);

            DisplayIngredients(
                assignedMeals["Перекус"],
                MatchIngredients(assignedMeals["Перекус"], products),
                SnackIngredientsPanel,
                SnackNutritionText,
                SnackDesiredServingsBox);

            MessageBox.Show("Меню успешно составлено!");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка генерации меню: {ex.Message}");
        }
    }

    private string ClassifyMeal(TheMealDbMeal meal)
    {
        string text = $"{meal.Name} {meal.Category} " +
                      string.Join(" ", GetMealIngredients(meal));

        text = text.ToLowerInvariant();

        string[] breakfastWords =
        {
            "breakfast", "porridge", "oatmeal", "pancake",
            "omelette", "omelet", "french toast", "waffle",
            "cereal", "каша", "овсянка", "омлет", "блины", "сырники"
        };

        if (ContainsAny(text, breakfastWords))
            return "Завтрак";

        string[] snackWords =
        {
            "dessert", "cake", "cookie", "brownie", "pudding",
            "ice cream", "fruit salad", "smoothie",
            "десерт", "печенье", "торт", "пудинг", "мороженое", "фрукты"
        };

        if (ContainsAny(text, snackWords))
            return "Перекус";

        string[] lunchWords =
        {
            "soup", "broth", "stew", "lunch", "pasta",
            "casserole", "chicken", "beef", "pork",
            "lamb", "turkey", "fish", "salmon", "tuna",
            "meat", "курица", "говядина", "свинина",
            "баранина", "индейка", "рыба", "мясо",
            "суп", "борщ", "рагу", "паста", "запеканка"
        };

        if (ContainsAny(text, lunchWords))
            return "Обед";

        return "Ужин";
    }

    private bool ContainsAny(string text, string[] words)
    {
        return words.Any(word =>
            text.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    private List<string> GetMealIngredients(TheMealDbMeal meal)
    {
        string?[] ingredients =
        {
            meal.Ingredient1, meal.Ingredient2, meal.Ingredient3,
            meal.Ingredient4, meal.Ingredient5, meal.Ingredient6,
            meal.Ingredient7, meal.Ingredient8, meal.Ingredient9,
            meal.Ingredient10, meal.Ingredient11, meal.Ingredient12,
            meal.Ingredient13, meal.Ingredient14, meal.Ingredient15,
            meal.Ingredient16, meal.Ingredient17, meal.Ingredient18,
            meal.Ingredient19, meal.Ingredient20
        };

        string?[] measures =
        {
            meal.Measure1, meal.Measure2, meal.Measure3,
            meal.Measure4, meal.Measure5, meal.Measure6,
            meal.Measure7, meal.Measure8, meal.Measure9,
            meal.Measure10, meal.Measure11, meal.Measure12,
            meal.Measure13, meal.Measure14, meal.Measure15,
            meal.Measure16, meal.Measure17, meal.Measure18,
            meal.Measure19, meal.Measure20
        };

        List<string> result = new();

        for (int i = 0; i < ingredients.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(ingredients[i]))
                continue;

            string name = ingredients[i]!.Trim();
            string measure = TranslateMeasure(measures[i] ?? "");

            result.Add(string.IsNullOrWhiteSpace(measure)
                ? name
                : $"{name} — {measure}");
        }

        return result;
    }

    private string TranslateMeasure(string measure)
    {
        if (string.IsNullOrWhiteSpace(measure))
            return "";

        string result = measure.Trim();

        var translations = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["g"] = "г",
            ["gs"] = "г",
            ["gram"] = "г",
            ["grams"] = "г",
            ["kg"] = "кг",
            ["kilogram"] = "кг",
            ["kilograms"] = "кг",
            ["ml"] = "мл",
            ["milliliter"] = "мл",
            ["milliliters"] = "мл",
            ["l"] = "л",
            ["liter"] = "л",
            ["liters"] = "л",
            ["oz"] = "унц.",
            ["ounce"] = "унц.",
            ["ounces"] = "унц.",
            ["lb"] = "фунт",
            ["lbs"] = "фунта",
            ["pound"] = "фунт",
            ["pounds"] = "фунта",
            ["cup"] = "чашка",
            ["cups"] = "чашки",
            ["tbsp"] = "ст. л.",
            ["tbs"] = "ст. л.",
            ["tb"] = "ст. л.",
            ["tablespoon"] = "ст. л.",
            ["tablespoons"] = "ст. л.",
            ["tsp"] = "ч. л.",
            ["teaspoon"] = "ч. л.",
            ["teaspoons"] = "ч. л.",
            ["piece"] = "шт.",
            ["pieces"] = "шт.",
            ["clove"] = "зубчик",
            ["cloves"] = "зубчика",
            ["pinch"] = "щепотка",
            ["pinches"] = "щепотки",
            ["bunch"] = "пучок",
            ["bunches"] = "пучка",
            ["to taste"] = "по вкусу",
            ["as needed"] = "по необходимости",
            ["garnish"] = "для украшения",
            ["garmish"] = "для украшения",
            ["tbd"] = "будет уточнено",
            ["thinly"] = "тонко нарезанный",
            ["thickly"] = "толсто нарезанный",
            ["thick"] = "толстый",
            ["finely"] = "мелко",
            ["roughly"] = "крупно",
            ["chopped"] = "нарезанный",
            ["finely chopped"] = "мелко нарезанный",
            ["roughly chopped"] = "крупно нарезанный",
            ["sliced"] = "нарезанный ломтиками",
            ["diced"] = "нарезанный кубиками",
            ["minced"] = "измельчённый",
            ["crushed"] = "раздавленный",
            ["grated"] = "натёртый",
            ["shredded"] = "нашинкованный",
            ["peeled"] = "очищенный",
            ["fresh"] = "свежий",
            ["frozen"] = "замороженный",
            ["dried"] = "сушёный",
            ["ground"] = "молотый",
            ["large"] = "крупный",
            ["small"] = "маленький",
            ["medium"] = "средний"
        };

        foreach (var translation in translations.OrderByDescending(x => x.Key.Length))
        {
            result = Regex.Replace(
                result,
                $@"(?<![a-zA-Z]){Regex.Escape(translation.Key)}(?![a-zA-Z])",
                translation.Value,
                RegexOptions.IgnoreCase);
        }

        return result;
    }

    private string TranslateIngredientName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return name;

        var translations = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["chicken breast"] = "куриная грудка",
            ["mozzarella balls"] = "шарики моцареллы",
            ["baby plum tomatoes"] = "мини-сливовидные помидоры",
            ["fresh basil"] = "свежий базилик",
            ["farfalle"] = "фарфалле (макароны-бантики)",
            ["extra virgin olive oil"] = "оливковое масло первого отжима",
            ["green olives"] = "зелёные оливки",
            ["chicken"] = "курица",
            ["beef"] = "говядина",
            ["pork"] = "свинина",
            ["turkey"] = "индейка",
            ["bacon"] = "бекон",
            ["sausage"] = "колбаса",
            ["salmon"] = "лосось",
            ["tuna"] = "тунец",
            ["shrimp"] = "креветки",
            ["fish"] = "рыба",
            ["egg"] = "яйцо",
            ["eggs"] = "яйца",
            ["milk"] = "молоко",
            ["butter"] = "сливочное масло",
            ["cheese"] = "сыр",
            ["cream"] = "сливки",
            ["yogurt"] = "йогурт",
            ["flour"] = "мука",
            ["sugar"] = "сахар",
            ["salt"] = "соль",
            ["black pepper"] = "чёрный перец",
            ["green chili pepper"] = "зелёный перец чили",
            ["green chili"] = "зелёный перец чили",
            ["green chilli"] = "зелёный перец чили",
            ["green chillies"] = "зелёный перец чили",
            ["green chilies"] = "зелёный перец чили",
            ["green pepper"] = "зелёный перец",
            ["chili pepper"] = "перец чили",
            ["chilli pepper"] = "перец чили",
            ["pepper"] = "перец",
            ["garlic"] = "чеснок",
            ["onion"] = "лук",
            ["shallot"] = "лук-шалот",
            ["chives"] = "шнитт-лук",
            ["tomato"] = "помидор",
            ["potato"] = "картофель",
            ["carrot"] = "морковь",
            ["cucumber"] = "огурец",
            ["pickled cucumbers"] = "солёные огурцы",
            ["pickled cucumber"] = "солёный огурец",
            ["pickles"] = "солёные огурцы",
            ["pickle"] = "солёный огурец",
            ["gherkin"] = "корнишон",
            ["gherkins"] = "корнишоны",
            ["mushroom"] = "грибы",
            ["broccoli"] = "брокколи",
            ["spinach"] = "шпинат",
            ["lettuce"] = "салат",
            ["cabbage"] = "капуста",
            ["rice"] = "рис",
            ["pasta"] = "макароны",
            ["spaghetti"] = "спагетти",
            ["noodles"] = "лапша",
            ["bread"] = "хлеб",
            ["oats"] = "овсянка",
            ["oatmeal"] = "овсяные хлопья",
            ["beans"] = "фасоль",
            ["peas"] = "горох",
            ["corn"] = "кукуруза",
            ["lemon"] = "лимон",
            ["lime"] = "лайм",
            ["apple"] = "яблоко",
            ["banana"] = "банан",
            ["orange"] = "апельсин",
            ["strawberry"] = "клубника",
            ["blueberry"] = "черника",
            ["honey"] = "мёд",
            ["olive oil"] = "оливковое масло",
            ["vegetable oil"] = "растительное масло",
            ["soy sauce"] = "соевый соус",
            ["mayonnaise"] = "майонез",
            ["mustard"] = "горчица",
            ["vinegar"] = "уксус",
            ["sherry vinegar"] = "хересный уксус",
            ["mirin"] = "мирин",
            ["parsley"] = "петрушка",
            ["dill"] = "укроп",
            ["basil"] = "базилик",
            ["oregano"] = "орегано",
            ["paprika"] = "паприка",
            ["cinnamon"] = "корица",
            ["ginger paste"] = "имбирная паста",
            ["cumin seeds"] = "семена тмина",
            ["coriander seeds"] = "семена кориандра",
            ["long turmeric"] = "куркума",
            ["turmeric"] = "куркума",
            ["chili powder"] = "порошок чили",
            ["chilli powder"] = "порошок чили",
            ["fenugreek"] = "пажитник",
            ["garam masala"] = "гарам масала"
        };

        string result = name;

        foreach (var item in translations.OrderByDescending(x => x.Key.Length))
        {
            result = Regex.Replace(
                result,
                $@"\b{Regex.Escape(item.Key)}\b",
                item.Value,
                RegexOptions.IgnoreCase);
        }

        return result;
    }

    private List<MealPlanIngredient> MatchIngredients(
        TheMealDbMeal meal,
        List<Product> products)
    {
        List<MealPlanIngredient> result = new();

        var aliases = new Dictionary<string, string[]>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["chicken"] = new[] { "курица", "куриное мясо" },
            ["chicken breast"] = new[] { "куриная грудка", "куриное филе" },
            ["beef"] = new[] { "говядина" },
            ["pork"] = new[] { "свинина" },
            ["turkey"] = new[] { "индейка" },
            ["rice"] = new[] { "рис" },
            ["potato"] = new[] { "картофель", "картошка" },
            ["tomato"] = new[] { "помидор", "томат" },
            ["onion"] = new[] { "лук", "репчатый лук" },
            ["garlic"] = new[] { "чеснок" },
            ["carrot"] = new[] { "морковь" },
            ["egg"] = new[] { "яйцо", "яйца" },
            ["milk"] = new[] { "молоко" },
            ["cheese"] = new[] { "сыр" },
            ["butter"] = new[] { "сливочное масло" },
            ["olive oil"] = new[] { "оливковое масло" },
            ["flour"] = new[] { "мука" },
            ["sugar"] = new[] { "сахар" },
            ["salt"] = new[] { "соль" },
            ["black pepper"] = new[] { "чёрный перец", "черный перец" },
            ["green pepper"] = new[] { "зелёный перец", "зеленый перец" },
            ["green chili"] = new[] { "зелёный перец чили", "зелёный чили" },
            ["green chili pepper"] = new[] { "зелёный перец чили" },
            ["chili powder"] = new[] { "порошок чили", "молотый чили" },
            ["chilli powder"] = new[] { "порошок чили", "молотый чили" },
            ["pepper"] = new[] { "перец" },
            ["mushroom"] = new[] { "грибы", "гриб" },
            ["broccoli"] = new[] { "брокколи" },
            ["spinach"] = new[] { "шпинат" },
            ["cucumber"] = new[] { "огурец" },
            ["pickles"] = new[] { "солёные огурцы", "маринованные огурцы" },
            ["pickle"] = new[] { "солёный огурец", "маринованный огурец" },
            ["pickled cucumber"] = new[] { "солёные огурцы", "маринованные огурцы" },
            ["pickled cucumbers"] = new[] { "солёные огурцы", "маринованные огурцы" },
            ["lemon"] = new[] { "лимон" },
            ["apple"] = new[] { "яблоко" },
            ["banana"] = new[] { "банан" },
            ["bread"] = new[] { "хлеб" },
            ["pasta"] = new[] { "макароны", "паста" },
            ["oats"] = new[] { "овсянка", "овсяные хлопья" },
            ["honey"] = new[] { "мёд", "мед" },
            ["cream"] = new[] { "сливки" },
            ["yogurt"] = new[] { "йогурт" },
            ["bacon"] = new[] { "бекон" },
            ["salmon"] = new[] { "лосось" },
            ["shrimp"] = new[] { "креветки" },
            ["cheddar"] = new[] { "чеддер" },
            ["mozzarella"] = new[] { "моцарелла" },
            ["basil"] = new[] { "базилик", "свежий базилик" },
            ["farfalle"] = new[] { "фарфалле", "макароны-бантики" },
            ["green olives"] = new[] { "зелёные оливки", "оливки" },
            ["tuna"] = new[] { "тунец" },
            ["ginger paste"] = new[] { "имбирная паста" },
            ["vegetable oil"] = new[] { "растительное масло" },
            ["cumin seeds"] = new[] { "семена тмина", "тмин" },
            ["coriander seeds"] = new[] { "семена кориандра", "кориандр" },
            ["turmeric"] = new[] { "куркума", "длинная куркума" },
            ["fenugreek"] = new[] { "пажитник", "шамбала" },
            ["garam masala"] = new[] { "гарам масала" },
            ["shallot"] = new[] { "лук-шалот" },
            ["chives"] = new[] { "шнитт-лук", "лук-резанец" },
            ["sherry vinegar"] = new[] { "хересный уксус" },
            ["mirin"] = new[] { "мирин" }
        };

        foreach (string ingredient in GetMealIngredients(meal))
        {
            string[] parts = ingredient.Split('—', 2);

            string ingredientName = parts[0].Trim();
            string measure = parts.Length > 1 ? parts[1].Trim() : "";

            string normalizedName = ingredientName.ToLowerInvariant();

            var possibleNames = aliases
                .Where(a =>
                    normalizedName.Contains(a.Key) ||
                    a.Value.Any(v => normalizedName.Contains(v)))
                .SelectMany(a => new[] { a.Key }.Concat(a.Value))
                .Append(normalizedName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var product = products.FirstOrDefault(p =>
            {
                if (string.IsNullOrWhiteSpace(p.Name))
                    return false;

                string productName = p.Name.ToLowerInvariant().Trim();

                return possibleNames.Any(name =>
                    productName.Contains(name) ||
                    name.Contains(productName));
            });

            MealPlanIngredient item = new()
            {
                Name = ingredientName,
                OriginalMeasure = measure,
                Grams = 0
            };

            if (product != null)
            {
                item.ProductId = product.Id;
                item.CaloriesPer100g = product.Kcal100;
                item.ProteinPer100g = product.Protein100;
                item.FatPer100g = product.Fat100;
                item.CarbsPer100g = product.Carbs100;
                item.IsMatched = true;
            }
            else if (TryGetBuiltInNutrition(ingredientName, out var nutrition))
            {
                item.CaloriesPer100g = nutrition.Kcal;
                item.ProteinPer100g = nutrition.Protein;
                item.FatPer100g = nutrition.Fat;
                item.CarbsPer100g = nutrition.Carbs;
                item.IsMatched = true;
            }

            result.Add(item);
        }

        return result;
    }

    private bool TryGetBuiltInNutrition(
        string name,
        out (double Kcal, double Protein, double Fat, double Carbs) nutrition)
    {
        var foods = new Dictionary<string,
            (double Kcal, double Protein, double Fat, double Carbs)>
        {
            ["chicken"] = (165, 31, 3.6, 0),
            ["chicken breast"] = (165, 31, 3.6, 0),
            ["beef"] = (250, 26, 15, 0),
            ["pork"] = (242, 27, 14, 0),
            ["turkey"] = (135, 29, 1.5, 0),
            ["rice"] = (130, 2.7, 0.3, 28),
            ["potato"] = (77, 2, 0.1, 17),
            ["tomato"] = (18, 0.9, 0.2, 3.9),
            ["onion"] = (40, 1.1, 0.1, 9.3),
            ["garlic"] = (149, 6.4, 0.5, 33),
            ["carrot"] = (41, 0.9, 0.2, 9.6),
            ["egg"] = (143, 13, 9.5, 0.7),
            ["milk"] = (61, 3.2, 3.3, 4.8),
            ["cheese"] = (350, 25, 27, 2),
            ["butter"] = (717, 0.9, 81, 0.1),
            ["olive oil"] = (884, 0, 100, 0),
            ["flour"] = (364, 10, 1, 76),
            ["sugar"] = (387, 0, 0, 100),
            ["mushroom"] = (22, 3.1, 0.3, 3.3),
            ["broccoli"] = (34, 2.8, 0.4, 6.6),
            ["spinach"] = (23, 2.9, 0.4, 3.6),
            ["cucumber"] = (15, 0.7, 0.1, 3.6),
            ["lemon"] = (29, 1.1, 0.3, 9.3),
            ["apple"] = (52, 0.3, 0.2, 14),
            ["banana"] = (89, 1.1, 0.3, 23),
            ["bread"] = (265, 9, 3.2, 49),
            ["pasta"] = (131, 5, 1.1, 25),
            ["oats"] = (389, 16.9, 6.9, 66),
            ["honey"] = (304, 0.3, 0, 82),
            ["cream"] = (206, 2.8, 20, 3.7),
            ["yogurt"] = (61, 3.5, 3.3, 4.7),
            ["bacon"] = (541, 37, 42, 1.4),
            ["salmon"] = (208, 20, 13, 0),
            ["shrimp"] = (99, 24, 0.3, 0.2),
            ["mozzarella"] = (280, 28, 17, 3),
            ["basil"] = (23, 3.2, 0.6, 2.7),
            ["farfalle"] = (371, 13, 1.5, 75),
            ["green olives"] = (145, 1, 15.3, 3.8),
            ["tuna"] = (132, 28, 1, 0),
            ["salt"] = (0, 0, 0, 0),
            ["black pepper"] = (251, 10.4, 3.3, 64),
            ["green pepper"] = (20, 0.9, 0.2, 4.6),
            ["green chili"] = (40, 2, 0.2, 9),
            ["chili powder"] = (282, 13.5, 14.3, 49.7),
            ["ginger paste"] = (80, 1.8, 0.8, 18),
            ["vegetable oil"] = (884, 0, 100, 0),
            ["cumin seeds"] = (375, 18, 22, 44),
            ["coriander seeds"] = (298, 12, 18, 55),
            ["turmeric"] = (312, 9.7, 3.3, 67),
            ["fenugreek"] = (323, 23, 6, 58),
            ["garam masala"] = (379, 15, 15, 45),
            ["shallot"] = (72, 2.5, 0.1, 17),
            ["chives"] = (30, 3.3, 0.7, 4.4),
            ["sherry vinegar"] = (19, 0, 0, 0.3),
            ["mirin"] = (241, 0.2, 0, 43),
            ["pickles"] = (11, 0.3, 0.2, 2.3),
            ["pickled cucumber"] = (11, 0.3, 0.2, 2.3)
        };

        string normalized = name.ToLowerInvariant();

        foreach (var food in foods.OrderByDescending(x => x.Key.Length))
        {
            if (normalized.Contains(food.Key))
            {
                nutrition = food.Value;
                return true;
            }
        }

        var aliases = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase)
        {
            ["куриная грудка"] = "chicken breast",
            ["курица"] = "chicken",
            ["говядина"] = "beef",
            ["свинина"] = "pork",
            ["индейка"] = "turkey",
            ["рис"] = "rice",
            ["картофель"] = "potato",
            ["помидор"] = "tomato",
            ["томат"] = "tomato",
            ["лук"] = "onion",
            ["чеснок"] = "garlic",
            ["морковь"] = "carrot",
            ["яйцо"] = "egg",
            ["молоко"] = "milk",
            ["сыр"] = "cheese",
            ["сливочное масло"] = "butter",
            ["оливковое масло"] = "olive oil",
            ["мука"] = "flour",
            ["сахар"] = "sugar",
            ["грибы"] = "mushroom",
            ["брокколи"] = "broccoli",
            ["шпинат"] = "spinach",
            ["огурец"] = "cucumber",
            ["лимон"] = "lemon",
            ["яблоко"] = "apple",
            ["банан"] = "banana",
            ["хлеб"] = "bread",
            ["макароны"] = "pasta",
            ["овсянка"] = "oats",
            ["мёд"] = "honey",
            ["сливки"] = "cream",
            ["йогурт"] = "yogurt",
            ["бекон"] = "bacon",
            ["лосось"] = "salmon",
            ["креветки"] = "shrimp",
            ["моцарелла"] = "mozzarella",
            ["базилик"] = "basil",
            ["свежий базилик"] = "basil",
            ["фарфалле"] = "farfalle",
            ["макароны-бантики"] = "farfalle",
            ["зелёные оливки"] = "green olives",
            ["оливки"] = "green olives",
            ["тунец"] = "tuna",
            ["соль"] = "salt",
            ["чёрный перец"] = "black pepper",
            ["черный перец"] = "black pepper",
            ["зелёный перец"] = "green pepper",
            ["зеленый перец"] = "green pepper",
            ["зелёный перец чили"] = "green chili",
            ["зелёный чили"] = "green chili",
            ["порошок чили"] = "chili powder",
            ["молотый чили"] = "chili powder",
            ["имбирная паста"] = "ginger paste",
            ["растительное масло"] = "vegetable oil",
            ["семена тмина"] = "cumin seeds",
            ["тмин"] = "cumin seeds",
            ["семена кориандра"] = "coriander seeds",
            ["кориандр"] = "coriander seeds",
            ["куркума"] = "turmeric",
            ["длинная куркума"] = "turmeric",
            ["пажитник"] = "fenugreek",
            ["шамбала"] = "fenugreek",
            ["гарам масала"] = "garam masala",
            ["лук-шалот"] = "shallot",
            ["шнитт-лук"] = "chives",
            ["лук-резанец"] = "chives",
            ["хересный уксус"] = "sherry vinegar",
            ["мирин"] = "mirin",
            ["солёные огурцы"] = "pickles",
            ["соленые огурцы"] = "pickles",
            ["маринованные огурцы"] = "pickles",
            ["солёный огурец"] = "pickled cucumber",
            ["соленый огурец"] = "pickled cucumber",
            ["маринованный огурец"] = "pickled cucumber"
        };

        foreach (var alias in aliases)
        {
            if (normalized.Contains(alias.Key) &&
                foods.TryGetValue(alias.Value, out nutrition))
                return true;
        }

        nutrition = default;
        return false;
    }

    private void DisplayIngredients(
        TheMealDbMeal meal,
        List<MealPlanIngredient> ingredients,
        StackPanel panel,
        TextBlock nutritionText,
        TextBox desiredServingsBox)
    {
        panel.Children.Clear();
        panel.Tag = meal;

        foreach (var ingredient in ingredients)
        {
            StackPanel row = new()
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 4, 0, 4),
                Tag = ingredient
            };

            TextBlock nameText = new()
            {
                Text = ingredient.IsMatched
                    ? TranslateIngredientName(ingredient.Name)
                    : TranslateIngredientName(ingredient.Name) + " (нет в базе)",
                Width = 180,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Foreground = ingredient.IsMatched
                    ? System.Windows.Media.Brushes.Black
                    : System.Windows.Media.Brushes.Gray
            };

            _ = TranslateIngredientTextAsync(nameText, ingredient);

            TextBlock measureText = new()
            {
                Text = ingredient.OriginalMeasure,
                Width = 150,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Foreground = System.Windows.Media.Brushes.Gray
            };

            row.Children.Add(nameText);
            row.Children.Add(measureText);
            panel.Children.Add(row);
        }

        RecalculateMeal(panel, desiredServingsBox, nutritionText);
    }

    private async Task TranslateIngredientTextAsync(
        TextBlock nameText,
        MealPlanIngredient ingredient)
    {
        string localTranslation = TranslateIngredientName(ingredient.Name);
        string translated;

        if (!localTranslation.Equals(
                ingredient.Name,
                StringComparison.OrdinalIgnoreCase))
        {
            translated = localTranslation;
        }
        else
        {
            translated = await _translationService.TranslateAsync(
                ingredient.Name);

            if (string.IsNullOrWhiteSpace(translated))
                translated = ingredient.Name;
        }

        nameText.Text = ingredient.IsMatched
            ? translated
            : translated + " (нет в базе)";
    }

    private void RecalculateMeal(
        StackPanel panel,
        TextBox desiredServingsBox,
        TextBlock nutritionText)
    {
        if (panel.Children.Count == 0)
            return;

        if (!double.TryParse(
                desiredServingsBox.Text,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out double desiredServings) ||
            desiredServings <= 0)
        {
            nutritionText.Text = "Введите корректное количество порций.";
            return;
        }

        double multiplier = desiredServings;
        List<MealPlanIngredient> ingredients = new();

        foreach (var row in panel.Children.OfType<StackPanel>())
        {
            if (row.Tag is not MealPlanIngredient ingredient)
                continue;

            ingredients.Add(ingredient);

            string scaledMeasure = ScaleMeasure(
                ingredient.OriginalMeasure, multiplier);

            if (row.Children.OfType<TextBlock>().Skip(1).FirstOrDefault()
                is TextBlock measureText)
            {
                measureText.Text = scaledMeasure;
            }

            ingredient.Grams = TryGetGrams(
                scaledMeasure,
                ingredient.Name,
                out double grams)
                ? grams
                : 0;
        }

        UpdateNutrition(ingredients, nutritionText);
        UpdateDailyNutrition();
    }

    private string ScaleMeasure(string measure, double multiplier)
    {
        if (string.IsNullOrWhiteSpace(measure))
            return "";

        Match match = Regex.Match(
            measure,
            @"^\s*(?<number>\d+(?:[.,]\d+)?|\d+\s*/\s*\d+)\s*(?<unit>.*)$");

        if (!match.Success)
            return measure;

        string numberText = match.Groups["number"].Value;
        string unit = match.Groups["unit"].Value;

        double amount;

        if (numberText.Contains('/'))
        {
            string[] fraction = numberText.Split('/');

            if (!double.TryParse(fraction[0].Trim(),
                    NumberStyles.Any, CultureInfo.InvariantCulture,
                    out double numerator) ||
                !double.TryParse(fraction[1].Trim(),
                    NumberStyles.Any, CultureInfo.InvariantCulture,
                    out double denominator) ||
                denominator == 0)
                return measure;

            amount = numerator / denominator;
        }
        else
        {
            if (!double.TryParse(numberText.Replace(',', '.'),
                    NumberStyles.Any, CultureInfo.InvariantCulture,
                    out amount))
                return measure;
        }

        double scaledAmount = amount * multiplier;

        return $"{scaledAmount.ToString("0.##", CultureInfo.InvariantCulture)} {unit}".Trim();
    }

    private bool TryGetGrams(
        string measure,
        string ingredientName,
        out double grams)
    {
        grams = 0;

        Match match = Regex.Match(
            measure,
            @"^\s*(?<number>\d+(?:[.,]\d+)?)\s*(?<unit>.*?)\s*$");

        if (!match.Success)
            return false;

        if (!double.TryParse(
                match.Groups["number"].Value.Replace(',', '.'),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out double amount))
            return false;

        string unit = match.Groups["unit"].Value.Trim().ToLowerInvariant();
        string food = ingredientName.ToLowerInvariant();

        if (unit == "g" || unit == "г" || unit.Contains("грамм"))
        {
            grams = amount;
            return true;
        }

        if (unit == "kg" || unit == "кг")
        {
            grams = amount * 1000;
            return true;
        }

        if (unit.Contains("унц.") || unit == "oz")
        {
            grams = amount * 28.35;
            return true;
        }

        if (unit.Contains("фунт") || unit == "lb" || unit == "lbs")
        {
            grams = amount * 453.592;
            return true;
        }

        double gramsPerUnit = 0;

        if (unit.Contains("чаш"))
        {
            if (food.Contains("rice") || food.Contains("рис"))
                gramsPerUnit = 185;
            else if (food.Contains("flour") || food.Contains("мук"))
                gramsPerUnit = 125;
            else if (food.Contains("sugar") || food.Contains("сахар"))
                gramsPerUnit = 200;
            else if (food.Contains("oat") || food.Contains("овся"))
                gramsPerUnit = 90;
            else if (food.Contains("milk") || food.Contains("молок"))
                gramsPerUnit = 240;
            else if (food.Contains("oil") || food.Contains("масло"))
                gramsPerUnit = 216;
            else if (food.Contains("butter") || food.Contains("сливочное"))
                gramsPerUnit = 227;
            else if (food.Contains("tomato") || food.Contains("помидор"))
                gramsPerUnit = 180;
            else if (food.Contains("onion") || food.Contains("лук"))
                gramsPerUnit = 160;
            else if (food.Contains("carrot") || food.Contains("морков"))
                gramsPerUnit = 130;
        }
        else if (unit.Contains("ст. л."))
        {
            if (food.Contains("flour") || food.Contains("мук"))
                gramsPerUnit = 8;
            else if (food.Contains("sugar") || food.Contains("сахар"))
                gramsPerUnit = 12.5;
            else if (food.Contains("butter") || food.Contains("масло"))
                gramsPerUnit = 14;
            else
                gramsPerUnit = 15;
        }
        else if (unit.Contains("ч. л."))
        {
            if (food.Contains("flour") || food.Contains("мук"))
                gramsPerUnit = 3;
            else if (food.Contains("sugar") || food.Contains("сахар"))
                gramsPerUnit = 4;
            else
                gramsPerUnit = 5;
        }
        else if (unit.Contains("зубчик"))
        {
            gramsPerUnit = 3;
        }
        else if (unit.Contains("щепот"))
        {
            gramsPerUnit = 0.3;
        }
        else if (unit.Contains("шт."))
        {
            if (food.Contains("egg") || food.Contains("яйц"))
                gramsPerUnit = 50;
            else if (food.Contains("tomato") || food.Contains("помидор"))
                gramsPerUnit = 120;
            else if (food.Contains("onion") || food.Contains("лук"))
                gramsPerUnit = 110;
            else if (food.Contains("potato") || food.Contains("картоф"))
                gramsPerUnit = 150;
            else if (food.Contains("apple") || food.Contains("яблок"))
                gramsPerUnit = 180;
            else if (food.Contains("banana") || food.Contains("банан"))
                gramsPerUnit = 120;
            else if (food.Contains("carrot") || food.Contains("морков"))
                gramsPerUnit = 70;
            else if (food.Contains("pepper") || food.Contains("перец"))
                gramsPerUnit = 120;
        }

        if (gramsPerUnit <= 0)
            return false;

        grams = amount * gramsPerUnit;
        return true;
    }

    private void UpdateNutrition(
        List<MealPlanIngredient> ingredients,
        TextBlock nutritionText)
    {
        double calories = 0;
        double protein = 0;
        double fat = 0;
        double carbs = 0;

        foreach (var item in ingredients)
        {
            if (!item.IsMatched || item.Grams <= 0)
                continue;

            double factor = item.Grams / 100.0;

            calories += item.CaloriesPer100g * factor;
            protein += item.ProteinPer100g * factor;
            fat += item.FatPer100g * factor;
            carbs += item.CarbsPer100g * factor;
        }

        bool hasCalculableIngredients = ingredients.Any(
            item => item.IsMatched && item.Grams > 0);

        bool hasUncalculatedIngredients = ingredients.Any(
            item => !item.IsMatched || item.Grams <= 0);

        if (!hasCalculableIngredients)
        {
            nutritionText.Text =
                "КБЖУ не рассчитано: нет ингредиентов с известной массой в граммах.";
            return;
        }

        string result =
            $"КБЖУ: {calories:0.#} ккал | " +
            $"Б: {protein:0.#} г | " +
            $"Ж: {fat:0.#} г | " +
            $"У: {carbs:0.#} г";

        if (hasUncalculatedIngredients)
            result += "\n⚠ Внимание: часть ингредиентов не учтена в расчёте.";

        nutritionText.Text = result;
    }

    private void UpdateDailyNutrition()
    {
        var panels = new[]
        {
            BreakfastIngredientsPanel,
            LunchIngredientsPanel,
            DinnerIngredientsPanel,
            SnackIngredientsPanel
        };

        double totalCalories = 0;
        double totalProtein = 0;
        double totalFat = 0;
        double totalCarbs = 0;

        foreach (var panel in panels)
        {
            foreach (var row in panel.Children.OfType<StackPanel>())
            {
                if (row.Tag is not MealPlanIngredient ingredient)
                    continue;

                if (!ingredient.IsMatched || ingredient.Grams <= 0)
                    continue;

                double factor = ingredient.Grams / 100.0;

                totalCalories += ingredient.CaloriesPer100g * factor;
                totalProtein += ingredient.ProteinPer100g * factor;
                totalFat += ingredient.FatPer100g * factor;
                totalCarbs += ingredient.CarbsPer100g * factor;
            }
        }

        TotalCaloriesText.Text = $"Калории: {totalCalories:0.#} ккал";
        TotalProteinText.Text = $"Белки: {totalProtein:0.#} г";
        TotalFatText.Text = $"Жиры: {totalFat:0.#} г";
        TotalCarbsText.Text = $"Углеводы: {totalCarbs:0.#} г";

        CompareWithDailyNorm(
            totalCalories, totalProtein, totalFat, totalCarbs);
    }

    private void CompareWithDailyNorm(
        double calories,
        double protein,
        double fat,
        double carbs)
    {
        if (_dailyNorm == null)
        {
            DailyComparisonText.Text =
                "Заполните профиль, чтобы увидеть сравнение с дневной нормой.";
            return;
        }

        string GetComparison(double consumed, double norm)
        {
            if (norm <= 0)
                return "Норма не рассчитана";

            double difference = norm - consumed;

            if (difference > 0)
                return $"Осталось: {difference:0.#}";

            if (difference < 0)
                return $"Превышение: {Math.Abs(difference):0.#}";

            return "Норма достигнута";
        }

        DailyComparisonText.Text =
            "Сравнение с дневной нормой:\n\n" +
            $"Калории — {GetComparison(calories, _dailyNorm.Calories)} ккал\n" +
            $"Белки — {GetComparison(protein, _dailyNorm.Protein)} г\n" +
            $"Жиры — {GetComparison(fat, _dailyNorm.Fat)} г\n" +
            $"Углеводы — {GetComparison(carbs, _dailyNorm.Carbs)} г";
    }
}
