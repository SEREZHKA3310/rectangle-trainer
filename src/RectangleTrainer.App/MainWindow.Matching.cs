using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using RectangleTrainer.Core;

namespace RectangleTrainer.App;

public partial class MainWindow
{
    private readonly Button[] _figures = new Button[3];
    private readonly GeometryPreview[] _previews = new GeometryPreview[3];
    private readonly TextBlock[] _figureTitles = new TextBlock[3];
    private readonly TextBlock[] _dimensions = new TextBlock[3];
    private readonly TextBlock[] _assigned = new TextBlock[3];
    private readonly Button[] _options = new Button[3];
    private static readonly string[] LightTints = ["#087E82", "#A36413", "#7655BD"];
    private static readonly string[] LightPapers = ["#E3F5F0", "#FFF0D7", "#F1EAFB"];
    private static readonly string[] DarkPapers = ["#20403F", "#433B2D", "#39334E"];
    private static readonly string[] DarkTints = ["#6DE5D5", "#FFC968", "#C6A9FF"];

    private void CreateMatchCards()
    {
        for (var i = 0; i < 3; i++)
        {
            int index = i;
            var figure = new Button { Name = $"Figure{i + 1}" };
            AutomationProperties.SetAutomationId(figure, figure.Name);
            figure.Classes.Add("cardChoice");
            figure.Classes.Add("figureCard");
            var content = new StackPanel { Spacing = 2 };
            _figureTitles[i] = new TextBlock { TextAlignment = TextAlignment.Center, FontWeight = FontWeight.Bold };
            content.Children.Add(_figureTitles[i]);
            _previews[i] = new GeometryPreview { Height = 90, IsHitTestVisible = false };
            content.Children.Add(_previews[i]);
            _dimensions[i] = new TextBlock { TextAlignment = TextAlignment.Center, FontSize = 13 };
            content.Children.Add(_dimensions[i]);
            _assigned[i] = new TextBlock { TextAlignment = TextAlignment.Center, FontWeight = FontWeight.SemiBold, FontSize = 13 };
            content.Children.Add(_assigned[i]);
            figure.Content = content;
            figure.Click += (_, _) => SelectFigure(index);
            Grid.SetColumn(figure, i);
            FigureCards.Children.Add(figure);
            _figures[i] = figure;

            var option = new Button { Name = $"Option{i + 1}", HorizontalContentAlignment = HorizontalAlignment.Center };
            AutomationProperties.SetAutomationId(option, option.Name);
            option.Classes.Add("cardChoice");
            option.Click += (_, _) =>
            {
                if (_level?.Stage is MatchStage stage) AssignValue(stage.Options[index]);
            };
            Grid.SetColumn(option, i);
            AnswerCards.Children.Add(option);
            _options[i] = option;
        }
    }

    private void RefreshMatch(MatchStage stage)
    {
        var unit = Units(stage.Quantity);
        bool dark = _settings.Theme == AppTheme.Dark;
        StageKind.Text = "Сопоставление";
        TaskTitle.Text = stage.Quantity == TaskKind.Area ? "Найдите три площади" : "Найдите три периметра";
        TaskSubtitle.Text = "Выберите фигуру, затем карточку ответа или введите её число.";
        var columns = stage.Figures.Max(figure => figure.A);
        var rows = stage.Figures.Max(figure => figure.B);
        for (var i = 0; i < 3; i++)
        {
            var rectangle = stage.Figures[i];
            var answer = _level!.Assignments[i];
            var dimensionText = $"{rectangle.A} × {rectangle.B} ед.";
            bool selected = i == _selectedFigure;
            _figureTitles[i].Text = selected ? $"● Фигура {i + 1}" : $"Фигура {i + 1}";
            _dimensions[i].Text = dimensionText;
            _assigned[i].Text = answer.HasValue ? $"→ {answer} {unit}" : "Без пары";
            _previews[i].Figure = rectangle;
            _previews[i].Columns = columns;
            _previews[i].Rows = rows;
            _previews[i].Dark = dark;
            _previews[i].Tint = Color.Parse((dark ? DarkTints : LightTints)[i]);
            _previews[i].InvalidateVisual();
            _figures[i].Background = new SolidColorBrush(Color.Parse((dark ? DarkPapers : LightPapers)[i]));
            _figures[i].BorderBrush = selected ? Brush("InkBrush") : new SolidColorBrush(_previews[i].Tint, .55);
            _figures[i].BorderThickness = new Thickness(selected ? 3 : 1);
            AutomationProperties.SetName(_figures[i], $"Фигура {i + 1}, {dimensionText}, {_assigned[i].Text}" +
                (i == _selectedFigure ? ", выбрана" : ""));
            var owner = Enumerable.Range(0, 3).FirstOrDefault(n => _level.Assignments[n] == stage.Options[i], -1);
            var value = $"{stage.Options[i]} {unit}";
            _options[i].Content = new TextBlock
            {
                Text = owner < 0 ? value : $"{value} · №{owner + 1}", TextAlignment = TextAlignment.Center
            };
            _options[i].BorderBrush = Brush(owner < 0 ? "RuleBrush" : "ActionBrush");
            _options[i].Background = Brush(owner < 0 ? "CardBrush" : "SelectionBrush");
            AutomationProperties.SetName(_options[i], owner < 0 ? value : $"{value}, назначено фигуре {owner + 1}");
        }
    }

    private void SelectFigure(int index)
    {
        _selectedFigure = index;
        AnswerBox.Text = "";
        InputMessage.IsVisible = false;
        RefreshStage();
    }

    private void AssignValue(int value)
    {
        if (_level?.Assign(_selectedFigure, value) != true)
        {
            InputMessage.Text = "Используйте число с одной из трёх карточек.";
            InputMessage.IsVisible = true;
            return;
        }
        var next = Enumerable.Range(0, 3).FirstOrDefault(i => !_level.Assignments[i].HasValue, _selectedFigure);
        SelectFigure(next);
    }

    private void Assign_Click(object? sender, RoutedEventArgs e) => AssignTyped();
    private void AssignTyped()
    {
        if (int.TryParse(AnswerBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
        {
            AssignValue(value);
            return;
        }
        InputMessage.Text = "Введите целое число с карточки ответа.";
        InputMessage.IsVisible = true;
    }
}
