using FileAnalyzer.Core.Formatting;

namespace FileAnalyzer.Core.Models;

/// <summary>
/// Итог одного полного сканирования папки.
/// </summary>
public sealed record ScanResult(
    string RootPath,
    IReadOnlyList<DuplicateGroup> Groups,
    int ScannedFileCount,
    long ScannedBytes,
    int DuplicateFileCount,
    long ReclaimableBytes,
    int HashedFileCount,
    IReadOnlyList<ScanIssue> Issues,
    TimeSpan Elapsed)
{
    public int GroupCount => Groups.Count;

    public bool IsEmpty => Groups.Count == 0;

    public string ScannedBytesText => ByteSize.Format(ScannedBytes);

    public string ReclaimableText => ByteSize.Format(ReclaimableBytes);
}
