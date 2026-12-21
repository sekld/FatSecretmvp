
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;

namespace FatSecretmvp.Views;

public partial class EditRecipeWindow : Window
{
    private readonly DatabaseService _database;
    private readonly Recipe _recipe;
    private readonly List<Product> _products = new();
    private readonly List<RecipeIngredient> _ingredients = new();

    public EditRecipeWindow(DatabaseService database, Recipe recipe)
    {
        InitializeComponent();

        _database = database;
        _recipe = recipe;

        NameBox.Text = recipe.Name;

        Loaded += async (sender, e) =>
        {
            _products.AddRange(await _database.GetProductsAsync());
            ProductComboBox.ItemsSource = _products;

            if (_products.Count > 0)
                ProductComboBox.SelectedIndex = 0;

            try
            {
                var savedIngredients =
                    JsonSerializer.Deserialize<List<RecipeIngredient>>(
                        recipe.ItemsJson);

                if (savedIngredients != null)
                    _ingredients.AddRange(savedIngredients);
            }
            catch
            {
                MessageBox.Show("Не удалось загрузить ингредиенты рецепта.");
            }

            RefreshIngredients();
        };
    }

    private void AddIngredient_Click(object sender, RoutedEventArgs e)
    {
        if (ProductComboBox.SelectedItem is not Product product)
        {
            MessageBox.Show("Выберите продукт.");
            return;
        }

        if (!double.TryParse(GramsBox.Text, out double grams) || grams <= 0)
        {
            MessageBox.Show("Введите корректное количество граммов.");
            return;
        }

        _ingredients.Add(new RecipeIngredient
        {
            ProductId = product.Id,
            Name = product.Name,
            Grams = grams,
            Calories = product.Kcal100 * grams / 100,
            Protein = product.Protein100 * grams / 100,
            Fat = product.Fat100 * grams / 100,
            Carbs = product.Carbs100 * grams / 100
        });

        RefreshIngredients();
    }

    private void RefreshIngredients()
    {
        IngredientsPanel.Children.Clear();

        foreach (RecipeIngredient ingredient in _ingredients.ToList())
        {
            Border card = new()
            {
                Background = new SolidColorBrush(Color.FromRgb(245, 247, 250)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 8)
            };

            Grid grid = new();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = GridLength.Auto
            });

            StackPanel info = new();
            info.Children.Add(new TextBlock
            {
                Text = ingredient.Name,
                FontWeight = FontWeights.SemiBold
            });
            info.Children.Add(new TextBlock
            {
                Text = $"{ingredient.Grams:0.#} г | {ingredient.Calories:0.#} ккал",
                Foreground = Brushes.Gray
            });

            Button removeButton = new()
            {
                Content = "Удалить",
                Padding = new Thickness(8, 5, 8, 5),
                Foreground = Brushes.DarkRed,
                Background = Brushes.MistyRose,
                BorderThickness = new Thickness(0)
            };

            removeButton.Click += (s, e) =>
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

        double grams = _ingredients.Sum(i => i.Grams);
        double calories = _ingredients.Sum(i => i.Calories);
        double protein = _ingredients.Sum(i => i.Protein);
        double fat = _ingredients.Sum(i => i.Fat);
        double carbs = _ingredients.Sum(i => i.Carbs);

        SummaryText.Text =
            $"Общий вес: {grams:0.#} г\n" +
            $"Калории: {calories:0.#} ккал\n" +
            $"Белки: {protein:0.#} г | Жиры: {fat:0.#} г | Углеводы: {carbs:0.#} г";
    }

    private async void SaveRecipe_Click(object sender, RoutedEventArgs e)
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

        _recipe.Name = name;
        _recipe.ItemsJson = JsonSerializer.Serialize(_ingredients);
        _recipe.TotalGrams = _ingredients.Sum(i => i.Grams);

        await _database.UpdateRecipeAsync(_recipe);

        MessageBox.Show("Рецепт обновлён!");

        DialogResult = true;
        Close();
    }
}

