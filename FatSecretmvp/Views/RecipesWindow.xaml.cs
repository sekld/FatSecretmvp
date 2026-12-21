using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;
using FatSecretmvp.Services;
using FatSecretmvp.Services.Recipes;

namespace FatSecretmvp.Views;

public partial class RecipesWindow : Window
{
    private readonly DatabaseService _database;

    private readonly TheMealDbService _mealDbService =
        new TheMealDbService();

    private readonly TranslationService _translationService =
        new TranslationService();

    public RecipesWindow(DatabaseService database)
    {
        InitializeComponent();

        _database = database;

        Loaded += async (sender, e) =>
        {
            await LoadRecipesAsync();
            await LoadFavoriteRecipesAsync();
        };
    }

    private async void SearchBox_TextChanged(
        object sender, TextChangedEventArgs e)
    {
        if (IsLoaded)
            await LoadRecipesAsync();
    }

    private async void AddRecipe_Click(
        object sender, RoutedEventArgs e)
    {
        AddRecipeWindow window = new AddRecipeWindow(_database);
        window.Owner = this;

        if (window.ShowDialog() == true)
            await LoadRecipesAsync();
    }

    private void ToggleSearchButton_Click(
        object sender, RoutedEventArgs e)
    {
        bool isVisible =
            OnlineSearchContent.Visibility == Visibility.Visible;

        OnlineSearchContent.Visibility = isVisible
            ? Visibility.Collapsed
            : Visibility.Visible;

        OnlineRecipesPanel.Visibility = isVisible
            ? Visibility.Collapsed
            : Visibility.Visible;

        OnlineEmptyText.Visibility = Visibility.Collapsed;

        ToggleSearchButton.Content = isVisible
            ? "Развернуть поиск"
            : "Свернуть поиск";
    }

    private async void OnlineSearchButton_Click(
    object sender, RoutedEventArgs e)
    {
        string query = OnlineSearchBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(query))
        {
            MessageBox.Show("Введите название блюда.");
            return;
        }

        OnlineRecipesPanel.Children.Clear();

        OnlineEmptyText.Text = "Переводим запрос и ищем рецепты...";
        OnlineEmptyText.Visibility = Visibility.Visible;

