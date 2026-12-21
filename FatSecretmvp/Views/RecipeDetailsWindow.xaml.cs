using System.Text.Json;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FatSecretmvp.Models;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Services;
using FatSecretmvp.Services.Recipes;

namespace FatSecretmvp.Views;

public partial class RecipeDetailsWindow : Window
{
    private readonly TheMealDbMeal _meal;
    private readonly DatabaseService _database;
    private readonly TranslationService _translationService;

    private bool _isFavorite;

    public RecipeDetailsWindow(
        TheMealDbMeal meal,
        DatabaseService database)
    {
        InitializeComponent();

        _meal = meal;
        _database = database;
        _translationService = new TranslationService();

        // Пока загружается перевод, показываем оригинальные данные.
        RecipeNameText.Text = meal.Name;
        CategoryText.Text = $"{meal.Category} | {meal.Area}";
        InstructionsText.Text = meal.Instructions;

        if (!string.IsNullOrWhiteSpace(meal.ImageUrl))
        {
            try
            {
                RecipeImage.Source = new BitmapImage(
                    new Uri(meal.ImageUrl));
            }
            catch
            {
                RecipeImage.Visibility = Visibility.Collapsed;
            }
        }

        SourceButton.IsEnabled =
            !string.IsNullOrWhiteSpace(meal.SourceUrl);

        Loaded += async (sender, e) =>
        {
            await TranslateRecipeAsync();
            await LoadFavoriteStateAsync();
        };
    }

    private async Task<string> TranslateTextAsync(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        string translated =
            await _translationService.TranslateAsync(text);

        return string.IsNullOrWhiteSpace(translated)
            ? text
            : translated;
    }

    private async Task TranslateRecipeAsync()
    {
        try
        {
            RecipeNameText.Text =
                await TranslateTextAsync(_meal.Name);

            string category =
                await TranslateTextAsync(_meal.Category);

            string area =
                await TranslateTextAsync(_meal.Area);

            CategoryText.Text = $"{category} | {area}";

            InstructionsText.Text =
                await TranslateTextAsync(_meal.Instructions);

            await LoadIngredientsAsync();

            // Показываем реальную ошибку, если сервис её вернул.
            if (!string.IsNullOrWhiteSpace(_translationService.LastError))
            {
                MessageBox.Show(
                    "Не удалось полностью перевести рецепт.\n\n" +
                    "Причина: " + _translationService.LastError,
                    "Ошибка перевода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Ошибка при переводе рецепта:\n" + ex.Message);
        }
    }

    private async Task LoadFavoriteStateAsync()
    {
        List<FavoriteRecipe> favorites =
            await _database.GetFavoriteRecipesAsync();

        _isFavorite = favorites.Any(x => x.Id == _meal.Id);

        FavoriteButton.Content = _isFavorite
            ? "★ Убрать из избранного"
            : "☆ Добавить в избранное";
    }

    private async void FavoriteButton_Click(
        object sender, RoutedEventArgs e)
    {
        if (_isFavorite)
        {
            await _database.DeleteFavoriteRecipeAsync(_meal.Id);
            _isFavorite = false;
        }
        else
        {
            FavoriteRecipe favorite = new FavoriteRecipe
            {
                Id = _meal.Id,
                Name = _meal.Name,
                ImageUrl = _meal.ImageUrl,
                MealJson = JsonSerializer.Serialize(_meal)
            };

            await _database.AddFavoriteRecipeAsync(favorite);
            _isFavorite = true;
        }

        FavoriteButton.Content = _isFavorite
            ? "★ Убрать из избранного"
            : "☆ Добавить в избранное";
    }

    private async Task LoadIngredientsAsync()
    {
        IngredientsPanel.Children.Clear();

        string?[] ingredients =
        {
            _meal.Ingredient1, _meal.Ingredient2,
            _meal.Ingredient3, _meal.Ingredient4,
            _meal.Ingredient5, _meal.Ingredient6,
            _meal.Ingredient7, _meal.Ingredient8,
            _meal.Ingredient9, _meal.Ingredient10,
            _meal.Ingredient11, _meal.Ingredient12,
            _meal.Ingredient13, _meal.Ingredient14,
            _meal.Ingredient15, _meal.Ingredient16,
            _meal.Ingredient17, _meal.Ingredient18,
            _meal.Ingredient19, _meal.Ingredient20
        };

        string?[] measures =
        {
            _meal.Measure1, _meal.Measure2,
            _meal.Measure3, _meal.Measure4,
            _meal.Measure5, _meal.Measure6,
            _meal.Measure7, _meal.Measure8,
            _meal.Measure9, _meal.Measure10,
            _meal.Measure11, _meal.Measure12,
            _meal.Measure13, _meal.Measure14,
            _meal.Measure15, _meal.Measure16,
            _meal.Measure17, _meal.Measure18,
            _meal.Measure19, _meal.Measure20
        };

        for (int i = 0; i < ingredients.Length; i++)
        {
            string ingredient = ingredients[i]?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(ingredient))
                continue;

            string measure = measures[i]?.Trim() ?? "";

            // Переводим название ингредиента.
            string translatedIngredient =
                await TranslateTextAsync(ingredient);

            // Переводим меру, если она указана.
            string translatedMeasure = "";

            if (!string.IsNullOrWhiteSpace(measure))
            {
                translatedMeasure =
                    await TranslateTextAsync(measure);
            }

            TextBlock item = new TextBlock
            {
                Text = "• " + translatedIngredient +
                       (string.IsNullOrWhiteSpace(translatedMeasure)
                           ? ""
                           : " — " + translatedMeasure),
                FontSize = 15,
                Margin = new Thickness(0, 5, 0, 5),
                TextWrapping = TextWrapping.Wrap
            };

            IngredientsPanel.Children.Add(item);
        }

        if (IngredientsPanel.Children.Count == 0)
        {
            IngredientsPanel.Children.Add(new TextBlock
            {
                Text = "Информация об ингредиентах отсутствует.",
                Foreground = Brushes.Gray
            });
        }
    }

    private void SourceButton_Click(
        object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_meal.SourceUrl))
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _meal.SourceUrl,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось открыть ссылку: " + ex.Message);
        }
    }
}
