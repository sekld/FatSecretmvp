using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;
using FatSecretmvp.Services;
using FatSecretmvp.Services.Recipes;

namespace FatSecretmvp.Views;

public partial class FavoritesWindow : Window
{
    private readonly DatabaseService _database;
    private readonly TranslationService _translationService;

    public FavoritesWindow(DatabaseService database)
    {
        InitializeComponent();

        _database = database;
        _translationService = new TranslationService();

        Loaded += async (sender, e) =>
            await LoadFavoritesAsync();
    }

    private Button CreateActionButton(
        string text,
        string background,
        string foreground,
        string hover,
        string pressed,
        Thickness margin)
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
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(17, 10, 17, 10)
        };

        TextBlock buttonText = new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush(foregroundColor),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        buttonBorder.Child = buttonText;

        Button button = new Button
        {
            Content = buttonBorder,
            Margin = margin,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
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

    private async Task LoadFavoritesAsync()
    {
        FavoritesPanel.Children.Clear();

        var favorites = await _database.GetFavoriteRecipesAsync();

        EmptyText.Visibility = favorites.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        foreach (var favorite in favorites)
        {
            TheMealDbMeal? meal =
                JsonSerializer.Deserialize<TheMealDbMeal>(
                    favorite.MealJson);

            if (meal == null)
                continue;

            Border card = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 12),
                BorderBrush = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#E8EDE5")),
                BorderThickness = new Thickness(1)
            };

            StackPanel content = new StackPanel();

            if (!string.IsNullOrWhiteSpace(favorite.ImageUrl))
            {
                try
                {
                    Image image = new Image
                    {
                        Width = 200,
                        Height = 160,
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
                    // Пропускаем недоступное изображение.
                }
            }

            string translatedName;

            try
            {
                translatedName =
                    await _translationService.TranslateAsync(favorite.Name);

                if (string.IsNullOrWhiteSpace(translatedName))
                    translatedName = favorite.Name;
            }
            catch
            {
                translatedName = favorite.Name;
            }

            content.Children.Add(new TextBlock
            {
                Text = translatedName,
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#263B31")),
                Margin = new Thickness(0, 0, 0, 12),
                TextWrapping = TextWrapping.Wrap
            });

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left
            };

            Button detailsButton = CreateActionButton(
                "Подробнее",
                "#78A889",
                "#FFFFFF",
                "#659777",
                "#527F64",
                new Thickness(0, 0, 10, 0));

            detailsButton.Click += (s, e) =>
            {
                RecipeDetailsWindow window =
                    new RecipeDetailsWindow(meal, _database);

                window.Owner = this;
                window.ShowDialog();

                _ = LoadFavoritesAsync();
            };

            Button deleteButton = CreateActionButton(
                "Удалить",
                "#F8E9E7",
                "#B65D53",
                "#F3DAD7",
                "#EBC9C5",
                new Thickness(0));

            deleteButton.Click += async (s, e) =>
            {
                await _database.DeleteFavoriteRecipeAsync(favorite.Id);
                await LoadFavoritesAsync();
            };

            buttons.Children.Add(detailsButton);
            buttons.Children.Add(deleteButton);

            content.Children.Add(buttons);

            card.Child = content;
            FavoritesPanel.Children.Add(card);
        }
    }
}
