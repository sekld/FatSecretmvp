using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;

namespace FatSecretmvp.Views;

public partial class RestrictionsWindow : Window
{
    private readonly DatabaseService _database;

    public RestrictionsWindow(DatabaseService database)
    {
        InitializeComponent();
        _database = database;
        Loaded += RestrictionsWindow_Loaded;
    }

    private async void RestrictionsWindow_Loaded(object sender, RoutedEventArgs e)
    {
        RestrictionProfile? profile =
            await _database.GetRestrictionProfileAsync();

        if (profile == null)
            return;

        SetCheckboxes("Аллергии", profile.AllergiesJson);
        SetCheckboxes("Непереносимости", profile.IntolerancesJson);

        foreach (ComboBoxItem item in DietTypeComboBox.Items)
        {
            if (item.Tag?.ToString() == profile.DietType)
            {
                DietTypeComboBox.SelectedItem = item;
                break;
            }
        }

        ExcludeProductsBox.Text = JsonToText(profile.ExcludeProductsJson);
        PreferredProductsBox.Text = JsonToText(profile.PreferredProductsJson);
        DislikedProductsBox.Text = JsonToText(profile.DislikedProductsJson);
    }

    private void SetCheckboxes(string section, string? json)
    {
        List<string> selected = ReadJsonList(json);

        foreach (CheckBox checkBox in FindVisualChildren<CheckBox>(this))
        {
            if (checkBox.Tag is string tag && selected.Contains(tag))
                checkBox.IsChecked = true;
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child =
                System.Windows.Media.VisualTreeHelper.GetChild(parent, i);

            if (child is T typedChild)
                yield return typedChild;

            foreach (T descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }

    private static List<string> ReadJsonList(string? json)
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

    private static string JsonToText(string? json)
    {
        return string.Join(", ", ReadJsonList(json));
    }

    private static string TextToJson(string text)
    {
        List<string> values = text
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return JsonSerializer.Serialize(values);
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        List<string> allergies = new();
        List<string> intolerances = new();

        foreach (CheckBox checkBox in FindVisualChildren<CheckBox>(this))
        {
            if (checkBox.IsChecked != true || checkBox.Tag is not string tag)
                continue;

            if (new[] { "Молоко", "Орехи", "Яйца", "Рыба",
                        "Морепродукты", "Соя", "Пшеница" }.Contains(tag))
                allergies.Add(tag);

            if (new[] { "Лактоза", "Глютен", "Фруктоза" }.Contains(tag))
                intolerances.Add(tag);
        }

        RestrictionProfile profile = new()
        {
            AllergiesJson = JsonSerializer.Serialize(allergies),
            IntolerancesJson = JsonSerializer.Serialize(intolerances),
            DietType = (DietTypeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Обычное",
            ExcludeProductsJson = TextToJson(ExcludeProductsBox.Text),
            PreferredProductsJson = TextToJson(PreferredProductsBox.Text),
            DislikedProductsJson = TextToJson(DislikedProductsBox.Text)
        };

        await _database.SaveRestrictionProfileAsync(profile);

        MessageBox.Show(
            "Настройки питания сохранены!",
            "Успешно",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        DialogResult = true;
    }
}

