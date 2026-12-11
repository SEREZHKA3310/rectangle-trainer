using FileAnalyzer.Core.Models;

namespace FileAnalyzer.Core.Services;

/// <summary>
/// Удаляет файлы с диска. Ошибки по отдельным файлам собираются в результат,
/// остальные файлы удаляются.
/// </summary>
public sealed class FileDeleter : IFileDeleter
{
    public Task<DeleteResult> DeleteAsync(
        IReadOnlyCollection<string> paths,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);

        // Удаление — блокирующий I/O, поэтому уводим его с UI-потока.
        return Task.Run(() => DeleteCore(paths, cancellationToken), cancellationToken);
    }

    private static DeleteResult DeleteCore(IReadOnlyCollection<string> paths, CancellationToken cancellationToken)
    {
        var deleted = new List<string>();
        var failed = new List<DeletionFailure>();
        long freedBytes = 0;

        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                {
                    failed.Add(new DeletionFailure(path, "Файл уже удалён или не найден."));
                    continue;
                }

                var size = info.Length;
                info.Delete();

                deleted.Add(path);
                freedBytes += size;
            }
            catch (Exception exception) when (ErrorText.IsDeletionError(exception))
            {
                failed.Add(new DeletionFailure(path, ErrorText.Describe(exception)));
            }
        }

        return new DeleteResult(deleted, failed, freedBytes);
    }
}
