using Slaktforskning.Models;

namespace Slaktforskning.Services;

public sealed class ArchiveVerificationService
{
    public const string ManifestFileName = "ZIP-SHA256.csv";

    private readonly ManifestVerificationService _verification = new();

    public Task<ManifestVerificationResult> VerifyAsync(
        string archiveDirectory,
        string? manifestPath = null,
        IProgress<IntegrityProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            archiveDirectory);

        cancellationToken.ThrowIfCancellationRequested();

        manifestPath ??= Path.Combine(
            archiveDirectory,
            ManifestFileName);

        return _verification.VerifyAsync(
            rootDirectory: archiveDirectory,
            manifestPath: manifestPath,
            mutableFiles: null,
            progress: progress,
            cancellationToken: cancellationToken);
    }
}