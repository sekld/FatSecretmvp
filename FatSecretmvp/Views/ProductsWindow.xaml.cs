using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;

namespace FatSecretmvp.Views;

public partial class ProductsWindow : Window
{
    private readonly DatabaseService _database;
    private readonly DateTime _selectedDate;

    public ProductsWindow(
        DatabaseService database,
        DateTime? selectedDate = null)
    {
        InitializeComponent();

        _database = database;
        _selectedDate = (selectedDate ?? DateTime.Today).Date;

        Loaded += async (sender, e) => await LoadProductsAsync();
    }

    private async void SearchBox_TextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        if (IsLoaded)
            await LoadProductsAsync();
    }

    private async void AddProduct_Click(
        object sender,
        RoutedEventArgs e)
    {
        AddProductWindow window =
            new AddProductWindow(_database, _selectedDate);

        window.Owner = this;

        if (window.ShowDialog() == true)
            await LoadProductsAsync();
    }

    // Создание красивой кнопки действия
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
            Padding = new Thickness(15, 10, 15, 10)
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
        {
            buttonBorder.Background = new SolidColorBrush(hoverColor);
        };

        button.MouseLeave += (s, e) =>
        {
            buttonBorder.Background = new SolidColorBrush(normalColor);
        };

        button.PreviewMouseDown += (s, e) =>
        {
            buttonBorder.Background = new SolidColorBrush(pressedColor);
        };

        button.PreviewMouseUp += (s, e) =>
        {
            buttonBorder.Background = new SolidColorBrush(hoverColor);
        };

        return button;
    }

    private async Task LoadProductsAsync()
    {
        string search = SearchBox.Text.Trim();

        List<Product> products =
            string.IsNullOrWhiteSpace(search)
                ? await _database.GetProductsByDateAsync(_selectedDate)
                : await _database.SearchProductsByDateAsync(
                    search, _selectedDate);

        ProductsPanel.Children.Clear();

        EmptyText.Text = string.IsNullOrWhiteSpace(search)
            ? "В этот день каталог пуст"
            : "Ничего не найдено";

        EmptyText.Visibility = products.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        foreach (Product product in products)
        {
            Border card = new Border
            {
                Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FFFFFF")),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(18),
                Margin = new Thickness(0, 0, 0, 12),
                BorderBrush = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#E8EDE5")),
                BorderThickness = new Thickness(1)
            };

            StackPanel content = new StackPanel();

            Border imageBorder = new Border
            {
                Width = 130,
                Height = 110,
                Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#F8FAF7")),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 0, 12)
            };

            if (!string.IsNullOrWhiteSpace(product.ImagePath) &&
                File.Exists(product.ImagePath))
            {
                BitmapImage bitmap = new BitmapImage();

                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(product.ImagePath);
                bitmap.EndInit();

                imageBorder.Child = new Image
                {
                    Source = bitmap,
                    Stretch = Stretch.UniformToFill
                };
            }
            else
            {
                imageBorder.Child = new TextBlock
                {
                    Text = "Нет фото",
                    Foreground = new SolidColorBrush(
                        (Color)ColorConverter.ConvertFromString("#87948A")),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 13
                };
            }

            content.Children.Add(imageBorder);

            content.Children.Add(new TextBlock
            {
                Text = product.Name,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#263B31"))
            });

            if (!string.IsNullOrWhiteSpace(product.Brand))
            {
                content.Children.Add(new TextBlock
                {
                    Text = product.Brand,
                    Foreground = new SolidColorBrush(
                        (Color)ColorConverter.ConvertFromString("#87948A")),
                    FontSize = 13,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }

            content.Children.Add(new TextBlock
            {
                Text = $"{product.Kcal100:0.#} ккал на 100 г",
                Foreground = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#78A889")),
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 7, 0, 0)
            });

            content.Children.Add(new TextBlock
            {
                Text = $"Белки: {product.Protein100:0.#} г | " +
                       $"Жиры: {product.Fat100:0.#} г | " +
                       $"Углеводы: {product.Carbs100:0.#} г",
                Foreground = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#87948A")),
                FontSize = 13,
                Margin = new Thickness(0, 5, 0, 14)
            });

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            // ИЗМЕНИТЬ
            Button editButton = CreateActionButton(
                "✎  Изменить",
                "#EAF2E9",
                "#527F64",
                "#DCEBDD",
                "#C9DEC9",
                new Thickness(0, 0, 9, 0));

            editButton.Click += async (s, e) =>
            {
                EditProductWindow window =
                    new EditProductWindow(_database, product);

                window.Owner = this;

                if (window.ShowDialog() == true)
                    await LoadProductsAsync();
            };

            // В ДНЕВНИК
            Button diaryButton = CreateActionButton(
                "+  В дневник",
                "#78A889",
                "#FFFFFF",
                "#659777",
                "#527F64",
                new Thickness(0, 0, 9, 0));

            diaryButton.Click += (s, e) =>
            {
                AddToDiaryWindow window =
                    new AddToDiaryWindow(
                        _database,
                        product,
                        _selectedDate);

                window.Owner = this;

                if (window.ShowDialog() == true)
                {
                    DialogResult = true;
                    Close();
                }
            };

            // УДАЛИТЬ
            Button deleteButton = CreateActionButton(
                "✕  Удалить",
                "#F8E9E7",
                "#B65D53",
                "#F3DAD7",
                "#EBC9C5",
                new Thickness(0));

            deleteButton.Click += async (s, e) =>
            {
                MessageBoxResult result = MessageBox.Show(
                    $"Удалить продукт «{product.Name}» из базы?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    await _database.DeleteProductAsync(product.Id);
                    await LoadProductsAsync();
                }
            };

            buttons.Children.Add(editButton);
            buttons.Children.Add(diaryButton);
            buttons.Children.Add(deleteButton);

            content.Children.Add(buttons);

            card.Child = content;

            ProductsPanel.Children.Add(card);
        }
    }
}
