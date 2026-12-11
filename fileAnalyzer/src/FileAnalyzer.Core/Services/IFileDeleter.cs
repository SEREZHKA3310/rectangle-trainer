using FileAnalyzer.Core.Models;

namespace FileAnalyzer.Core.Services;

/// <summary>
/// Удаление файлов с отчётом об успехах и ошибках по каждому пути.
/// </summary>
public interface IFileDeleter
{
    Task<DeleteResult> DeleteAsync(
        IReadOnlyCollection<string> paths,
        CancellationToken cancellationToken = default);
}
