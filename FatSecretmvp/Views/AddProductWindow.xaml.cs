using System.Globalization;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;
using FatSecretmvp.Services;

namespace FatSecretmvp.Views;

public partial class AddProductWindow : Window
{
    private readonly DatabaseService _database;
    private readonly DateTime _selectedDate;

    private string? _selectedImagePath;

    public AddProductWindow(
        DatabaseService database,
        DateTime? selectedDate = null)
    {
        InitializeComponent();

        _database = database;
        _selectedDate = (selectedDate ?? DateTime.Today).Date;
    }

    private void ChooseImage_Click(
        object sender,
        RoutedEventArgs e)
    {
        OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Выберите фотографию продукта",
            Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.gif"
        };

        if (dialog.ShowDialog() == true)
        {
            _selectedImagePath = dialog.FileName;
            ShowImage(_selectedImagePath);
        }
    }

    private void RemoveImage_Click(
        object sender,
        RoutedEventArgs e)
    {
        _selectedImagePath = null;
        ProductImagePreview.Source = null;
    }

    private void ShowImage(string path)
    {
        BitmapImage image = new BitmapImage();

        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(path);
        image.EndInit();

        ProductImagePreview.Source = image;
    }

    private async void SaveProduct_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            MessageBox.Show("Введите название продукта.");
            return;
        }

        if (!TryParseNumber(CaloriesBox.Text, out double calories) ||
            !TryParseNumber(ProteinBox.Text, out double protein) ||
            !TryParseNumber(FatBox.Text, out double fat) ||
            !TryParseNumber(CarbsBox.Text, out double carbs))
        {
            MessageBox.Show("Введите корректные числовые значения.");
            return;
        }

        if (calories < 0 || protein < 0 || fat < 0 || carbs < 0)
        {
            MessageBox.Show("Значения не могут быть отрицательными.");
            return;
        }

        try
        {
            string? savedImagePath = null;

            if (!string.IsNullOrWhiteSpace(_selectedImagePath))
            {
                savedImagePath =
                    ProductImageStorage.SaveImage(_selectedImagePath);
            }

            Product product = new Product
            {
                Name = NameBox.Text.Trim(),

                Brand = string.IsNullOrWhiteSpace(BrandBox.Text)
                    ? null
                    : BrandBox.Text.Trim(),

                Kcal100 = calories,
                Protein100 = protein,
                Fat100 = fat,
                Carbs100 = carbs,

                Source = "own",
                CatalogDate = _selectedDate,
                ImagePath = savedImagePath
            };

            await _database.AddProductAsync(product);

            MessageBox.Show("Продукт успешно сохранён!");

            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Ошибка сохранения: " + ex.Message);
        }
    }

    private bool TryParseNumber(
        string value,
        out double result)
    {
        return double.TryParse(
            value,
            NumberStyles.Number,
            CultureInfo.CurrentCulture,
            out result);
    }
}