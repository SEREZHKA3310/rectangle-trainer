namespace FileAnalyzer.App.Common;

/// <summary>
/// Склонение русских существительных по числу.
/// </summary>
public static class Plural
{
    public static string Ru(int count, string one, string few, string many)
    {
        var abs = Math.Abs(count);
        var lastTwo = abs % 100;

        if (lastTwo is >= 11 and <= 14)
        {
            return many;
        }

        return (abs % 10) switch
        {
            1 => one,
            2 or 3 or 4 => few,
            _ => many
        };
    }

    public static string Files(int count) => $"{count} {Ru(count, "файл", "файла", "файлов")}";

    public static string Copies(int count) => $"{count} {Ru(count, "копия", "копии", "копий")}";

    public static string Groups(int count) => $"{count} {Ru(count, "группа", "группы", "групп")}";
}
