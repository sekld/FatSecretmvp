using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Line = System.Windows.Shapes.Line;
using Polyline = System.Windows.Shapes.Polyline;
using Ellipse = System.Windows.Shapes.Ellipse;
using Microsoft.Win32;

using FatSecretmvp.Data.Repositories;
using FatSecretmvp.Models;

namespace FatSecretmvp.Views;

public partial class ProfileWindow : Window
{
    private readonly DatabaseService _database;
    private Profile _profile = new();
    private bool _profileLoaded;

    private List<WeightEntry> _weightEntries = new();

    private readonly string _avatarFolder =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "FatSecretmvp");

    private string AvatarPath =>
        Path.Combine(_avatarFolder, "profile_avatar.png");

    public ProfileWindow(DatabaseService database)
    {
        InitializeComponent();

        _database = database;

        WeightChartCanvas.SizeChanged += (s, e) =>
        {
            DrawWeightChart();
        };

        Loaded += async (sender, e) =>
        {
            LoadAvatar();

            WeightDatePicker.SelectedDate = DateTime.Today;

            Profile? saved = await _database.GetProfileAsync();

            if (saved != null)
            {
                _profile = saved;
                _profileLoaded = true;
                LoadProfile();
            }
            else
            {
                ActivityBox.SelectedIndex = 1;
                GoalBox.SelectedIndex = 1;
                BirthDatePicker.SelectedDate =
                    DateTime.Today.AddYears(-20);
            }

            await LoadWeightHistoryAsync();
        };
    }

    // =========================
    // ФОТОГРАФИЯ ПРОФИЛЯ
    // =========================

    private void LoadAvatar()
    {
        if (!File.Exists(AvatarPath))
        {
            ShowDefaultAvatar();
            return;
        }

        try
        {
            BitmapImage bitmap = new BitmapImage();

            bitmap.BeginInit();
            bitmap.UriSource = new Uri(AvatarPath);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();

            AvatarImage.Source = bitmap;
            AvatarImage.Visibility = Visibility.Visible;
            DefaultAvatarPanel.Visibility = Visibility.Collapsed;
        }
        catch
        {
            ShowDefaultAvatar();
        }
    }

    private void ChooseAvatar_Click(
        object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Выберите фотографию профиля",
            Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp",
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            Directory.CreateDirectory(_avatarFolder);

            BitmapImage bitmap = new BitmapImage();

            bitmap.BeginInit();
            bitmap.UriSource = new Uri(dialog.FileName);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();

            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (FileStream stream = new FileStream(
                       AvatarPath,
                       FileMode.Create,
                       FileAccess.Write))
            {
                encoder.Save(stream);
            }

            LoadAvatar();

            MessageBox.Show("Фотография профиля обновлена!");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось загрузить фотографию:\n" + ex.Message);
        }
    }

    private void RemoveAvatar_Click(
        object sender, RoutedEventArgs e)
    {
        try
        {
            if (File.Exists(AvatarPath))
                File.Delete(AvatarPath);

            ShowDefaultAvatar();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось удалить фотографию:\n" + ex.Message);
        }
    }

    private void ShowDefaultAvatar()
    {
        AvatarImage.Source = null;
        AvatarImage.Visibility = Visibility.Collapsed;
        DefaultAvatarPanel.Visibility = Visibility.Visible;
    }

    // =========================
    // ЗАГРУЗКА ПРОФИЛЯ
    // =========================

    private void LoadProfile()
    {
        NameBox.Text = _profile.Name;
        BirthDatePicker.SelectedDate = _profile.BirthDate;

        HeightBox.Text = _profile.HeightCm?.ToString();
        WeightBox.Text = _profile.CurrentWeightKg?.ToString();
        GoalWeightBox.Text = _profile.GoalWeightKg?.ToString();

        SelectByTag(SexBox, _profile.Sex);
        SelectByTag(ActivityBox, _profile.ActivityLevel);
        SelectByTag(GoalBox, _profile.GoalType);
    }

    private void SelectByTag(ComboBox combo, string? tag)
    {
        foreach (ComboBoxItem item in combo.Items)
        {
            if (item.Tag?.ToString() == tag)
            {
                combo.SelectedItem = item;
                return;
            }
        }
    }

    // =========================
    // СОХРАНЕНИЕ ПРОФИЛЯ
    // =========================

    private async void SaveProfile_Click(
        object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text) ||
            BirthDatePicker.SelectedDate == null ||
            !TryParseNumber(HeightBox.Text, out double height) ||
            !TryParseNumber(WeightBox.Text, out double weight) ||
            !TryParseNumber(GoalWeightBox.Text, out double goalWeight))
        {
            MessageBox.Show("Заполните все поля корректно.");
            return;
        }

        if (height <= 0 || weight <= 0 || goalWeight <= 0 ||
            BirthDatePicker.SelectedDate.Value.Date > DateTime.Today)
        {
            MessageBox.Show("Проверьте введённые значения.");
            return;
        }

        if (SexBox.SelectedItem is not ComboBoxItem sex ||
            ActivityBox.SelectedItem is not ComboBoxItem activity ||
            GoalBox.SelectedItem is not ComboBoxItem goal)
        {
            MessageBox.Show("Выберите пол, активность и цель.");
            return;
        }

        _profile.Name = NameBox.Text.Trim();
        _profile.BirthDate = BirthDatePicker.SelectedDate.Value;
        _profile.Sex = sex.Tag?.ToString();
        _profile.HeightCm = height;
        _profile.CurrentWeightKg = weight;
        _profile.GoalWeightKg = goalWeight;
        _profile.ActivityLevel =
            activity.Tag?.ToString() ?? "moderate";
        _profile.GoalType =
            goal.Tag?.ToString() ?? "maintain";

        await _database.SaveProfileAsync(_profile);

        _profileLoaded = true;

        // Если история ещё пустая, сохраним начальный вес.
        List<WeightEntry> entries =
            await _database.GetWeightEntriesAsync();

        if (entries.Count == 0)
        {
            await _database.AddWeightEntryAsync(new WeightEntry
            {
                Date = DateTime.Today,
                WeightKg = weight
            });
        }

        await LoadWeightHistoryAsync();

        MessageBox.Show("Профиль сохранён!");
        DialogResult = true;
        Close();
    }

    // =========================
    // ИСТОРИЯ ВЕСА
    // =========================

    private async Task LoadWeightHistoryAsync()
    {
        _weightEntries =
            await _database.GetWeightEntriesAsync();

        if (_weightEntries.Count > 0)
        {
            WeightEntry latest =
                _weightEntries.OrderByDescending(e => e.Date).First();

            double currentWeight =
                _profile.CurrentWeightKg ?? latest.WeightKg;

            CurrentWeightHistoryText.Text =
                $"{currentWeight:0.##} кг";
        }
        else
        {
            CurrentWeightHistoryText.Text =
                _profile.CurrentWeightKg.HasValue
                    ? $"{_profile.CurrentWeightKg.Value:0.##} кг"
                    : "— кг";
        }

        GoalWeightHistoryText.Text =
            _profile.GoalWeightKg.HasValue
                ? $"{_profile.GoalWeightKg.Value:0.##} кг"
                : "— кг";

        WeightHistoryPanel.Children.Clear();

        if (_weightEntries.Count == 0)
        {
            WeightHistoryPanel.Children.Add(new TextBlock
            {
                Text = "Пока нет измерений веса",
                FontSize = 12,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(135, 148, 138)),
                Margin = new Thickness(0, 5, 0, 5)
            });
        }
        else
        {
            foreach (WeightEntry entry in
                     _weightEntries.OrderByDescending(e => e.Date))
            {
                AddWeightHistoryRow(entry);
            }
        }

        DrawWeightChart();
    }

    private void AddWeightHistoryRow(WeightEntry entry)
    {
        Grid row = new Grid
        {
            Margin = new Thickness(0, 5, 0, 5)
        };

        row.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = new GridLength(1, GridUnitType.Star)
        });

        row.ColumnDefinitions.Add(new ColumnDefinition
        {
            Width = GridLength.Auto
        });

        StackPanel info = new StackPanel();

        info.Children.Add(new TextBlock
        {
            Text = $"{entry.WeightKg:0.##} кг",
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(
                Color.FromRgb(38, 59, 49))
        });

        info.Children.Add(new TextBlock
        {
            Text = entry.Date.ToString("dd.MM.yyyy"),
            FontSize = 11,
            Foreground = new SolidColorBrush(
                Color.FromRgb(135, 148, 138))
        });

        Button deleteButton = new Button
        {
            Content = "Удалить",
            Width = 85,
            Height = 30,
            Background = new SolidColorBrush(
                Color.FromRgb(248, 233, 231)),
            Foreground = new SolidColorBrush(
                Color.FromRgb(182, 93, 83)),
            BorderThickness = new Thickness(0),
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand,
            Template = new ControlTemplate(typeof(Button))
            {
                VisualTree = CreateDeleteButtonVisualTree()
            }
        };

        deleteButton.Click += async (sender, e) =>
        {
            MessageBoxResult result = MessageBox.Show(
                "Удалить это измерение веса?",
                "Удаление записи",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            await _database.DeleteWeightEntryAsync(entry.Id);
            await LoadWeightHistoryAsync();
        };

        Grid.SetColumn(info, 0);
        Grid.SetColumn(deleteButton, 1);

        row.Children.Add(info);
        row.Children.Add(deleteButton);

        WeightHistoryPanel.Children.Add(row);
    }

    private FrameworkElementFactory CreateDeleteButtonVisualTree()
    {
        FrameworkElementFactory border =
            new FrameworkElementFactory(typeof(Border));

        border.SetValue(
            Border.BackgroundProperty,
            new TemplateBindingExtension(Button.BackgroundProperty));

        border.SetValue(
            Border.CornerRadiusProperty,
            new CornerRadius(8));

        FrameworkElementFactory presenter =
            new FrameworkElementFactory(typeof(ContentPresenter));

        presenter.SetValue(
            ContentPresenter.HorizontalAlignmentProperty,
            HorizontalAlignment.Center);

        presenter.SetValue(
            ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        border.AppendChild(presenter);

        return border;
    }

    // =========================
    // ДОБАВЛЕНИЕ ИЗМЕРЕНИЯ
    // =========================

    private async void AddWeightEntry_Click(
        object sender, RoutedEventArgs e)
    {
        if (!TryParseNumber(NewWeightBox.Text, out double weight) ||
            weight <= 0)
        {
            MessageBox.Show(
                "Введи корректный вес больше нуля.",
                "Некорректное значение",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (WeightDatePicker.SelectedDate == null)
        {
            MessageBox.Show("Выбери дату измерения.");
            return;
        }

        DateTime date =
            WeightDatePicker.SelectedDate.Value.Date;

        if (date > DateTime.Today)
        {
            MessageBox.Show("Дата измерения не может быть в будущем.");
            return;
        }

        List<WeightEntry> existing =
            await _database.GetWeightEntriesAsync();

        DateTime? latestDate = existing.Count > 0
            ? existing.Max(e => e.Date.Date)
            : null;

        WeightEntry entry = new WeightEntry
        {
            Date = date,
            WeightKg = weight
        };

        await _database.AddWeightEntryAsync(entry);

        // Обновляем текущий вес, только если добавлено
        // самое новое измерение.
        if (latestDate == null || date >= latestDate.Value)
        {
            if (_profileLoaded)
            {
                _profile.CurrentWeightKg = weight;
                await _database.SaveProfileAsync(_profile);
                WeightBox.Text = weight.ToString(
                    CultureInfo.CurrentCulture);
            }
        }

        NewWeightBox.Clear();
        WeightDatePicker.SelectedDate = DateTime.Today;

        await LoadWeightHistoryAsync();
    }

    private bool TryParseNumber(string? value, out double result)
    {
        string normalized = (value ?? "").Trim().Replace(',', '.');

        return double.TryParse(
            normalized,
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out result);
    }

    // =========================
    // ГРАФИК ВЕСА
    // =========================

    private void DrawWeightChart()
    {
        if (WeightChartCanvas == null)
            return;

        WeightChartCanvas.Children.Clear();

        double width = WeightChartCanvas.ActualWidth;
        double height = WeightChartCanvas.ActualHeight;

        if (width <= 0 || height <= 0)
            return;

        if (_weightEntries.Count == 0)
        {
            TextBlock emptyText = new TextBlock
            {
                Text = "Добавь измерения, чтобы увидеть график",
                FontSize = 12,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(135, 148, 138))
            };

            WeightChartCanvas.Children.Add(emptyText);

            Canvas.SetLeft(emptyText, 15);
            Canvas.SetTop(emptyText, 80);

            return;
        }

        List<WeightEntry> entries =
            _weightEntries.OrderBy(e => e.Date).ToList();

        double left = 42;
        double right = 12;
        double top = 15;
        double bottom = 30;

        double chartWidth = Math.Max(10, width - left - right);
        double chartHeight = Math.Max(10, height - top - bottom);

        double minWeight = entries.Min(e => e.WeightKg);
        double maxWeight = entries.Max(e => e.WeightKg);

        if (Math.Abs(maxWeight - minWeight) < 0.01)
        {
            minWeight -= 1;
            maxWeight += 1;
        }
        else
        {
            double padding = (maxWeight - minWeight) * 0.2;
            minWeight -= padding;
            maxWeight += padding;
        }

        // Горизонтальные линии сетки и значения веса.
        for (int i = 0; i <= 4; i++)
        {
            double y = top + chartHeight * i / 4.0;

            Line gridLine = new Line
            {
                X1 = left,
                Y1 = y,
                X2 = left + chartWidth,
                Y2 = y,
                Stroke = new SolidColorBrush(
                    Color.FromRgb(232, 237, 229)),
                StrokeThickness = 1
            };

            WeightChartCanvas.Children.Add(gridLine);

            double value =
                maxWeight - (maxWeight - minWeight) * i / 4.0;

            TextBlock label = new TextBlock
            {
                Text = $"{value:0.#}",
                FontSize = 10,
                Foreground = new SolidColorBrush(
                    Color.FromRgb(135, 148, 138))
            };

            WeightChartCanvas.Children.Add(label);

            Canvas.SetLeft(label, 0);
            Canvas.SetTop(label, y - 7);
        }

        DateTime firstDate = entries.First().Date.Date;
        DateTime lastDate = entries.Last().Date.Date;

        double totalDays =
            Math.Max(1, (lastDate - firstDate).TotalDays);

        PointCollection points = new PointCollection();

        foreach (WeightEntry entry in entries)
        {
            double x = left +
                (entry.Date.Date - firstDate).TotalDays /
                totalDays * chartWidth;

            if (entries.Count == 1)
                x = left + chartWidth / 2;

            double y = top +
                (maxWeight - entry.WeightKg) /
                (maxWeight - minWeight) * chartHeight;

            points.Add(new Point(x, y));
        }

        if (points.Count > 1)
        {
            Polyline line = new Polyline
            {
                Points = points,
                Stroke = new SolidColorBrush(
                    Color.FromRgb(120, 168, 137)),
                StrokeThickness = 3,
                StrokeLineJoin = PenLineJoin.Round
            };

            WeightChartCanvas.Children.Add(line);
        }

        // Точки измерений.
        foreach (Point point in points)
        {
            Ellipse dot = new Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = new SolidColorBrush(
                    Color.FromRgb(82, 127, 100)),
                Stroke = Brushes.White,
                StrokeThickness = 2
            };

            WeightChartCanvas.Children.Add(dot);

            Canvas.SetLeft(dot, point.X - 4.5);
            Canvas.SetTop(dot, point.Y - 4.5);
        }

        // Подписи дат.
        TextBlock firstLabel = new TextBlock
        {
            Text = firstDate.ToString("dd.MM"),
            FontSize = 10,
            Foreground = new SolidColorBrush(
                Color.FromRgb(135, 148, 138))
        };

        TextBlock lastLabel = new TextBlock
        {
            Text = lastDate.ToString("dd.MM"),
            FontSize = 10,
            Foreground = new SolidColorBrush(
                Color.FromRgb(135, 148, 138))
        };

        WeightChartCanvas.Children.Add(firstLabel);
        WeightChartCanvas.Children.Add(lastLabel);

        Canvas.SetLeft(firstLabel, left);
        Canvas.SetTop(firstLabel, height - 20);

        Canvas.SetLeft(lastLabel, Math.Max(
            left, left + chartWidth - 38));

        Canvas.SetTop(lastLabel, height - 20);
    }
}
