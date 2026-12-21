using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;
using FatSecretmvp.Services;
using FatSecretmvp.Views;

namespace FatSecretmvp;

public partial class MainWindow : Window
{
    private readonly DatabaseService _database;

    public MainWindow(DatabaseService database)
    {
        InitializeComponent();

        _database = database;

        PreviewKeyDown += MainWindow_PreviewKeyDown;

        DiaryDatePicker.SelectedDate = DateTime.Today;

        Loaded += MainWindow_Loaded;
    }

    // Первоначальная загрузка
    
private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
{
    try
    {
        await _database.InitializeAsync();
        await LoadDiaryAsync();
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"Ошибка инициализации базы данных:\n{ex.Message}",
            "Ошибка",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}


    // Загрузка дневника
    private async Task LoadDiaryAsync()
    {
        DateTime selectedDate =
            DiaryDatePicker.SelectedDate?.Date ?? DateTime.Today;

        List<DiaryEntry> entries =
            await _database.GetDiaryEntriesByDateAsync(selectedDate);

        List<Product> products =
            await _database.GetProductsAsync();

        double totalCalories = entries.Sum(e => e.Calories);
        double totalProtein = entries.Sum(e => e.Protein);
        double totalFat = entries.Sum(e => e.Fat);
        double totalCarbs = entries.Sum(e => e.Carbs);

        Profile? profile = await _database.GetProfileAsync();

        double targetCalories = 2000;
        double targetProtein = 0;
        double targetFat = 0;
        double targetCarbs = 0;

        if (profile != null)
        {
            try
            {
                NutritionResult target =
                    NutritionCalculator.Calculate(profile);

                targetCalories = target.Calories;
                targetProtein = target.Protein;
                targetFat = target.Fat;
                targetCarbs = target.Carbs;
            }
            catch (ArgumentException)
            {
            }
        }

        // Отображение итогов
        CaloriesSummaryText.Text =
            $"{totalCalories:0.#} / {targetCalories:0.#} ккал";

        ProteinSummaryText.Text =
            $"{totalProtein:0.#} / {targetProtein:0.#} г";

        FatSummaryText.Text =
            $"{totalFat:0.#} / {targetFat:0.#} г";

        CarbsSummaryText.Text =
            $"{totalCarbs:0.#} / {targetCarbs:0.#} г";

        CaloriesProgressBar.Maximum =
            Math.Max(targetCalories, 1);

        CaloriesProgressBar.Value =
            Math.Min(totalCalories, targetCalories);

        // Очистка приёмов пищи
        BreakfastPanel.Children.Clear();
        LunchPanel.Children.Clear();
        DinnerPanel.Children.Clear();
        SnackPanel.Children.Clear();

        // Отображение записей
        foreach (DiaryEntry entry in entries)
        {
            Product? product = products.FirstOrDefault(
                p => p.Id == entry.ProductId);

            string productName =
                product?.Name ?? "Неизвестный продукт";

            Grid itemPanel = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(5)
            };

            itemPanel.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(1, GridUnitType.Star)
                });

