namespace FileAnalyzer.Core.Models;

/// <summary>
/// Проблема, обнаруженная при сканировании (например, нет прав на чтение).
/// Сканирование при этом не прерывается.
/// </summary>
public sealed record ScanIssue(string Path, string Message);
