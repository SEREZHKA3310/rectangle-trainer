using FileAnalyzer.Core.Models;

namespace FileAnalyzer.Core.Services;

/// <summary>
/// Поиск файлов с одинаковым содержимым внутри каталога (включая вложенные).
/// </summary>
public interface IDuplicateFinder
{
    /// <summary>
    /// Асинхронно сканирует каталог и возвращает группы дубликатов.
    /// Ошибки доступа к отдельным файлам не прерывают сканирование,
    /// а попадают в <see cref="ScanResult.Issues"/>.
    /// </summary>
    Task<ScanResult> FindDuplicatesAsync(
        string rootPath,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
