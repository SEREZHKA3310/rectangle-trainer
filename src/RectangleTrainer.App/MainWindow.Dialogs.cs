using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using RectangleTrainer.Core;

namespace RectangleTrainer.App;

public partial class MainWindow
{
    private static readonly (string Title, string Color)[] Accents =
        [("Лазурная", "#1599D6"), ("Мятная", "#25A76A"), ("Сиреневая", "#8157D8")];

    private void ChangeInteraction(MeasurementMode mode)
    {
        _saved.MeasurementMode = _settings.MeasurementMode = mode;
        Persist();
        Refresh();
    }

    private void Persist()
    {
        try { _store.Save(_saved); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Keep the controls usable if the user cannot write to the configuration directory.
            StorageMessage.Text = "Сохранить настройки в файл не удалось. Выбор действует до выхода.";
            StorageMessage.IsVisible = true;
        }
    }

    private void Settings_Click(object? sender, RoutedEventArgs e)
    {
        if (_dialog != null) return;
        var panel = new StackPanel { Spacing = 8 };
        var mode = AddChoice(panel, "Режим игры", "ModeBox",
            [ModeName(TrainerMode.Quiz), ModeName(TrainerMode.Learning)], (int)_mode);
        if (_level is { Finished: false })
        {
            var notice = new TextBlock { Text = "Смена режима начнёт новый уровень с первого этапа." };
            notice.Classes.Add("caption");
            panel.Children.Add(notice);
        }
        var measure = AddChoice(panel, "Управление прямоугольником", "SettingsMeasureBox",
            ["Перетаскивать за точки", "Перетаскивать за стороны"], (int)_settings.MeasurementMode);
        var theme = AddChoice(panel, "Тема", "ThemeBox", ["Светлая", "Тёмная"], (int)_settings.Theme);
        var colors = Accents.ToList();
        var colorIndex = colors.FindIndex(entry => entry.Color.Equals(_settings.AccentColor, StringComparison.OrdinalIgnoreCase));
        if (colorIndex < 0)
        {
            colorIndex = colors.Count;
            colors.Add(("Сохранённая", _settings.AccentColor));
        }
        var color = AddChoice(panel, "Цветовая схема", "AccentBox", colors.Select(entry => entry.Title).ToArray(), colorIndex);
        mode.SelectionChanged += (_, _) =>
        {
            if (mode.SelectedIndex < 0 || (TrainerMode)mode.SelectedIndex == _mode) return;
            _mode = (TrainerMode)mode.SelectedIndex;
            if (_level is { Finished: false }) Start(); else Refresh();
        };
        measure.SelectionChanged += (_, _) =>
        {
            if (measure.SelectedIndex >= 0) ChangeInteraction((MeasurementMode)measure.SelectedIndex);
        };
        theme.SelectionChanged += (_, _) =>
        {
            if (theme.SelectedIndex < 0) return;
            _saved.Theme = _settings.Theme = (AppTheme)theme.SelectedIndex;
            UpdateAppearance();
        };
        color.SelectionChanged += (_, _) =>
        {
            if (color.SelectedIndex < 0) return;
            _saved.AccentColor = _settings.AccentColor = colors[color.SelectedIndex].Color;
            UpdateAppearance();
        };
        ShowSettings(panel);
    }

    private void UpdateAppearance()
    {
        Appearance.Apply(Application.Current!, _settings);
        Persist();
        Refresh();
    }

    private static ComboBox AddChoice(StackPanel panel, string label, string name, string[] labels, int index)
    {
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 5, 0, 0) });
        var box = new ComboBox { Name = name, ItemsSource = labels, SelectedIndex = index, HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(box, label);
        AutomationProperties.SetAutomationId(box, name);
        panel.Children.Add(box);
        return box;
    }

    private async void ShowSettings(StackPanel panel)
    {
        var window = new Window
        {
            Title = "Настройки", Width = 470, Height = 480,
            MinWidth = 340, MinHeight = 300, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        _dialog = window;
        var frame = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(20), RowSpacing = 10 };
        frame.Children.Add(new TextBlock { Text = window.Title, FontWeight = Avalonia.Media.FontWeight.Bold, FontSize = 25 });
        var scroll = new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 1);
        frame.Children.Add(scroll);
        var close = new Button { Content = "Готово", HorizontalAlignment = HorizontalAlignment.Right };
        close.Classes.Add("primary");
        close.Click += (_, _) => window.Close();
        Grid.SetRow(close, 2);
        frame.Children.Add(close);
        window.Content = frame;
        window.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { window.Close(); e.Handled = true; }
        };
        try { await window.ShowDialog(this); }
        finally { _dialog = null; }
    }
}
