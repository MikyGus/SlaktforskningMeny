using System.Diagnostics;
using Slaktforskning.Models;

namespace Slaktforskning.Services;

public sealed class CollectionVerificationService
{
    private readonly CollectionService _collection;
    private readonly ManifestReader _reader = new();
    private readonly ManifestVerificationService _verification = new();

    public CollectionVerificationService(
        CollectionService collection)
    {
        _collection = collection;
    }

    // --------------------------------------------------
    // Create verification targets
    // --------------------------------------------------

    public IReadOnlyList<VerificationTarget> CreateTargets(
        CollectionVerificationScope scope)
    {
        var targets = new List<VerificationTarget>();

        var programs = _collection.Config.Categories
            .SelectMany(c => c.Programs)
            .ToArray();

        if (scope is CollectionVerificationScope.ProgramFiles
            or CollectionVerificationScope.EntireCollection)
        {
            foreach (var program in programs)
            {
                string root =
                    _collection.Resolve(program.Directory);

                targets.Add(new VerificationTarget(
                    Name: program.Name,

                    RootDirectory: root,

                    ManifestPath: Path.Combine(
                        root,
                        "SHA256SUMS.csv"),

                    MutableFiles:
                        program.MutableFiles.ToArray(),

                    RequiredFiles:
                        new[] { program.Executable }));
            }
        }

        if (scope is CollectionVerificationScope.BackupArchives
            or CollectionVerificationScope.EntireCollection)
        {
            string root =
                _collection.Resolve("Säkerhetskopior");

            string[] requiredArchives = programs
                .Where(p =>
                    !string.IsNullOrWhiteSpace(
                        p.BackupArchive))
                .Select(p =>
                    Path.GetRelativePath(
                        root,
                        _collection.Resolve(
                            p.BackupArchive!)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            targets.Add(new VerificationTarget(
                Name: "Säkerhetskopior",

                RootDirectory: root,

                ManifestPath: Path.Combine(
                    root,
                    ArchiveVerificationService.ManifestFileName),

                MutableFiles: Array.Empty<string>(),

                RequiredFiles: requiredArchives,

                IsArchiveCollection: true));
        }

        return targets.AsReadOnly();
    }

    // --------------------------------------------------
    // Verify selected targets
    // --------------------------------------------------

    public async Task<CollectionVerificationResult> VerifyAsync(
        CollectionVerificationScope scope,
        IProgress<CollectionVerificationProgress>? progress = null,
        IProgress<VerificationTargetResult>? targetCompleted = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var stopwatch = Stopwatch.StartNew();

        var targets = CreateTargets(scope);

        var prepared = new List<PreparedTarget>();

        foreach (var target in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();

            prepared.Add(PrepareTarget(target));
        }

        int totalFiles = prepared.Sum(
            p => p.Entries.Count);

        int completedFiles = 0;
        int completedTargets = 0;

        var targetResults =
            new List<VerificationTargetResult>();

        foreach (var item in prepared)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var targetStopwatch = Stopwatch.StartNew();

            ManifestVerificationResult result;

            if (item.ErrorMessage is not null)
            {
                result = new ManifestVerificationResult(
                    item.Target.ManifestPath,
                    ManifestVerificationStatus.CannotVerify,
                    Array.Empty<IntegrityResult>(),
                    item.ErrorMessage);
            }
            else
            {
                var fileProgress =
                    new InlineProgress<IntegrityProgress>(
                        current =>
                        {
                            progress?.Report(
                                new CollectionVerificationProgress(
                                    item.Target.Name,
                                    completedTargets,
                                    targets.Count,
                                    completedFiles,
                                    totalFiles,
                                    current));
                        });

                result = await _verification.VerifyEntriesAsync(
                    rootDirectory:
                        item.Target.RootDirectory,

                    manifestPath:
                        item.Target.ManifestPath,

                    entries:
                        item.Entries,

                    mutableFiles:
                        item.Target.MutableFiles,

                    progress:
                        fileProgress,

                    fileCompleted:
                        _ =>
                        {
                            completedFiles++;

                            progress?.Report(
                                new CollectionVerificationProgress(
                                    item.Target.Name,
                                    completedTargets,
                                    targets.Count,
                                    completedFiles,
                                    totalFiles));
                        },

                    cancellationToken:
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            targetStopwatch.Stop();

            var targetResult =
                new VerificationTargetResult(
                    item.Target,
                    result,
                    targetStopwatch.Elapsed);

            targetResults.Add(targetResult);

            completedTargets++;

            targetCompleted?.Report(targetResult);

            progress?.Report(
                new CollectionVerificationProgress(
                    item.Target.Name,
                    completedTargets,
                    targets.Count,
                    completedFiles,
                    totalFiles));
        }

        stopwatch.Stop();

        return new CollectionVerificationResult(
            targetResults.AsReadOnly(),
            stopwatch.Elapsed);
    }

    // --------------------------------------------------
    // Read and validate manifests
    // --------------------------------------------------

    private PreparedTarget PrepareTarget(
        VerificationTarget target)
    {
        try
        {
            var entries = _reader.Read(
                target.ManifestPath);

            var listedPaths = new HashSet<string>(
                entries.Select(e => e.RelativePath),
                StringComparer.OrdinalIgnoreCase);

            foreach (string requiredFile
                     in target.RequiredFiles)
            {
                string normalized =
                    ManifestReader.NormalizeRelativePath(
                        requiredFile);

                if (!listedPaths.Contains(normalized))
                {
                    return new PreparedTarget(
                        target,
                        Array.Empty<ManifestEntry>(),
                        "Manifestet saknar en obligatorisk fil: " +
                        requiredFile);
                }
            }

            if (target.IsArchiveCollection)
            {
                var expected = new HashSet<string>(
                    target.RequiredFiles.Select(
                        ManifestReader.NormalizeRelativePath),
                    StringComparer.OrdinalIgnoreCase);

                if (expected.Count == 0 ||
                    !listedPaths.SetEquals(expected))
                {
                    return new PreparedTarget(
                        target,
                        Array.Empty<ManifestEntry>(),
                        "Manifestet överensstämmer inte med " +
                        "samlingens förväntade säkerhetskopior.");
                }
            }

            return new PreparedTarget(
                target,
                entries);
        }
        catch (Exception ex) when (
            ex is IOException
                or UnauthorizedAccessException
                or InvalidDataException
                or Microsoft.VisualBasic.FileIO
                    .MalformedLineException)
        {
            return new PreparedTarget(
                target,
                Array.Empty<ManifestEntry>(),
                ex.Message);
        }
    }

    // --------------------------------------------------
    // Internal models and helpers
    // --------------------------------------------------

    private sealed record PreparedTarget(
        VerificationTarget Target,
        IReadOnlyList<ManifestEntry> Entries,
        string? ErrorMessage = null);

    private sealed class InlineProgress<T> : IProgress<T>
    {
        private readonly Action<T> _handler;

        public InlineProgress(Action<T> handler)
        {
            _handler = handler;
        }

        public void Report(T value)
        {
            _handler(value);
        }
    }
}