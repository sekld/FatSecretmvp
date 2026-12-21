using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Data;
using FatSecretmvp.Models;
using FatSecretmvp.Services.Recipes;

namespace FatSecretmvp.Views;

public partial class MealPlanWindow
{
    private DateTime _selectedWeekDate = DateTime.Today;

    private DateTime GetWeekStart(DateTime date)
    {
        int difference = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-difference);
    }

    private void WeeklyPlan_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateWeeklyCalendar();
    }

    private void PreviousWeek_Click(object sender, RoutedEventArgs e)
    {
        _selectedWeekDate = _selectedWeekDate.AddDays(-7);
        UpdateWeeklyCalendar();
    }

    private void NextWeek_Click(object sender, RoutedEventArgs e)
    {
        _selectedWeekDate = _selectedWeekDate.AddDays(7);
        UpdateWeeklyCalendar();
    }

    // ШАБЛОН СКРУГЛЁННЫХ КНОПОК КАЛЕНДАРЯ


    private ControlTemplate CreateCalendarButtonTemplate()
    {
        FrameworkElementFactory border =
            new FrameworkElementFactory(typeof(Border));

        border.Name = "ButtonBorder";

        border.SetValue(
            Border.CornerRadiusProperty,
            new CornerRadius(12));

        border.SetBinding(
            Border.BackgroundProperty,
            new Binding(nameof(Control.Background))
            {
                RelativeSource = new RelativeSource(
                    RelativeSourceMode.TemplatedParent)
            });

        border.SetBinding(
            Border.BorderBrushProperty,
            new Binding(nameof(Control.BorderBrush))
            {
                RelativeSource = new RelativeSource(
                    RelativeSourceMode.TemplatedParent)
            });

        border.SetBinding(
            Border.BorderThicknessProperty,
            new Binding(nameof(Control.BorderThickness))
            {
                RelativeSource = new RelativeSource(
                    RelativeSourceMode.TemplatedParent)
            });

        FrameworkElementFactory content =
            new FrameworkElementFactory(typeof(ContentPresenter));

        content.SetValue(
            FrameworkElement.HorizontalAlignmentProperty,
            HorizontalAlignment.Center);

        content.SetValue(
            FrameworkElement.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        content.SetValue(
            ContentPresenter.RecognizesAccessKeyProperty,
            true);

        border.AppendChild(content);

        ControlTemplate template =
            new ControlTemplate(typeof(Button))
            {
                VisualTree = border
            };

        Trigger hoverTrigger = new Trigger
        {
            Property = Button.IsMouseOverProperty,
            Value = true
        };

        hoverTrigger.Setters.Add(
            new Setter(
                Border.BorderBrushProperty,
                new SolidColorBrush(Color.FromRgb(120, 168, 137)),
                "ButtonBorder"));

        template.Triggers.Add(hoverTrigger);

        Trigger pressedTrigger = new Trigger
        {
            Property = Button.IsPressedProperty,
            Value = true
        };

        pressedTrigger.Setters.Add(
            new Setter(
                UIElement.OpacityProperty,
                0.8,
                "ButtonBorder"));

        template.Triggers.Add(pressedTrigger);

        Trigger disabledTrigger = new Trigger
        {
            Property = Button.IsEnabledProperty,
            Value = false
        };

        disabledTrigger.Setters.Add(
            new Setter(
                UIElement.OpacityProperty,
                0.45,
                "ButtonBorder"));

        template.Triggers.Add(disabledTrigger);

        return template;
    }


    // ОБНОВЛЕНИЕ КАЛЕНДАРЯ

    private void UpdateWeeklyCalendar()
    {
        DateTime monday = GetWeekStart(_selectedWeekDate);
        DateTime sunday = monday.AddDays(6);

        WeeklyPeriodText.Text =
            $"{monday:dd.MM.yyyy} — {sunday:dd.MM.yyyy}";

        WeeklyDaysPanel.Children.Clear();

        string[] dayNames =
        {
            "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс"
        };

        for (int i = 0; i < 7; i++)
        {
            DateTime day = monday.AddDays(i);

            bool isSelected =
                day.Date == _selectedWeekDate.Date;

            bool isToday =
                day.Date == DateTime.Today;

            Brush background;
            Brush foreground;
            Brush borderBrush;
            Thickness borderThickness;

            if (isSelected)
            {
                // Выбранный день
                background = new SolidColorBrush(
                    Color.FromRgb(82, 127, 100));

                foreground = Brushes.White;

                borderBrush = new SolidColorBrush(
                    Color.FromRgb(82, 127, 100));

                borderThickness = new Thickness(1);
            }
            else if (isToday)
            {
                // Сегодняшний день
                background = new SolidColorBrush(
                    Color.FromRgb(232, 243, 232));

                foreground = new SolidColorBrush(
                    Color.FromRgb(82, 127, 100));

                borderBrush = new SolidColorBrush(
                    Color.FromRgb(120, 168, 137));

                borderThickness = new Thickness(1.5);
            }
            else
            {
                // Обычный день
                background = Brushes.White;

                foreground = new SolidColorBrush(
                    Color.FromRgb(38, 59, 49));

                borderBrush = new SolidColorBrush(
                    Color.FromRgb(232, 237, 229));

                borderThickness = new Thickness(1);
            }

            Button button = new Button
            {
                Content = $"{dayNames[i]}\n{day:dd.MM}",
                Tag = day,
                Width = 75,
                Height = 58,
                Margin = new Thickness(4),
                Padding = new Thickness(5),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Background = background,
                Foreground = foreground,
                BorderBrush = borderBrush,
                BorderThickness = borderThickness,
                Cursor = System.Windows.Input.Cursors.Hand,
                Template = CreateCalendarButtonTemplate()
            };

            button.Click += WeeklyDay_Click;

            WeeklyDaysPanel.Children.Add(button);
        }

        // Кнопка копирования меню

        Button copyButton = new Button
        {
            Content = "↗  Копировать меню",
            Width = 205,
            Height = 58,
            Margin = new Thickness(4),
            Padding = new Thickness(10, 5, 10, 5),
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Background = new SolidColorBrush(
                Color.FromRgb(220, 235, 221)),
            Foreground = new SolidColorBrush(
                Color.FromRgb(82, 127, 100)),
            BorderBrush = new SolidColorBrush(
                Color.FromRgb(200, 223, 201)),
            BorderThickness = new Thickness(1),
            Cursor = System.Windows.Input.Cursors.Hand,
            Template = CreateCalendarButtonTemplate()
        };

        copyButton.Click += CopyWeeklyMenu_Click;

        WeeklyDaysPanel.Children.Add(copyButton);

        SelectedWeekDayText.Text =
            $"Выбранный день: {_selectedWeekDate:dddd, dd MMMM yyyy}";
    }

    private void WeeklyDay_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.Tag is not DateTime selectedDate)
            return;

        _selectedWeekDate = selectedDate;
        UpdateWeeklyCalendar();
    }

    // КОПИРОВАНИЕ МЕНЮ НА ДРУГУЮ ДАТУ

    private async void CopyWeeklyMenu_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            var sourceEntries =
                await _database.GetWeeklyMealPlanByDateAsync(
                    _selectedWeekDate);

            if (sourceEntries.Count == 0)
            {
                MessageBox.Show(
                    "Сначала сохрани меню выбранного дня.",
                    "Копирование меню",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            DatePicker datePicker = new DatePicker
            {
                SelectedDate = _selectedWeekDate.AddDays(1),
                DisplayDate = _selectedWeekDate,
                FirstDayOfWeek = DayOfWeek.Monday,
                Height = 40,
                FontSize = 14
            };

            Button confirmButton = new Button
            {
                Content = "Скопировать меню",
                Padding = new Thickness(18, 10, 18, 10),
                Background = new SolidColorBrush(
                    Color.FromRgb(120, 168, 137)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };

            Window dialog = new Window
            {
                Title = "Копирование меню",
                Width = 380,
                Height = 210,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation =
                    WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = new SolidColorBrush(
                    Color.FromRgb(245, 247, 242))
            };

            StackPanel dialogPanel = new StackPanel
            {
                Margin = new Thickness(22)
            };

            dialogPanel.Children.Add(new TextBlock
            {
                Text = $"Копировать меню с {_selectedWeekDate:dd.MM.yyyy} на дату:",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(38, 59, 49)),
                Margin = new Thickness(0, 0, 0, 12)
            });

            dialogPanel.Children.Add(datePicker);

            confirmButton.Margin = new Thickness(0, 15, 0, 0);

            dialogPanel.Children.Add(confirmButton);

            dialog.Content = dialogPanel;

            confirmButton.Click += (_, _) =>
            {
                if (datePicker.SelectedDate.HasValue)
                    dialog.DialogResult = true;
            };

            if (dialog.ShowDialog() != true)
                return;

            if (!datePicker.SelectedDate.HasValue)
                return;

            DateTime targetDate =
                datePicker.SelectedDate.Value.Date;

            if (targetDate == _selectedWeekDate.Date)
            {
                MessageBox.Show(
                    "Нельзя копировать меню на ту же дату.",
                    "Копирование меню",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var existingEntries =
                await _database.GetWeeklyMealPlanByDateAsync(
                    targetDate);

            if (existingEntries.Count > 0)
            {
                MessageBoxResult overwriteResult =
                    MessageBox.Show(
                        $"На {targetDate:dd.MM.yyyy} уже есть меню.\n\n" +
                        "Заменить его скопированным меню?",
                        "Замена меню",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                if (overwriteResult != MessageBoxResult.Yes)
                    return;
            }

            await _database.DeleteWeeklyMealPlanByDateAsync(
                targetDate);

            foreach (var sourceEntry in sourceEntries)
            {
                var copiedEntry = new WeeklyMealPlanEntry
                {
                    Id = $"{targetDate:yyyyMMdd}_{sourceEntry.Category}",
                    Date = targetDate,
                    Category = sourceEntry.Category,
                    MealJson = sourceEntry.MealJson,
                    Servings = sourceEntry.Servings
                };

                await _database.SaveWeeklyMealPlanEntryAsync(
                    copiedEntry);
            }

            MessageBox.Show(
                $"Меню успешно скопировано!\n\n" +
                $"Откуда: {_selectedWeekDate:dd.MM.yyyy}\n" +
                $"Куда: {targetDate:dd.MM.yyyy}\n" +
                $"Блюд скопировано: {sourceEntries.Count}",
                "Копирование завершено",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось скопировать меню:\n{ex.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // СОХРАНЕНИЕ МЕНЮ НА ВЫБРАННЫЙ ДЕНЬ

    private async void SaveWeeklyMenu_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            int savedCount = 0;

            savedCount += await SaveMealAsync(
                "Завтрак",
                BreakfastIngredientsPanel,
                BreakfastDesiredServingsBox);

            savedCount += await SaveMealAsync(
                "Обед",
                LunchIngredientsPanel,
                LunchDesiredServingsBox);

            savedCount += await SaveMealAsync(
                "Ужин",
                DinnerIngredientsPanel,
                DinnerDesiredServingsBox);

            savedCount += await SaveMealAsync(
                "Перекус",
                SnackIngredientsPanel,
                SnackDesiredServingsBox);

            if (savedCount == 0)
            {
                MessageBox.Show(
                    "Сначала сгенерируй меню для выбранного дня.",
                    "Недельное меню",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            MessageBox.Show(
                $"Меню на {_selectedWeekDate:dd.MM.yyyy} сохранено.",
                "Недельное меню",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось сохранить меню:\n{ex.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async Task<int> SaveMealAsync(
        string category,
        Panel panel,
        TextBox servingsBox)
    {
        if (panel.Tag is not TheMealDbMeal meal)
            return 0;

        double servings = 1;

        if (double.TryParse(
            servingsBox.Text.Replace(',', '.'),
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out double parsed) && parsed > 0)
        {
            servings = parsed;
        }

        var entry = new WeeklyMealPlanEntry
        {
            Id = $"{_selectedWeekDate:yyyyMMdd}_{category}",
            Date = _selectedWeekDate.Date,
            Category = category,
            MealJson = JsonSerializer.Serialize(meal),
            Servings = servings
        };

        await _database.SaveWeeklyMealPlanEntryAsync(entry);

        return 1;
    }

    // ЗАГРУЗКА МЕНЮ НА ВЫБРАННУЮ ДАТУ

    private async void LoadWeeklyMenu_Click(
        object sender,
        RoutedEventArgs e)
    {
        try
        {
            var entries =
                await _database.GetWeeklyMealPlanByDateAsync(
                    _selectedWeekDate);

            if (entries.Count == 0)
            {
                ClearWeeklyMealPanels();
                UpdateDailyNutrition();

                MessageBox.Show(
                    "Для выбранного дня сохранённого меню нет.",
                    "Недельное меню",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            var products = await _database.GetProductsAsync();

            ClearWeeklyMealPanels();

            int restoredCount = 0;

            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.MealJson))
                    continue;

                TheMealDbMeal? meal =
                    JsonSerializer.Deserialize<TheMealDbMeal>(
                        entry.MealJson);

                if (meal == null ||
                    string.IsNullOrWhiteSpace(meal.Name))
                    continue;

                switch (entry.Category.Trim())
                {
                    case "Завтрак":
                        RestoreMeal(
                            meal, products,
                            BreakfastIngredientsPanel,
                            BreakfastNutritionText,
                            BreakfastDesiredServingsBox,
                            BreakfastText,
                            entry.Servings);
                        restoredCount++;
                        break;

                    case "Обед":
                        RestoreMeal(
                            meal, products,
                            LunchIngredientsPanel,
                            LunchNutritionText,
                            LunchDesiredServingsBox,
                            LunchText,
                            entry.Servings);
                        restoredCount++;
                        break;

                    case "Ужин":
                        RestoreMeal(
                            meal, products,
                            DinnerIngredientsPanel,
                            DinnerNutritionText,
                            DinnerDesiredServingsBox,
                            DinnerText,
                            entry.Servings);
                        restoredCount++;
                        break;

                    case "Перекус":
                        RestoreMeal(
                            meal, products,
                            SnackIngredientsPanel,
                            SnackNutritionText,
                            SnackDesiredServingsBox,
                            SnackText,
                            entry.Servings);
                        restoredCount++;
                        break;
                }
            }

            UpdateDailyNutrition();

            if (restoredCount == 0)
            {
                MessageBox.Show(
                    "Не удалось восстановить блюда из сохранённого меню.",
                    "Ошибка загрузки",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            MessageBox.Show(
                $"Восстановлено блюд: {restoredCount} из {entries.Count}.\n" +
                $"Дата: {_selectedWeekDate:dd.MM.yyyy}",
                "Недельное меню",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось загрузить меню:\n{ex.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // ВОССТАНОВЛЕНИЕ ОДНОГО БЛЮДА

    private void RestoreMeal(
        TheMealDbMeal meal,
        System.Collections.Generic.List<Product> products,
        StackPanel panel,
        TextBlock nutritionText,
        TextBox servingsBox,
        TextBlock mealText,
        double servings)
    {
        mealText.Text = meal.Name ?? "";

        DisplayIngredients(
            meal,
            MatchIngredients(meal, products),
            panel,
            nutritionText,
            servingsBox);

        servingsBox.Text = servings.ToString(
            System.Globalization.CultureInfo.InvariantCulture);
    }

    // РЕДАКТИРОВАНИЕ ОТДЕЛЬНОГО БЛЮДА

    private async void EditMeal_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.Tag is not string category)
            return;

        try
        {
            var favorites = await _database.GetFavoriteRecipesAsync();

            var meals = favorites
                .Where(f => !string.IsNullOrWhiteSpace(f.MealJson))
                .Select(f =>
                {
                    try
                    {
                        return JsonSerializer.Deserialize<TheMealDbMeal>(
                            f.MealJson);
                    }
                    catch
                    {
                        return null;
                    }
                })
                .Where(m =>
                    m != null &&
                    !string.IsNullOrWhiteSpace(m.Name))
                .ToList();

            if (meals.Count == 0)
            {
                MessageBox.Show(
                    "В избранном пока нет доступных рецептов.",
                    "Редактирование меню",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            StackPanel panel;
            TextBlock mealText;
            TextBlock nutritionText;
            TextBox servingsBox;

            switch (category)
            {
                case "Завтрак":
                    panel = BreakfastIngredientsPanel;
                    mealText = BreakfastText;
                    nutritionText = BreakfastNutritionText;
                    servingsBox = BreakfastDesiredServingsBox;
                    break;

                case "Обед":
                    panel = LunchIngredientsPanel;
                    mealText = LunchText;
                    nutritionText = LunchNutritionText;
                    servingsBox = LunchDesiredServingsBox;
                    break;

                case "Ужин":
                    panel = DinnerIngredientsPanel;
                    mealText = DinnerText;
                    nutritionText = DinnerNutritionText;
                    servingsBox = DinnerDesiredServingsBox;
                    break;

                case "Перекус":
                    panel = SnackIngredientsPanel;
                    mealText = SnackText;
                    nutritionText = SnackNutritionText;
                    servingsBox = SnackDesiredServingsBox;
                    break;

                default:
                    return;
            }

            ComboBox mealSelector = new ComboBox
            {
                ItemsSource = meals,
                DisplayMemberPath = "Name",
                SelectedIndex = 0,
                MinWidth = 340,
                Margin = new Thickness(0, 12, 0, 18)
            };

            Button confirmButton = new Button
            {
                Content = "Заменить блюдо",
                Padding = new Thickness(18, 10, 18, 10),
                Background = new SolidColorBrush(
                    Color.FromRgb(120, 168, 137)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };

            Window dialog = new Window
            {
                Title = $"Изменить: {category.ToLower()}",
                Width = 430,
                Height = 190,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation =
                    WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = new SolidColorBrush(
                    Color.FromRgb(245, 247, 242))
            };

            StackPanel dialogPanel = new StackPanel
            {
                Margin = new Thickness(22)
            };

            dialogPanel.Children.Add(new TextBlock
            {
                Text = "Выбери новый рецепт из избранного",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(38, 59, 49))
            });

            dialogPanel.Children.Add(mealSelector);
            dialogPanel.Children.Add(confirmButton);

            dialog.Content = dialogPanel;

            confirmButton.Click += (_, _) =>
            {
                if (mealSelector.SelectedItem != null)
                    dialog.DialogResult = true;
            };

            if (dialog.ShowDialog() != true)
                return;

            if (mealSelector.SelectedItem is not TheMealDbMeal selectedMeal)
                return;

            var products = await _database.GetProductsAsync();

            DisplayIngredients(
                selectedMeal,
                MatchIngredients(selectedMeal, products),
                panel,
                nutritionText,
                servingsBox);

            mealText.Text =
                await _translationService.TranslateAsync(
                    selectedMeal.Name ?? "");

            UpdateDailyNutrition();

            await SaveMealAsync(
                category,
                panel,
                servingsBox);

            MessageBox.Show(
                $"Блюдо «{mealText.Text}» сохранено на " +
                $"{_selectedWeekDate:dd.MM.yyyy}.",
                "Меню обновлено",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось изменить блюдо:\n{ex.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // УДАЛЕНИЕ ОТДЕЛЬНОГО БЛЮДА

    private async void DeleteMeal_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.Tag is not string category)
            return;

        try
        {
            StackPanel panel;
            TextBlock mealText;
            TextBlock nutritionText;
            TextBox servingsBox;

            switch (category)
            {
                case "Завтрак":
                    panel = BreakfastIngredientsPanel;
                    mealText = BreakfastText;
                    nutritionText = BreakfastNutritionText;
                    servingsBox = BreakfastDesiredServingsBox;
                    break;

                case "Обед":
                    panel = LunchIngredientsPanel;
                    mealText = LunchText;
                    nutritionText = LunchNutritionText;
                    servingsBox = LunchDesiredServingsBox;
                    break;

                case "Ужин":
                    panel = DinnerIngredientsPanel;
                    mealText = DinnerText;
                    nutritionText = DinnerNutritionText;
                    servingsBox = DinnerDesiredServingsBox;
                    break;

                case "Перекус":
                    panel = SnackIngredientsPanel;
                    mealText = SnackText;
                    nutritionText = SnackNutritionText;
                    servingsBox = SnackDesiredServingsBox;
                    break;

                default:
                    return;
            }

            if (panel.Tag is not TheMealDbMeal)
            {
                MessageBox.Show(
                    "В этом приёме пищи нет выбранного блюда.",
                    "Удаление блюда",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Удалить блюдо из раздела «{category}» " +
                $"на {_selectedWeekDate:dd.MM.yyyy}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            string entryId =
                $"{_selectedWeekDate:yyyyMMdd}_{category}";

            await _database.DeleteWeeklyMealPlanEntryAsync(entryId);

            panel.Children.Clear();
            panel.Tag = null;

            mealText.Text = "Блюдо не выбрано";
            nutritionText.Text = "КБЖУ не рассчитано.";
            servingsBox.Text = "1";

            UpdateDailyNutrition();

            MessageBox.Show(
                $"Блюдо из раздела «{category}» удалено.",
                "Меню обновлено",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось удалить блюдо:\n{ex.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // ОЧИСТКА ПАНЕЛЕЙ

    private void ClearWeeklyMealPanels()
    {
        BreakfastIngredientsPanel.Children.Clear();
        LunchIngredientsPanel.Children.Clear();
        DinnerIngredientsPanel.Children.Clear();
        SnackIngredientsPanel.Children.Clear();

        BreakfastIngredientsPanel.Tag = null;
        LunchIngredientsPanel.Tag = null;
        DinnerIngredientsPanel.Tag = null;
        SnackIngredientsPanel.Tag = null;

        BreakfastText.Text = "";
        LunchText.Text = "";
        DinnerText.Text = "";
        SnackText.Text = "";

        BreakfastNutritionText.Text = "";
        LunchNutritionText.Text = "";
        DinnerNutritionText.Text = "";
        SnackNutritionText.Text = "";

        BreakfastDesiredServingsBox.Text = "1";
        LunchDesiredServingsBox.Text = "1";
        DinnerDesiredServingsBox.Text = "1";
        SnackDesiredServingsBox.Text = "1";
    }
}
