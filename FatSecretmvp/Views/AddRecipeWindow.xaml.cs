using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;

namespace FatSecretmvp.Views;

public class RecipeIngredient
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public double Grams { get; set; }
    public double Calories { get; set; }
    public double Protein { get; set; }
    public double Fat { get; set; }
    public double Carbs { get; set; }
}

public partial class AddRecipeWindow : Window
{
    private readonly DatabaseService _database;
    private readonly List<Product> _products = new();
    private readonly List<RecipeIngredient> _ingredients = new();

    public AddRecipeWindow(DatabaseService database)
    {
        InitializeComponent();

        _database = database;

        Loaded += async (sender, e) =>
        {
            _products.AddRange(await _database.GetProductsAsync());

            ProductComboBox.ItemsSource = _products;

            if (_products.Count > 0)
                ProductComboBox.SelectedIndex = 0;
        };
    }

    private void AddIngredient_Click(
        object sender, RoutedEventArgs e)
    {
        if (ProductComboBox.SelectedItem is not Product product)
        {
            MessageBox.Show("Сначала добавьте продукты в каталог.");
            return;
        }

        if (!double.TryParse(GramsBox.Text, out double grams) ||
            grams <= 0)
        {
            MessageBox.Show("Введите корректное количество граммов.");
            return;
        }

        RecipeIngredient ingredient = new()
        {
            ProductId = product.Id,
            Name = product.Name,
            Grams = grams,
            Calories = product.Kcal100 * grams / 100,
            Protein = product.Protein100 * grams / 100,
            Fat = product.Fat100 * grams / 100,
            Carbs = product.Carbs100 * grams / 100
        };

        _ingredients.Add(ingredient);

        RefreshIngredients();
    }

    private void RefreshIngredients()
    {
        IngredientsPanel.Children.Clear();

        foreach (RecipeIngredient ingredient in _ingredients)
        {
            Border card = new()
            {
                Background = new SolidColorBrush(
                    Color.FromRgb(245, 247, 250)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 8)
            };

            Grid grid = new();

            grid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            grid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = GridLength.Auto });

            StackPanel info = new();

            info.Children.Add(new TextBlock
            {
                Text = ingredient.Name,
                FontWeight = FontWeights.SemiBold,
                FontSize = 15
            });

            info.Children.Add(new TextBlock
            {
                Text = $"{ingredient.Grams:0.#} г | " +
                       $"{ingredient.Calories:0.#} ккал",
                Foreground = Brushes.Gray
            });

            Button removeButton = new()
            {
                Content = "Удалить",
                Padding = new Thickness(8, 5, 8, 5),
                Foreground = Brushes.DarkRed,
                Background = Brushes.MistyRose,
                BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center
            };

            removeButton.Click += (sender, e) =>
            {
                _ingredients.Remove(ingredient);
                RefreshIngredients();
            };

            Grid.SetColumn(removeButton, 1);

            grid.Children.Add(info);
            grid.Children.Add(removeButton);

            card.Child = grid;
            IngredientsPanel.Children.Add(card);
        }

        UpdateSummary();
    }

    private void UpdateSummary()
    {
        double grams = _ingredients.Sum(i => i.Grams);
        double calories = _ingredients.Sum(i => i.Calories);
        double protein = _ingredients.Sum(i => i.Protein);
        double fat = _ingredients.Sum(i => i.Fat);
        double carbs = _ingredients.Sum(i => i.Carbs);

        SummaryText.Text =
            $"Общий вес: {grams:0.#} г\n" +
            $"Калории: {calories:0.#} ккал\n" +
            $"Белки: {protein:0.#} г | " +
            $"Жиры: {fat:0.#} г | " +
            $"Углеводы: {carbs:0.#} г";
    }

    private async void SaveRecipe_Click(
        object sender, RoutedEventArgs e)
    {
        string name = NameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Введите название рецепта.");
            return;
        }

        if (_ingredients.Count == 0)
        {
            MessageBox.Show("Добавьте хотя бы один ингредиент.");
            return;
        }

        Recipe recipe = new()
        {
            Name = name,
            ItemsJson = JsonSerializer.Serialize(_ingredients),
            TotalGrams = _ingredients.Sum(i => i.Grams),
            ServingsCount = 1
        };

        await _database.AddRecipeAsync(recipe);

        MessageBox.Show("Рецепт успешно сохранён!");

        DialogResult = true;
        Close();
    }
}