        try
        {
            // Переводим русский запрос на английский.
            string englishQuery =
                await _translationService.TranslateToEnglishAsync(query);

            if (string.IsNullOrWhiteSpace(englishQuery))
                englishQuery = query;

            OnlineEmptyText.Text = "Ищем рецепты...";

            // Отправляем в TheMealDB уже английский запрос.
            TheMealDbResponse? result =
                await _mealDbService.SearchMealsAsync(englishQuery);

            OnlineRecipesPanel.Children.Clear();

            if (result?.Meals == null || result.Meals.Count == 0)
            {
                OnlineEmptyText.Text = "Рецепты не найдены.";
                return;
            }

            OnlineEmptyText.Visibility = Visibility.Collapsed;

            // Получаем избранное один раз, а не для каждого рецепта.
            var favorites =
                await _database.GetFavoriteRecipesAsync();

            foreach (TheMealDbMeal meal in result.Meals)
            {
                Border card = new Border
                {
                    Background = Brushes.White,
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                StackPanel content = new StackPanel();

                if (!string.IsNullOrWhiteSpace(meal.ImageUrl))
                {
                    try
                    {
                        Image image = new Image
                        {
                            Height = 180,
                            Stretch = Stretch.Uniform,
                            HorizontalAlignment = HorizontalAlignment.Left,
                            Margin = new Thickness(0, 0, 0, 10)
                        };

                        BitmapImage bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(meal.ImageUrl);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();

                        image.Source = bitmap;
                        content.Children.Add(image);
                    }
                    catch
                    {
                        // Изображение недоступно.
                    }
                }

                // Переводим название, категорию и регион на русский.
                string translatedName =
                    await _translationService.TranslateAsync(meal.Name);

                string translatedCategory =
                    await _translationService.TranslateAsync(meal.Category);

                string translatedArea =
                    await _translationService.TranslateAsync(meal.Area);

                content.Children.Add(new TextBlock
                {
                    Text = translatedName,
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    TextWrapping = TextWrapping.Wrap
                });

                content.Children.Add(new TextBlock
                {
                    Text = $"{translatedCategory} | {translatedArea}",
                    Foreground = Brushes.Gray,
                    Margin = new Thickness(0, 5, 0, 10)
                });

                Button detailsButton = CreateActionButton(
                        "Подробнее",
                        "#78A889",
                        "#FFFFFF",
                        "#659777",
                        "#527F64",
                        120);

                bool isFavorite =
                    favorites.Any(x => x.Id == meal.Id);

                Button favoriteButton = CreateActionButton(
                    "☆ В избранное",
                    "#EAF2E9",
                    "#527F64",
                    "#DCEBDD",
                    "#C9DEC9");

                favoriteButton.Visibility = isFavorite
                    ? Visibility.Collapsed
                    : Visibility.Visible;

                Button removeFavoriteButton = CreateActionButton(
                        "Удалить из избранного",
                        "#F8E9E7",
                        "#B65D53",
                        "#F3DAD7",
                        "#EBC9C5");

                removeFavoriteButton.Visibility = isFavorite
                    ? Visibility.Visible
                    : Visibility.Collapsed;

                favoriteButton.Click += async (s, args) =>
                {
                    FavoriteRecipe favorite = new FavoriteRecipe
                    {
                        Id = meal.Id,
                        Name = meal.Name,
                        ImageUrl = meal.ImageUrl,
                        MealJson = JsonSerializer.Serialize(meal)
                    };

                    await _database.AddFavoriteRecipeAsync(favorite);

                    favoriteButton.Visibility = Visibility.Collapsed;
                    removeFavoriteButton.Visibility = Visibility.Visible;

                    await LoadFavoriteRecipesAsync();
                };

                removeFavoriteButton.Click += async (s, args) =>
                {
                    await _database.DeleteFavoriteRecipeAsync(meal.Id);

                    removeFavoriteButton.Visibility = Visibility.Collapsed;
                    favoriteButton.Visibility = Visibility.Visible;

                    await LoadFavoriteRecipesAsync();
                };

                detailsButton.Click += async (s, args) =>
                {
                    try
                    {
                        TheMealDbMeal? details =
                            await _mealDbService.GetMealByIdAsync(meal.Id);

                        if (details == null)
                        {
                            MessageBox.Show("Не удалось загрузить рецепт.");
                            return;
                        }

                        RecipeDetailsWindow window =
                            new RecipeDetailsWindow(details, _database);

                        window.Owner = this;
                        window.ShowDialog();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            "Ошибка загрузки рецепта: " + ex.Message);
                    }
                };

                StackPanel onlineButtons = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 10, 0, 0)
                };

                onlineButtons.Children.Add(favoriteButton);
                onlineButtons.Children.Add(removeFavoriteButton);
                onlineButtons.Children.Add(detailsButton);

                content.Children.Add(onlineButtons);

