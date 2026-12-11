using CommunityToolkit.Mvvm.ComponentModel;
using FileAnalyzer.Core.Formatting;
using FileAnalyzer.Core.Models;

namespace FileAnalyzer.App.ViewModels;

/// <summary>
/// Один файл внутри группы дубликатов.
/// </summary>
public sealed partial class DuplicateFileViewModel : ObservableObject
{
    public DuplicateFileViewModel(FileEntry entry)
    {
        FullPath = entry.FullPath;
        Name = entry.Name;
        DirectoryPath = entry.DirectoryPath;
        Size = entry.Size;
    }

    public string FullPath { get; }

    public string Name { get; }

    public string DirectoryPath { get; }

    public long Size { get; }

    public string SizeText => ByteSize.Format(Size);

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
