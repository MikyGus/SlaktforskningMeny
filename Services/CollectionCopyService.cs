using System.Buffers;
using System.Diagnostics;
using System.Security.Cryptography;
using Slaktforskning.Models;

namespace Slaktforskning.Services;

public sealed class CollectionCopyService
{
    private const int BufferSize = 1024 * 1024;

    private readonly CollectionCopyPlanner _planner = new();

    private readonly CopyDestinationValidator _validator = new();

    private readonly IntegrityService _integrity = new();

    // --------------------------------------------------
    // Copy complete collection
    // --------------------------------------------------

    public async Task<CollectionCopyResult> CopyAsync(
        string sourceRoot,
        string destinationRoot,
        IProgress<CollectionCopyProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        string? temporaryRoot = null;

        int completedFiles = 0;

        long bytesCopied = 0;

        long totalBytes = 0;

        int totalFiles = 0;

        CollectionVerificationResult? verification = null;

        var createdFiles = new List<string>();

        var createdDirectories = new List<string>();

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            Report(
                CollectionCopyStage.Preparing);

            // ------------------------------------------
            // Create and validate fresh copy plan
            // ------------------------------------------

            CollectionCopyPlan plan =
                _planner.CreatePlan(
                    sourceRoot,
                    destinationRoot,
                    cancellationToken);

            destinationRoot = plan.DestinationRoot;

            totalBytes = plan.TotalBytes;

            totalFiles = plan.TotalFiles;

            var validation =
                _validator.Validate(plan);

            if (!validation.IsValid)
            {
                throw new IOException(
                    string.Join(
                        Environment.NewLine,
                        validation.Errors));
            }

            // ------------------------------------------
            // Create temporary destination
            // ------------------------------------------

            cancellationToken.ThrowIfCancellationRequested();

            string parent =
                Path.GetDirectoryName(destinationRoot)!;

            string temporaryCandidate = Path.Combine(
                parent,
                $".sf-partial-{Guid.NewGuid():N}");

            WindowsPathResolver.CreateNewDirectory(
                temporaryCandidate);

            temporaryRoot = temporaryCandidate;

            createdDirectories.Add(temporaryRoot);

            WindowsPathResolver
                .EnsureNoReparsePointsInAncestors(
                    temporaryRoot);

            // ------------------------------------------
            // Recreate collection directories
            // ------------------------------------------

            foreach (string relativeDirectory
                     in plan.Directories)
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

                string targetDirectory =
                    ManifestReader.ResolveFilePath(
                        temporaryRoot,
                        relativeDirectory);

                CreateTrackedDirectory(
                    temporaryRoot,
                    targetDirectory,
                    createdDirectories);
            }

            // ------------------------------------------
            // Copy and verify individual files
            // ------------------------------------------

            foreach (CollectionCopyFile file in plan.Files)
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

                string targetPath =
                    ManifestReader.ResolveFilePath(
                        temporaryRoot,
                        file.RelativePath);

                string targetParent =
                    Path.GetDirectoryName(targetPath)!;

                CreateTrackedDirectory(
                    temporaryRoot,
                    targetParent,
                    createdDirectories);

                string sourceParent =
                    Path.GetDirectoryName(
                        file.SourcePath)!;

                WindowsPathResolver
                    .EnsureNoReparsePointsInAncestors(
                        sourceParent);

                CollectionCopyPlanner
                    .EnsureNotReparsePoint(
                        file.SourcePath);

                long bytesBeforeFile = bytesCopied;

                string sourceHash =
                    await CopyFileAsync(
                        file,
                        targetPath,

                        fileCreated:
                            () => createdFiles.Add(
                                targetPath),

                        bytesProgress:
                            currentBytes =>
                            {
                                bytesCopied =
                                    bytesBeforeFile +
                                    currentBytes;

                                Report(
                                    CollectionCopyStage.Copying,
                                    file.RelativePath,
                                    currentBytes,
                                    file.Size);
                            },

                        cancellationToken)
                    .ConfigureAwait(false);

                bytesCopied = bytesBeforeFile + file.Size;

                // Verify destination against source hash.

                Report(
                    CollectionCopyStage.VerifyingFile,
                    file.RelativePath,
                    file.Size,
                    file.Size,
                    0);

                var verificationProgress =
                    new InlineProgress<IntegrityProgress>(
                        current =>
                        {
                            Report(
                                CollectionCopyStage
                                    .VerifyingFile,
                                file.RelativePath,
                                file.Size,
                                file.Size,
                                current.Percentage);
                        });

                IntegrityResult fileResult =
                    await _integrity.VerifyFileAsync(
                        targetPath,
                        sourceHash,
                        progress: verificationProgress,
                        cancellationToken:
                            cancellationToken)
                    .ConfigureAwait(false);

