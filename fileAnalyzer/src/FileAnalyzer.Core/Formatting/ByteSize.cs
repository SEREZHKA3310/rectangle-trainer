using System.Globalization;

namespace FileAnalyzer.Core.Formatting;

/// <summary>
/// Человекочитаемое представление размера в байтах.
/// </summary>
public static class ByteSize
{
    private static readonly string[] Units = ["Б", "КБ", "МБ", "ГБ", "ТБ", "ПБ"];

    public static string Format(long bytes)
    {
        if (bytes < 0)
        {
            bytes = 0;
        }

        double value = bytes;
        var unit = 0;

        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0
            ? string.Create(CultureInfo.CurrentCulture, $"{bytes} {Units[unit]}")
            : string.Create(CultureInfo.CurrentCulture, $"{value:0.##} {Units[unit]}");
    }
}
