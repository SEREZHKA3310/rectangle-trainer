using System.Globalization;
using System.Text.Json;

namespace RectangleTrainer.Core;

public sealed class RectangleTaskGenerator(Random? random = null)
{
    private readonly Random _random = random ?? Random.Shared;
    public RectangleTask Generate(int maxWidth = 9, int maxHeight = 9) =>
        new(_random.Next(2, maxWidth + 1), _random.Next(2, maxHeight + 1));
}

public static class AnswerChecker
{
    public static AnswerResult Check(RectangleTask task, TaskKind kind, string? input)
    {
        if (!int.TryParse(input, NumberStyles.Integer, CultureInfo.CurrentCulture, out var answer) &&
            !int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out answer))
            return new(false, task.Answer(kind), "Введите целое число.");
        var expected = task.Answer(kind);
        return new(answer == expected, expected, answer == expected ? "Верно! Отличная работа." : "Пока неверно. Попробуйте ещё раз или посмотрите ответ.");
    }
}

public sealed class StatisticsTracker
{
    public int Correct { get; private set; }
    public int Incorrect { get; private set; }
    public void Record(bool correct) { if (correct) Correct++; else Incorrect++; }
    public TrainerStatistics Snapshot() => new(Correct, Incorrect);
}

public sealed class SettingsStore
{
    private readonly string? _path;
    public string? FilePath => _path;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public SettingsStore(string? path = null)
    {
        if (path != null) { _path = path; return; }
        // New profiles may not have an ApplicationData directory until the first save.
        var directory = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        if (Path.IsPathFullyQualified(directory))
            _path = Path.Combine(directory, "RectangleTrainer", "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (_path is null || !File.Exists(_path)) return new();
            var value = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path));
            return value is not null &&
                   Enum.IsDefined(value.TaskKind) &&
                   Enum.IsDefined(value.MeasurementMode) && Enum.IsDefined(value.Theme) &&
                   value.AccentColor is { Length: 7 } color && color[0] == '#' &&
                   color.Skip(1).All(Uri.IsHexDigit)
                ? value : new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        { return new(); }
    }

    public void Save(AppSettings settings)
    {
        if (_path is null) throw new IOException("Не удалось определить пользовательский каталог настроек.");
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temporary, _path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}

public sealed record CommandLineOptions(TaskKind? TaskKind, MeasurementMode? MeasurementMode)
{
    public static CommandLineOptions Parse(string[] args)
    {
        TaskKind? kind = null;
        MeasurementMode? measure = null;
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i].ToLowerInvariant();
            if (arg is not ("--task" or "--measure") || i + 1 >= args.Length)
                throw new ArgumentException($"Неизвестный параметр или отсутствует значение: {args[i]}");
            var value = args[++i].ToLowerInvariant();
            if (arg == "--task") kind = value switch { "perimeter" => global::RectangleTrainer.Core.TaskKind.Perimeter, "area" => global::RectangleTrainer.Core.TaskKind.Area, _ => throw new ArgumentException("--task: perimeter или area") };
            else measure = value switch { "points" => global::RectangleTrainer.Core.MeasurementMode.GridPoints, "sides" => global::RectangleTrainer.Core.MeasurementMode.SideLengths, _ => throw new ArgumentException("--measure: points или sides") };
        }
        return new(kind, measure);
    }

    public AppSettings ApplyTo(AppSettings saved) => saved with
    {
        MeasurementMode = MeasurementMode ?? saved.MeasurementMode
    };

}
