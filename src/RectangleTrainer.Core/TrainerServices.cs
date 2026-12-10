using System.Text.Json;

namespace RectangleTrainer.Core;

public sealed class SettingsStore
{
    private readonly string? _path;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public SettingsStore()
    {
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
                   Enum.IsDefined(value.MeasurementMode)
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
