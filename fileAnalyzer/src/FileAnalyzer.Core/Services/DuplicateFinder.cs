using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using FileAnalyzer.Core.Models;

namespace FileAnalyzer.Core.Services;

/// <summary>
/// Двухступенчатый поиск дубликатов:
/// 1) группировка по размеру (быстро, только метаданные);
/// 2) вычисление SHA-256 только для групп с одинаковым размером.
/// </summary>
public sealed class DuplicateFinder : IDuplicateFinder
{
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(60);

    private readonly int _maxDegreeOfParallelism;

    public DuplicateFinder(int? maxDegreeOfParallelism = null)
    {
        _maxDegreeOfParallelism = Math.Max(1, maxDegreeOfParallelism ?? Math.Min(Environment.ProcessorCount, 8));
    }

    public async Task<ScanResult> FindDuplicatesAsync(
        string rootPath,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("Путь к папке не задан.", nameof(rootPath));
        }

        if (!Directory.Exists(rootPath))
        {
            throw new DirectoryNotFoundException($"Папка не найдена: {rootPath}");
        }

        var reporter = new ProgressReporter(progress, ProgressInterval);
        var stopwatch = Stopwatch.StartNew();
        var issues = new List<ScanIssue>();

        cancellationToken.ThrowIfCancellationRequested();
        var files = EnumerateFiles(rootPath, issues, reporter, cancellationToken);

        // Шаг 1: одинаковый размер — единственно возможные кандидаты на дубликат.
        var candidates = files
            .GroupBy(static file => file.Size)
            .Where(static group => group.Count() > 1)
            .SelectMany(static group => group)
            .ToList();

        reporter.Report(new ScanProgress(ScanPhase.Hashing, 0, candidates.Count, null), force: true);

        // Шаг 2: SHA-256 только для кандидатов, параллельно (файлы — I/O, поэтому
        // несколько потоков заметно ускоряют работу на SSD/NVMe).
        var hashes = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var hashingIssues = new ConcurrentBag<ScanIssue>();
        var processed = 0;

        await Parallel.ForEachAsync(
            candidates,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = _maxDegreeOfParallelism,
                CancellationToken = cancellationToken
            },
            async (file, token) =>
            {
                try
                {
                    hashes[file.FullPath] = await ComputeHashAsync(file.FullPath, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception exception) when (ErrorText.IsAccessOrIoError(exception))
                {
                    hashingIssues.Add(new ScanIssue(file.FullPath, ErrorText.Describe(exception)));
                }
                finally
                {
                    var done = Interlocked.Increment(ref processed);
                    reporter.Report(new ScanProgress(ScanPhase.Hashing, done, candidates.Count, file.FullPath));
                }
            }).ConfigureAwait(false);

        issues.AddRange(hashingIssues);

        var groups = candidates
            .Where(file => hashes.ContainsKey(file.FullPath))
            .GroupBy(file => (file.Size, Hash: hashes[file.FullPath]))
            .Where(static group => group.Count() > 1)
            .Select(static group => new DuplicateGroup(
                group.Key.Hash,
                group.Key.Size,
                group.OrderBy(file => file.FullPath, StringComparer.OrdinalIgnoreCase).ToList()))
            .OrderByDescending(static group => group.WastedBytes)
            .ThenByDescending(static group => group.Size)
            .ThenBy(static group => group.Files[0].Name, StringComparer.CurrentCulture)
            .ToList();

        var redundant = groups.Sum(static group => group.RedundantCount);
        var reclaimable = groups.Sum(static group => group.WastedBytes);

        reporter.Report(new ScanProgress(ScanPhase.Completed, 1, 1, null), force: true);

        return new ScanResult(
            rootPath,
            groups,
            files.Count,
            files.Sum(static file => file.Size),
            redundant,
            reclaimable,
            candidates.Count,
            issues,
            stopwatch.Elapsed);
    }

    /// <summary>
    /// Обход дерева каталогов без рекурсии. Ошибки чтения отдельной папки или файла
    /// записываются в <paramref name="issues"/> и не останавливают сканирование.
    /// </summary>
    private static List<FileEntry> EnumerateFiles(
        string rootPath,
        List<ScanIssue> issues,
        ProgressReporter reporter,
        CancellationToken cancellationToken)
    {
        var files = new List<FileEntry>();
        var pending = new Stack<string>();
        pending.Push(rootPath);

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = false,
            AttributesToSkip = 0,
            ReturnSpecialDirectories = false
        };

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDirectory = pending.Pop();

            List<FileSystemInfo> entries;
            try
            {
                entries = new DirectoryInfo(currentDirectory).EnumerateFileSystemInfos("*", options).ToList();
            }
            catch (Exception exception) when (ErrorText.IsAccessOrIoError(exception))
            {
                issues.Add(new ScanIssue(currentDirectory, ErrorText.Describe(exception)));
                continue;
            }

            foreach (var entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                switch (entry)
                {
                    case DirectoryInfo directory:
                        // Символические ссылки и junction-точки пропускаем,
                        // чтобы не уйти в цикл и не посчитать файлы дважды.
                        if ((directory.Attributes & FileAttributes.ReparsePoint) == 0)
                        {
                            pending.Push(directory.FullName);
                        }

                        break;

                    case FileInfo file:
                        try
                        {
                            files.Add(new FileEntry(
                                file.FullName,
                                file.Name,
                                file.DirectoryName ?? currentDirectory,
                                file.Length));
                        }
                        catch (Exception exception) when (ErrorText.IsAccessOrIoError(exception))
                        {
                            issues.Add(new ScanIssue(file.FullName, ErrorText.Describe(exception)));
                        }

                        break;
                }
            }

            reporter.Report(new ScanProgress(ScanPhase.Enumerating, files.Count, 0, currentDirectory));
        }

        return files;
    }

    private static async Task<string> ComputeHashAsync(string path, CancellationToken cancellationToken)
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.Open,
            Access = FileAccess.Read,
            Share = FileShare.Read,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan
        };

        await using var stream = new FileStream(path, options);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash);
    }

    /// <summary>
    /// Ограничивает частоту отчётов о прогрессе, чтобы не «заваливать» UI-поток.
    /// </summary>
    private sealed class ProgressReporter(IProgress<ScanProgress>? inner, TimeSpan interval)
    {
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly object _gate = new();
        private TimeSpan _lastReport;

        public void Report(ScanProgress value, bool force = false)
        {
            if (inner is null)
            {
                return;
            }

            lock (_gate)
            {
                if (!force && _clock.Elapsed - _lastReport < interval)
                {
                    return;
                }

                _lastReport = _clock.Elapsed;
            }

            inner.Report(value);
        }
    }
}
