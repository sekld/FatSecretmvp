using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;
using FatSecretmvp.Services;

namespace FatSecretmvp.Views;

public partial class EditProductWindow : Window
{
    private readonly DatabaseService _database;
    private readonly Product _product;

    private string? _selectedImagePath;
    private bool _removeImage;

    public EditProductWindow(
        DatabaseService database,
        Product product)
    {
        InitializeComponent();

        _database = database;
        _product = product;

        NameBox.Text = product.Name;
        BrandBox.Text = product.Brand ?? "";

        CaloriesBox.Text =
            product.Kcal100.ToString(CultureInfo.CurrentCulture);

        ProteinBox.Text =
            product.Protein100.ToString(CultureInfo.CurrentCulture);

        FatBox.Text =
            product.Fat100.ToString(CultureInfo.CurrentCulture);

        CarbsBox.Text =
            product.Carbs100.ToString(CultureInfo.CurrentCulture);

        if (!string.IsNullOrWhiteSpace(product.ImagePath) &&
            File.Exists(product.ImagePath))
        {
            ShowImage(product.ImagePath);
        }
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
            _removeImage = false;

            ShowImage(_selectedImagePath);
        }
    }

    private void RemoveImage_Click(
        object sender,
        RoutedEventArgs e)
    {
        _selectedImagePath = null;
        _removeImage = true;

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

    private async void SaveChanges_Click(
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

        _product.Name = NameBox.Text.Trim();

        _product.Brand = string.IsNullOrWhiteSpace(BrandBox.Text)
            ? null
            : BrandBox.Text.Trim();

        _product.Kcal100 = calories;
        _product.Protein100 = protein;
        _product.Fat100 = fat;
        _product.Carbs100 = carbs;

        try
        {
            if (_removeImage)
            {
                _product.ImagePath = null;
            }
            else if (!string.IsNullOrWhiteSpace(_selectedImagePath))
            {
                _product.ImagePath =
                    ProductImageStorage.SaveImage(_selectedImagePath);
            }

            await _database.UpdateProductAsync(_product);

            MessageBox.Show("Изменения успешно сохранены!");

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