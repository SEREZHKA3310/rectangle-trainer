using FileAnalyzer.Core.Formatting;

namespace FileAnalyzer.Core.Models;

/// <summary>
/// Группа файлов с одинаковым содержимым (совпадают размер и SHA-256).
/// </summary>
public sealed class DuplicateGroup
{
    public DuplicateGroup(string hash, long size, IReadOnlyList<FileEntry> files)
    {
        Hash = hash;
        Size = size;
        Files = files;
    }

    /// <summary>SHA-256 содержимого, общий для всех файлов группы.</summary>
    public string Hash { get; }

    /// <summary>Размер каждого файла группы в байтах.</summary>
    public long Size { get; }

    public IReadOnlyList<FileEntry> Files { get; }

    public int Count => Files.Count;

    /// <summary>Сколько копий можно удалить, оставив одну.</summary>
    public int RedundantCount => Count > 1 ? Count - 1 : 0;

    /// <summary>Сколько места освободится, если оставить одну копию.</summary>
    public long WastedBytes => Size * RedundantCount;

    public string SizeText => ByteSize.Format(Size);

    public string WastedText => ByteSize.Format(WastedBytes);
}