            itemPanel.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = GridLength.Auto
                });

            TextBlock item = new TextBlock
            {
                Text = $"{productName} - {entry.Grams:0.#} г - {entry.Calories:0.#} ккал",
                FontSize = 14,
                Margin = new Thickness(0, 5, 5, 5),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };

            Button deleteButton = new Button
            {
                Content = "Удалить",
                Width = 90,
                Height = 32,
                Background = new SolidColorBrush(
                    Color.FromRgb(248, 233, 231)),
                Foreground = new SolidColorBrush(
                    Color.FromRgb(182, 93, 83)),
                BorderThickness = new Thickness(0),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand,
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(8, 4, 8, 4)
            };

            deleteButton.Template = new ControlTemplate(typeof(Button))
            {
                VisualTree = CreateDeleteButtonVisualTree()
            };

            deleteButton.MouseEnter += (s, e) =>
            {
                deleteButton.Background = new SolidColorBrush(
                    Color.FromRgb(243, 218, 215));
            };

            deleteButton.MouseLeave += (s, e) =>
            {
                deleteButton.Background = new SolidColorBrush(
                    Color.FromRgb(248, 233, 231));
            };

            deleteButton.Click += async (sender, e) =>
            {
                MessageBoxResult result = MessageBox.Show(
                    "Удалить этот продукт из дневника?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    await _database.DeleteDiaryEntryAsync(entry.Id);
                    await LoadDiaryAsync();
                }
            };

            Grid.SetColumn(item, 0);
            Grid.SetColumn(deleteButton, 1);

            itemPanel.Children.Add(item);
            itemPanel.Children.Add(deleteButton);

            switch (entry.MealType)
            {
                case "breakfast":
                    BreakfastPanel.Children.Add(itemPanel);
                    break;

                case "lunch":
                    LunchPanel.Children.Add(itemPanel);
                    break;

                case "dinner":
                    DinnerPanel.Children.Add(itemPanel);
                    break;

                case "snack":
                    SnackPanel.Children.Add(itemPanel);
                    break;
            }
        }
        await LoadWaterAsync(selectedDate);
    }

    private async Task LoadWaterAsync(DateTime date)
    {
        List<WaterEntry> entries =
            await _database.GetWaterEntriesByDateAsync(date);

        int totalWater = entries.Sum(e => e.Milliliters);

        WaterTotalText.Text = $"{totalWater} / 2000 мл";

        WaterProgressBar.Maximum = 2000;
        WaterProgressBar.Value = Math.Min(totalWater, 2000);

        WaterEntriesPanel.Children.Clear();

        if (entries.Count == 0)
        {
            WaterEntriesPanel.Children.Add(new TextBlock
            {
                Text = "Пока нет записей о воде",
                FontSize = 12,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(135, 148, 138)),
                Margin = new Thickness(0, 5, 0, 0)
            });

            return;
        }

        foreach (WaterEntry entry in entries)
        {
            Grid row = new Grid
            {
                Margin = new Thickness(0, 4, 0, 4)
            };

            row.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(1, GridUnitType.Star)
            });

            row.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = GridLength.Auto
            });

            TextBlock amountText = new TextBlock
            {
                Text = $"💧  {entry.Milliliters} мл",
                FontSize = 13,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(38, 59, 49)),
                VerticalAlignment = VerticalAlignment.Center
            };


            Button deleteButton = new Button
            {
                Content = "Удалить",
                Width = 85,
                Height = 30,
                Padding = new Thickness(8, 4, 8, 4),
                Background = new SolidColorBrush(
                    Color.FromRgb(248, 233, 231)),
                Foreground = new SolidColorBrush(
                    Color.FromRgb(182, 93, 83)),
                BorderThickness = new Thickness(0),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand,
                Template = new ControlTemplate(typeof(Button))
                {
                    VisualTree = CreateDeleteButtonVisualTree()
                }
            };

            deleteButton.MouseEnter += (s, e) =>
            {
                deleteButton.Background = new SolidColorBrush(
                    Color.FromRgb(243, 218, 215));
            };

            deleteButton.MouseLeave += (s, e) =>
            {
                deleteButton.Background = new SolidColorBrush(
                    Color.FromRgb(248, 233, 231));
            };


            deleteButton.Click += async (sender, e) =>
            {
                await _database.DeleteWaterEntryAsync(entry.Id);
                await LoadWaterAsync(date);
            };

            Grid.SetColumn(amountText, 0);
            Grid.SetColumn(deleteButton, 1);

            row.Children.Add(amountText);
            row.Children.Add(deleteButton);

            WaterEntriesPanel.Children.Add(row);
        }
    }

    private async Task AddWaterAsync(int milliliters)
    {
        if (milliliters <= 0)
        {
            MessageBox.Show(
                "Укажи объём воды больше нуля.",
                "Некорректное значение",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        DateTime selectedDate =
            DiaryDatePicker.SelectedDate?.Date ?? DateTime.Today;

        WaterEntry entry = new WaterEntry
        {
            Date = selectedDate.Add(DateTime.Now.TimeOfDay),
            Milliliters = milliliters
        };

        await _database.AddWaterEntryAsync(entry);
        await LoadWaterAsync(selectedDate);
    }

    private async void AddWaterQuickButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is Button button &&
            int.TryParse(button.Tag?.ToString(), out int milliliters))
        {
            await AddWaterAsync(milliliters);
        }
    }

    private async void AddWaterCustomButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!int.TryParse(
            WaterAmountTextBox.Text,
            out int milliliters))
        {
            MessageBox.Show(
                "Введи объём воды целым числом в миллилитрах.",
                "Некорректное значение",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        await AddWaterAsync(milliliters);
        WaterAmountTextBox.Clear();
    }


    // Изменение даты
    private async void DiaryDatePicker_SelectedDateChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (_database == null || !IsLoaded)
            return;

        if (DiaryDatePicker.SelectedDate == null)
            return;

        await LoadDiaryAsync();
    }

    // Предыдущий день
    private void PreviousDayButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        DateTime currentDate =
            DiaryDatePicker.SelectedDate ?? DateTime.Today;

        DiaryDatePicker.SelectedDate =
            currentDate.AddDays(-1);
    }

    // Следующий день
    private void NextDayButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        DateTime currentDate =
            DiaryDatePicker.SelectedDate ?? DateTime.Today;

        DiaryDatePicker.SelectedDate =
            currentDate.AddDays(1);
    }

    // Переключение дат клавишами
    private void MainWindow_PreviewKeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is DatePicker)
            return;

        if (e.Key == Key.Left)
        {
            DiaryDatePicker.SelectedDate =
                (DiaryDatePicker.SelectedDate ?? DateTime.Today)
                .AddDays(-1);

            e.Handled = true;
        }
        else if (e.Key == Key.Right)
        {
            DiaryDatePicker.SelectedDate =
                (DiaryDatePicker.SelectedDate ?? DateTime.Today)
                .AddDays(1);

            e.Handled = true;
        }
    }

    // Каталог продуктов
    private async void ProductsButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        DateTime selectedDate =
            DiaryDatePicker.SelectedDate ?? DateTime.Today;

        ProductsWindow window =
            new ProductsWindow(_database, selectedDate);

        window.Owner = this;

        if (window.ShowDialog() == true)
        {
            await LoadDiaryAsync();
        }
    }

    // Рецепты
    private async void RecipesButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        RecipesWindow window =
            new RecipesWindow(_database);

        window.Owner = this;

        if (window.ShowDialog() == true)
        {
            await LoadDiaryAsync();
        }
    }

    // Избранные рецепты
    private void FavoritesButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        FavoritesWindow window =
            new FavoritesWindow(_database);

        window.Owner = this;
        window.ShowDialog();
    }

    // Профиль
    private void ProfileButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        ProfileWindow window =
            new ProfileWindow(_database);

        window.Owner = this;
        window.ShowDialog();
    }

    // Ограничения питания
    private void RestrictionButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        RestrictionsWindow window =
            new RestrictionsWindow(_database);

        window.Owner = this;
        window.ShowDialog();
    }

    // Генератор меню
    private void MealPlanButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        MealPlanWindow window =
            new MealPlanWindow(_database);

        window.Owner = this;
        window.ShowDialog();
    }
    private FrameworkElementFactory CreateDeleteButtonVisualTree()
    {
        FrameworkElementFactory border =
            new FrameworkElementFactory(typeof(Border));

        border.SetValue(
            Border.CornerRadiusProperty,
            new CornerRadius(9));

        border.SetValue(
            Border.BackgroundProperty,
            new TemplateBindingExtension(
                Button.BackgroundProperty));

        border.SetValue(
            Border.PaddingProperty,
            new TemplateBindingExtension(
                Button.PaddingProperty));

        FrameworkElementFactory content =
            new FrameworkElementFactory(typeof(ContentPresenter));

        content.SetValue(
            ContentPresenter.HorizontalAlignmentProperty,
            HorizontalAlignment.Center);

        content.SetValue(
            ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        content.SetValue(
            ContentPresenter.RecognizesAccessKeyProperty,
            true);

        border.AppendChild(content);

        return border;
    }
}
