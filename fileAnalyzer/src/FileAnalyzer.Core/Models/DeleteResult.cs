using FileAnalyzer.Core.Formatting;

namespace FileAnalyzer.Core.Models;

/// <summary>
/// Ошибка удаления конкретного файла.
/// </summary>
public sealed record DeletionFailure(string Path, string Message);

/// <summary>
/// Итог удаления выбранных файлов.
/// </summary>
public sealed record DeleteResult(
    IReadOnlyList<string> Deleted,
    IReadOnlyList<DeletionFailure> Failed,
    long FreedBytes)
{
    public int DeletedCount => Deleted.Count;

    public int FailedCount => Failed.Count;

    public string FreedText => ByteSize.Format(FreedBytes);
}
