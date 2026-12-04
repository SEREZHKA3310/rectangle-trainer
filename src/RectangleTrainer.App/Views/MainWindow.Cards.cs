using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using RectangleTrainer.Core;

namespace RectangleTrainer.App;

public partial class MainWindow
{
    private readonly GeometryPreview[] _previews = new GeometryPreview[3];

    private void CreateProgressSegments()
    {
        for (var i = 0; i < LevelGenerator.Length; i++)
        {
            var segment = new Border { CornerRadius = new CornerRadius(4) };
            segment.Classes.Add("progressSegment");
            segment.Bind(CardClasses.ReachedProperty, new ReflectionBinding($"Progress[{i}].IsReached"));
            segment.Bind(CardClasses.CurrentProperty, new ReflectionBinding($"Progress[{i}].IsCurrent"));
            Grid.SetColumn(segment, i);
            ProgressTrack.Children.Add(segment);
        }
    }

    private void CreateMatchCards()
    {
        for (var i = 0; i < _previews.Length; i++)
        {
            var figurePath = $"Figures[{i}]";
            var figure = new Button { Name = $"Figure{i + 1}", Command = _viewModel.SelectFigureCommands[i] };
            AutomationProperties.SetAutomationId(figure, figure.Name);
            figure.Bind(AutomationProperties.NameProperty, new ReflectionBinding($"{figurePath}.AccessibleName"));
            figure.Classes.AddRange(["cardChoice", "figureCard", $"figureTone{i + 1}"]);
            figure.Bind(CardClasses.SelectedProperty, new ReflectionBinding($"{figurePath}.IsSelected"));

            var preview = new GeometryPreview { Height = 90, IsHitTestVisible = false };
            preview.Bind(GeometryPreview.FigureProperty, new ReflectionBinding($"{figurePath}.Figure"));
            preview.Bind(GeometryPreview.ColumnsProperty, new ReflectionBinding($"{figurePath}.Columns"));
            preview.Bind(GeometryPreview.RowsProperty, new ReflectionBinding($"{figurePath}.Rows"));
            preview.Bind(GeometryPreview.DarkProperty, new ReflectionBinding(nameof(_viewModel.Dark)));
            _previews[i] = preview;
            var content = new StackPanel { Spacing = 2 };
            content.Children.Add(CardText($"{figurePath}.Title", FontWeight.Bold));
            content.Children.Add(preview);
            content.Children.Add(CardText($"{figurePath}.Dimensions", fontSize: 13));
            content.Children.Add(CardText($"{figurePath}.Assignment", FontWeight.SemiBold, 13));
            figure.Content = content;
            Grid.SetColumn(figure, i);
            FigureCards.Children.Add(figure);

            var answerPath = $"Answers[{i}]";
            var option = new Button
            {
                Name = $"Option{i + 1}",
                Command = _viewModel.AssignOptionCommands[i],
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Content = CardText($"{answerPath}.Title")
            };
            AutomationProperties.SetAutomationId(option, option.Name);
            option.Bind(AutomationProperties.NameProperty, new ReflectionBinding($"{answerPath}.AccessibleName"));
            option.Classes.AddRange(["cardChoice", "answerCard"]);
            option.Bind(CardClasses.AssignedProperty, new ReflectionBinding($"{answerPath}.IsAssigned"));
            Grid.SetColumn(option, i);
            AnswerCards.Children.Add(option);
        }
    }

    private static TextBlock CardText(string path, FontWeight? weight = null, double? fontSize = null)
    {
        var label = new TextBlock { TextAlignment = TextAlignment.Center };
        if (weight.HasValue) label.FontWeight = weight.Value;
        if (fontSize.HasValue) label.FontSize = fontSize.Value;
        label.Bind(TextBlock.TextProperty, new ReflectionBinding(path));
        return label;
    }
}