                card.Child = content;
                OnlineRecipesPanel.Children.Add(card);
            }
        }
        catch (Exception ex)
        {
            OnlineEmptyText.Text = "Не удалось выполнить поиск.";

            MessageBox.Show(
                "Ошибка подключения к TheMealDB:\n" + ex.Message);
        }
    }

    private async Task<bool> IsRecipeSuitableAsync(
        Recipe recipe,
        RestrictionProfile? profile)
    {
        if (profile == null)
            return true;

        List<RecipeIngredient> ingredients;

        try
        {
            ingredients =
                JsonSerializer.Deserialize<List<RecipeIngredient>>(
                    recipe.ItemsJson) ?? new List<RecipeIngredient>();
        }
        catch
        {
            return true;
        }

        List<string> allergies = ReadList(profile.AllergiesJson);
        List<string> intolerances = ReadList(profile.IntolerancesJson);
        List<string> excluded = ReadList(profile.ExcludeProductsJson);
        List<string> disliked = ReadList(profile.DislikedProductsJson);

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

        foreach (RecipeIngredient ingredient in ingredients)
        {
            Product? product =
                await _database.GetProductByIdAsync(ingredient.ProductId);

            string name = (product?.Name ?? ingredient.Name)
                .ToLowerInvariant();

            foreach (string restriction in allergies.Concat(intolerances))
            {
                if (keywords.TryGetValue(restriction, out string[]? words) &&
                    words.Any(word => name.Contains(word)))
                {
                    return false;
                }
            }

            foreach (string word in excluded.Concat(disliked))
            {
                if (!string.IsNullOrWhiteSpace(word) &&
                    name.Contains(word.Trim().ToLowerInvariant()))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static List<string> ReadList(string? json)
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

    private async Task LoadRecipesAsync()
    {
        string search = SearchBox.Text.Trim();

        List<Recipe> recipes =
            string.IsNullOrWhiteSpace(search)
                ? await _database.GetRecipesAsync()
                : await _database.SearchRecipesAsync(search);

        RestrictionProfile? profile =
            await _database.GetRestrictionProfileAsync();

        List<Recipe> suitableRecipes = new();

        foreach (Recipe recipe in recipes)
        {
            if (await IsRecipeSuitableAsync(recipe, profile))
                suitableRecipes.Add(recipe);
        }

        recipes = suitableRecipes;

        RecipesPanel.Children.Clear();

        EmptyText.Text = recipes.Count == 0
            ? "Подходящих рецептов не найдено"
            : "";

        EmptyText.Visibility = recipes.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        foreach (Recipe recipe in recipes)
        {
            Border card = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(15),
                Margin = new Thickness(0, 0, 0, 10)
            };

            StackPanel content = new StackPanel();

            // Переводим название собственного рецепта.
            string translatedName =
                await _translationService.TranslateAsync(recipe.Name);

            content.Children.Add(new TextBlock
            {
                Text = translatedName,
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            });

            content.Children.Add(new TextBlock
            {
                Text = $"Вес: {recipe.TotalGrams:0.#} г | " +
                       $"Порций: {recipe.ServingsCount}",
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 5, 0, 0)
            });

            Button diaryButton = CreateActionButton(
                    "+ В дневник",
                    "#78A889",
                    "#FFFFFF",
                    "#659777",
                    "#527F64");

            diaryButton.Click += (s, e) =>
            {
                AddRecipeToDiaryWindow window =
                    new AddRecipeToDiaryWindow(_database, recipe);

                window.Owner = this;

                if (window.ShowDialog() == true)
                {
                    DialogResult = true;
                    Close();
                }
            };

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 12, 0, 0)
            };

            Button editButton = CreateActionButton(
                    "✎ Редактировать",
                    "#EAF2E9",
                    "#527F64",
                    "#DCEBDD",
                    "#C9DEC9");

            editButton.Click += async (s, e) =>
            {
                EditRecipeWindow window =
                    new EditRecipeWindow(_database, recipe);

                window.Owner = this;

                if (window.ShowDialog() == true)
                    await LoadRecipesAsync();
            };

            Button deleteButton = CreateActionButton(
                    "✕ Удалить",
                    "#F8E9E7",
                    "#B65D53",
                    "#F3DAD7",
                    "#EBC9C5",
                    margin: new Thickness(0));

            deleteButton.Click += async (s, e) =>
            {
                MessageBoxResult result = MessageBox.Show(
                    $"Удалить рецепт «{recipe.Name}»?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    await _database.DeleteRecipeAsync(recipe.Id);
                    await LoadRecipesAsync();
                }
            };

            buttons.Children.Add(diaryButton);
            buttons.Children.Add(editButton);
            buttons.Children.Add(deleteButton);

            content.Children.Add(buttons);

            card.Child = content;
            RecipesPanel.Children.Add(card);
        }
    }

    private async Task LoadFavoriteRecipesAsync()
    {
        FavoritesPanel.Children.Clear();

        var favorites = await _database.GetFavoriteRecipesAsync();

        FavoritesEmptyText.Visibility = favorites.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        foreach (var favorite in favorites)
        {
            var meal = JsonSerializer.Deserialize<TheMealDbMeal>(
                favorite.MealJson);

            if (meal == null)
                continue;

            Border card = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10)
            };

            StackPanel content = new StackPanel();

            if (!string.IsNullOrWhiteSpace(favorite.ImageUrl))
            {
                try
                {
                    Image image = new Image
                    {
                        Width = 180,
                        Height = 150,
                        Stretch = Stretch.Uniform,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Margin = new Thickness(0, 0, 0, 10)
                    };

                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(favorite.ImageUrl);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();

                    image.Source = bitmap;
                    content.Children.Add(image);
                }
                catch
                {
                    // Изображение недоступно.
                }
            }

            // Переводим название избранного рецепта.
            string translatedName =
                await _translationService.TranslateAsync(favorite.Name);

            TextBlock name = new TextBlock
            {
                Text = translatedName,
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8),
                TextWrapping = TextWrapping.Wrap
            };

            content.Children.Add(name);

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 5, 0, 0)
            };

            Button detailsButton = CreateActionButton(
                    "Подробнее",
                    "#78A889",
                    "#FFFFFF",
                    "#659777",
                    "#527F64",
                    120);

            detailsButton.Click += (s, e) =>
            {
                RecipeDetailsWindow window =
                    new RecipeDetailsWindow(meal, _database);

                window.Owner = this;
                window.ShowDialog();

                _ = LoadFavoriteRecipesAsync();
            };

            Button deleteButton = CreateActionButton(
                    "✕ Удалить",
                    "#F8E9E7",
                    "#B65D53",
                    "#F3DAD7",
                    "#EBC9C5",
                    width: 120,
                    height: 38,
                    margin: new Thickness(0));

            deleteButton.Click += async (s, e) =>
            {
                await _database.DeleteFavoriteRecipeAsync(favorite.Id);
                await LoadFavoriteRecipesAsync();
            };

            buttons.Children.Add(detailsButton);
            buttons.Children.Add(deleteButton);

            content.Children.Add(buttons);

            card.Child = content;
            FavoritesPanel.Children.Add(card);
        }
    }
    private Button CreateActionButton(
    string text,
    string background,
    string foreground,
    string hover,
    string pressed,
    double width = double.NaN,
    double height = 38,
    Thickness? margin = null)
    {
        Color normalColor =
            (Color)ColorConverter.ConvertFromString(background);

        Color foregroundColor =
            (Color)ColorConverter.ConvertFromString(foreground);

        Color hoverColor =
            (Color)ColorConverter.ConvertFromString(hover);

        Color pressedColor =
            (Color)ColorConverter.ConvertFromString(pressed);

        Border buttonBorder = new Border
        {
            Background = new SolidColorBrush(normalColor),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(14, 8, 14, 8)
        };

        TextBlock buttonText = new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush(foregroundColor),
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        buttonBorder.Child = buttonText;

        Button button = new Button
        {
            Content = buttonBorder,
            Width = width,
            Height = height,
            Margin = margin ?? new Thickness(0, 0, 8, 0),
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand,
            Focusable = false,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };

        button.MouseEnter += (s, e) =>
            buttonBorder.Background = new SolidColorBrush(hoverColor);

        button.MouseLeave += (s, e) =>
            buttonBorder.Background = new SolidColorBrush(normalColor);

        button.PreviewMouseDown += (s, e) =>
            buttonBorder.Background = new SolidColorBrush(pressedColor);

        button.PreviewMouseUp += (s, e) =>
            buttonBorder.Background = new SolidColorBrush(hoverColor);

        return button;
    }
}
