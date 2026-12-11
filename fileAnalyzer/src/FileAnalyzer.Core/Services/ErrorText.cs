namespace FileAnalyzer.Core.Services;

/// <summary>
/// Единое описание исключений файловой системы для сообщений пользователю.
/// </summary>
internal static class ErrorText
{
    public static bool IsAccessOrIoError(Exception exception) => exception is
        UnauthorizedAccessException or IOException or System.Security.SecurityException;

    public static bool IsDeletionError(Exception exception) => exception is
        UnauthorizedAccessException or IOException or System.Security.SecurityException
        or ArgumentException or NotSupportedException;

    public static string Describe(Exception exception) => exception switch
    {
        UnauthorizedAccessException => "Нет доступа к файлу или каталогу.",
        System.Security.SecurityException => "Недостаточно прав для доступа.",
        DirectoryNotFoundException => "Каталог не найден.",
        FileNotFoundException => "Файл не найден.",
        PathTooLongException => "Слишком длинный путь.",
        IOException io when io.HResult == unchecked((int)0x80070020) => "Файл занят другим процессом.",
        IOException io => io.Message,
        _ => exception.Message
    };
}
