using Microsoft.VisualBasic.FileIO;
using Slaktforskning.Models;

namespace Slaktforskning.Services;

public sealed class ManifestVerificationService
{
    private readonly ManifestReader _reader = new();
    private readonly IntegrityService _integrity = new();

    public async Task<ManifestVerificationResult> VerifyAsync(
        string rootDirectory,
        string manifestPath,
        IEnumerable<string>? mutableFiles = null,
        IProgress<IntegrityProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<ManifestEntry> entries;

        try
        {
            entries = _reader.Read(manifestPath);
        }
        catch (Exception ex) when (
            ex is IOException
                or UnauthorizedAccessException
                or InvalidDataException
                or MalformedLineException)
        {
            return new ManifestVerificationResult(
                manifestPath,
                ManifestVerificationStatus.CannotVerify,
                Array.Empty<IntegrityResult>(),
                ex.Message);
        }

        var mutablePaths = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        if (mutableFiles is not null)
        {
            foreach (string mutableFile in mutableFiles)
            {
                mutablePaths.Add(
                    ManifestReader.NormalizeRelativePath(
                        mutableFile));
            }
        }

        var results = new List<IntegrityResult>(
            entries.Count);

        foreach (ManifestEntry entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string filePath =
                ManifestReader.ResolveFilePath(
                    rootDirectory,
                    entry.RelativePath);

            bool isMutable =
                mutablePaths.Contains(entry.RelativePath);

            IntegrityResult result =
                await _integrity.VerifyFileAsync(
                    filePath,
                    entry.Sha256,
                    isMutableConfiguration: isMutable,
                    progress: progress,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            results.Add(result);
        }

        cancellationToken.ThrowIfCancellationRequested();

        ManifestVerificationStatus status =
            DetermineStatus(results);

        return new ManifestVerificationResult(
            manifestPath,
            status,
            results.AsReadOnly());
    }

    private static ManifestVerificationStatus DetermineStatus(
        IReadOnlyList<IntegrityResult> results)
    {
        if (results.Count == 0)
        {
            return ManifestVerificationStatus.CannotVerify;
        }

        if (results.Any(r =>
                r.Status is IntegrityStatus.HashMismatch
                    or IntegrityStatus.Missing))
        {
            return ManifestVerificationStatus.Failed;
        }

        if (results.Any(r =>
                r.Status is IntegrityStatus.ReadError
                    or IntegrityStatus.InvalidExpectedHash))
        {
            return ManifestVerificationStatus.CannotVerify;
        }

        if (results.Any(r =>
                r.Status == IntegrityStatus.ModifiedConfiguration))
        {
            return ManifestVerificationStatus.ModifiedConfiguration;
        }

        return ManifestVerificationStatus.Valid;
    }
}