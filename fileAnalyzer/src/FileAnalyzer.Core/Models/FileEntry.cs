using FileAnalyzer.Core.Formatting;

namespace FileAnalyzer.Core.Models;

/// <summary>
/// Описание одного файла, найденного при сканировании.
/// </summary>
public sealed record FileEntry(string FullPath, string Name, string DirectoryPath, long Size)
{
    public string SizeText => ByteSize.Format(Size);
}