                if (fileResult.Status !=
                    IntegrityStatus.Valid)
                {
                    throw new IOException(
                        "Den kopierade filen kunde " +
                        "inte verifieras: " +
                        file.RelativePath +
                        $" ({fileResult.Status})");
                }

                File.SetLastWriteTimeUtc(
                    targetPath,
                    file.LastWriteTimeUtc);

                completedFiles++;

                Report(
                    CollectionCopyStage.Copying,
                    file.RelativePath,
                    file.Size,
                    file.Size);
            }

            // ------------------------------------------
            // Verify against original manifests
            // ------------------------------------------

            cancellationToken.ThrowIfCancellationRequested();

            Report(
                CollectionCopyStage.VerifyingCollection);

            var copiedCollection =
                new CollectionService(temporaryRoot);

            var collectionVerification =
                new CollectionVerificationService(
                    copiedCollection);

            var collectionProgress =
                new InlineProgress<
                    CollectionVerificationProgress>(
                    current =>
                    {
                        Report(
                            CollectionCopyStage
                                .VerifyingCollection,
                            current.CurrentFile?.FilePath
                                ?? current.TargetName,
                            verificationPercentage:
                                current.OverallPercentage);
                    });

            verification =
                await collectionVerification.VerifyAsync(
                    CollectionVerificationScope
                        .EntireCollection,

                    progress: collectionProgress,

                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (!verification.IsAcceptable)
            {
                throw new IOException(
                    "Den kopierade samlingen " +
                    "överensstämmer inte med " +
                    "samlingens kontrollsummemanifest.");
            }

            // ------------------------------------------
            // Finalize collection
            // ------------------------------------------

            cancellationToken.ThrowIfCancellationRequested();

            Report(
                CollectionCopyStage.Finalizing);

            WindowsPathResolver
                .EnsureNoReparsePointsInAncestors(
                    temporaryRoot);

            WindowsPathResolver
                .EnsureNoReparsePointsInAncestors(
                    parent);

            cancellationToken.ThrowIfCancellationRequested();

            // Directory.Move will not overwrite
            // an existing destination.

            Directory.Move(
                temporaryRoot,
                destinationRoot);

            temporaryRoot = null;

            stopwatch.Stop();

            Report(
                CollectionCopyStage.Completed);

            return new CollectionCopyResult(
                CollectionCopyStatus.Completed,
                destinationRoot,
                completedFiles,
                bytesCopied,
                stopwatch.Elapsed,
                Verification: verification);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            string? remainingDirectory =
                CleanupPartialCollection(
                    temporaryRoot,
                    createdFiles,
                    createdDirectories);

            stopwatch.Stop();

            return new CollectionCopyResult(
                CollectionCopyStatus.Cancelled,
                destinationRoot,
                completedFiles,
                bytesCopied,
                stopwatch.Elapsed,
                PartialDirectory: remainingDirectory,
                Verification: verification);
        }
        catch (Exception ex)
        {
            string? remainingDirectory =
                CleanupPartialCollection(
                    temporaryRoot,
                    createdFiles,
                    createdDirectories);

            stopwatch.Stop();

            return new CollectionCopyResult(
                CollectionCopyStatus.Failed,
                destinationRoot,
                completedFiles,
                bytesCopied,
                stopwatch.Elapsed,
                ErrorMessage: ex.Message,
                PartialDirectory: remainingDirectory,
                Verification: verification);
        }

        // ----------------------------------------------
        // Progress reporting helper
        // ----------------------------------------------

        void Report(
            CollectionCopyStage stage,
            string currentFile = "",
            long currentFileBytes = 0,
            long currentFileSize = 0,
            double? verificationPercentage = null)
        {
            progress?.Report(
                new CollectionCopyProgress(
                    currentFile,
                    completedFiles,
                    totalFiles,
                    bytesCopied,
                    totalBytes,
                    currentFileBytes,
                    currentFileSize,
                    stopwatch.Elapsed,
                    stage,
                    verificationPercentage));
        }
    }

    // --------------------------------------------------
    // Copy individual file and hash source bytes
    // --------------------------------------------------

    private static async Task<string> CopyFileAsync(
        CollectionCopyFile file,
        string destination,
        Action fileCreated,
        Action<long> bytesProgress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        EnsureSourceUnchanged(file);

        await using var source = new FileStream(
            file.SourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            BufferSize,
            FileOptions.Asynchronous |
            FileOptions.SequentialScan);

        if (source.Length != file.Size)
        {
            throw new IOException(
                "Källfilens storlek har förändrats: " +
                file.RelativePath);
        }

        await using var target = new FileStream(
            destination,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            BufferSize,
            FileOptions.Asynchronous |
            FileOptions.SequentialScan);

        fileCreated();

        using var hash =
            IncrementalHash.CreateHash(
                HashAlgorithmName.SHA256);

        byte[] buffer =
            ArrayPool<byte>.Shared.Rent(BufferSize);

        long copied = 0;

        try
        {
            bytesProgress(0);

            while (true)
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

                int read = await source.ReadAsync(
                    buffer.AsMemory(0, BufferSize),
                    cancellationToken)
                    .ConfigureAwait(false);

                if (read == 0)
                    break;

                hash.AppendData(
                    buffer,
                    0,
                    read);

                await target.WriteAsync(
                    buffer.AsMemory(0, read),
                    cancellationToken)
                    .ConfigureAwait(false);

                copied += read;

                bytesProgress(copied);
            }

            if (copied != file.Size)
            {
                throw new IOException(
                    "Källfilens storlek har förändrats " +
                    "under kopieringen: " +
                    file.RelativePath);
            }

            await target.FlushAsync(
                cancellationToken)
                .ConfigureAwait(false);

            cancellationToken
                .ThrowIfCancellationRequested();

            EnsureSourceUnchanged(file);

            return Convert.ToHexString(
                hash.GetHashAndReset());
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    // --------------------------------------------------
    // Detect source changes
    // --------------------------------------------------

    private static void EnsureSourceUnchanged(
        CollectionCopyFile file)
    {
        var current = new FileInfo(
            file.SourcePath);

        if (!current.Exists)
        {
            throw new FileNotFoundException(
                "Källfilen saknas.",
                file.SourcePath);
        }

        if (current.Length != file.Size ||
            current.LastWriteTimeUtc !=
                file.LastWriteTimeUtc)
        {
            throw new IOException(
                "Källfilen har förändrats sedan " +
                "kopieringen planerades: " +
                file.RelativePath);
        }
    }

    // --------------------------------------------------
    // Create tracked directories
    // --------------------------------------------------

    private static void CreateTrackedDirectory(
        string root,
        string directory,
        List<string> createdDirectories)
    {
        if (!CollectionCopyPlanner.IsSameOrWithin(
                directory,
                root))
        {
            throw new IOException(
                "Katalogen ligger utanför " +
                "den temporära samlingen.");
        }

        if (Directory.Exists(directory))
        {
            WindowsPathResolver
                .EnsureNoReparsePointsInAncestors(
                    directory);

            return;
        }

        string parent =
            Path.GetDirectoryName(directory)
            ?? throw new IOException(
                "Katalogens förälder saknas.");

        CreateTrackedDirectory(
            root,
            parent,
            createdDirectories);

        WindowsPathResolver.CreateNewDirectory(
            directory);

        createdDirectories.Add(directory);
    }

    // --------------------------------------------------
    // Safe cleanup of incomplete copy
    // --------------------------------------------------

    private static string? CleanupPartialCollection(
        string? temporaryRoot,
        IReadOnlyList<string> createdFiles,
        IReadOnlyList<string> createdDirectories)
    {
        if (temporaryRoot is null)
            return null;

        try
        {
            WindowsPathResolver
                .EnsureNoReparsePointsInAncestors(
                    temporaryRoot);
        }
        catch
        {
            // Do not attempt cleanup through an
            // unexpected or redirected directory.

            return temporaryRoot;
        }

        foreach (string file in createdFiles.Reverse())
        {
            try
            {
                if (!CollectionCopyPlanner.IsSameOrWithin(
                        file,
                        temporaryRoot))
                {
                    continue;
                }

                WindowsPathResolver
                    .EnsureNoReparsePointsInAncestors(
                        Path.GetDirectoryName(file)!);

                CollectionCopyPlanner
                    .EnsureNotReparsePoint(file);

                File.Delete(file);
            }
            catch
            {
                // Leave inaccessible or unexpected
                // files untouched.
            }
        }

        foreach (string directory
                 in createdDirectories.Reverse())
        {
            try
            {
                if (!CollectionCopyPlanner.IsSameOrWithin(
                        directory,
                        temporaryRoot))
                {
                    continue;
                }

                WindowsPathResolver
                    .EnsureNoReparsePointsInAncestors(
                        directory);

                // Never recursively delete a directory.

                Directory.Delete(
                    directory,
                    recursive: false);
            }
            catch
            {
                // Preserve directories containing
                // unexpected or inaccessible files.
            }
        }

        try
        {
            File.GetAttributes(temporaryRoot);

            return temporaryRoot;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch
        {
            return temporaryRoot;
        }
    }

    // --------------------------------------------------
    // Synchronous progress adapter
    // --------------------------------------------------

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