namespace FileAnalyzer.Core.Models;

public enum ScanPhase
{
    /// <summary>Обход каталогов и сбор списка файлов.</summary>
    Enumerating,

    /// <summary>Вычисление SHA-256 для файлов-кандидатов.</summary>
    Hashing,

    /// <summary>Сканирование завершено.</summary>
    Completed
}

/// <summary>
/// Снимок прогресса сканирования. Передаётся в UI через <see cref="IProgress{T}"/>.
/// </summary>
/// <param name="Phase">Текущая фаза.</param>
/// <param name="Processed">Обработано элементов в текущей фазе.</param>
/// <param name="Total">Всего элементов в текущей фазе (0 — если неизвестно).</param>
/// <param name="CurrentPath">Файл или каталог, с которым сейчас идёт работа.</param>
public sealed record ScanProgress(ScanPhase Phase, int Processed, int Total, string? CurrentPath)
{
    /// <summary>Прогресс в процентах (0..100).</summary>
    public double Percent => Total <= 0 ? 0 : Math.Clamp(Processed * 100.0 / Total, 0, 100);
}
