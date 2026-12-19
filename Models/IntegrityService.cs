using System.Buffers;
using System.Security.Cryptography;
using Slaktforskning.Models;

namespace Slaktforskning.Services;

public sealed class IntegrityService
{
    private const int BufferSize = 1024 * 1024;

    public async Task<string> ComputeSha256Async(
        string filePath,
        IProgress<IntegrityProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            BufferSize,
            FileOptions.Asynchronous |
            FileOptions.SequentialScan);

        using var hash = IncrementalHash.CreateHash(
            HashAlgorithmName.SHA256);

        long totalBytes = stream.Length;
        long bytesProcessed = 0;

        byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);

        try
        {
            progress?.Report(new IntegrityProgress(
                filePath,
                0,
                totalBytes));

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                int bytesRead = await stream.ReadAsync(
                    buffer.AsMemory(0, BufferSize),
                    cancellationToken)
                    .ConfigureAwait(false);

                if (bytesRead == 0)
                    break;

                hash.AppendData(buffer, 0, bytesRead);

                bytesProcessed += bytesRead;

                progress?.Report(new IntegrityProgress(
                    filePath,
                    bytesProcessed,
                    totalBytes));
            }

            cancellationToken.ThrowIfCancellationRequested();

            return Convert.ToHexString(
                hash.GetHashAndReset());
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    public async Task<IntegrityResult> VerifyFileAsync(
        string filePath,
        string expectedHash,
        bool isMutableConfiguration = false,
        IProgress<IntegrityProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        expectedHash = expectedHash?.Trim() ?? string.Empty;

        if (!IsValidSha256(expectedHash))
        {
            return new IntegrityResult(
                filePath,
                IntegrityStatus.InvalidExpectedHash,
                expectedHash,
                ErrorMessage:
                    "Den förväntade SHA256-kontrollsumman är ogiltig.");
        }

        try
        {
            string actualHash = await ComputeSha256Async(
                filePath,
                progress,
                cancellationToken)
                .ConfigureAwait(false);

            bool matches = string.Equals(
                expectedHash,
                actualHash,
                StringComparison.OrdinalIgnoreCase);

            IntegrityStatus status;

            if (matches)
            {
                status = IntegrityStatus.Valid;
            }
            else if (isMutableConfiguration)
            {
                status = IntegrityStatus.ModifiedConfiguration;
            }
            else
            {
                status = IntegrityStatus.HashMismatch;
            }

            return new IntegrityResult(
                filePath,
                status,
                expectedHash,
                actualHash);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (FileNotFoundException ex)
        {
            return new IntegrityResult(
                filePath,
                IntegrityStatus.Missing,
                expectedHash,
                ErrorMessage: ex.Message);
        }
        catch (DirectoryNotFoundException ex)
        {
            return new IntegrityResult(
                filePath,
                IntegrityStatus.Missing,
                expectedHash,
                ErrorMessage: ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return new IntegrityResult(
                filePath,
                IntegrityStatus.ReadError,
                expectedHash,
                ErrorMessage: ex.Message);
        }
        catch (IOException ex)
        {
            return new IntegrityResult(
                filePath,
                IntegrityStatus.ReadError,
                expectedHash,
                ErrorMessage: ex.Message);
        }
    }

    public static bool IsValidSha256(string? hash)
    {
        return hash is { Length: 64 }
            && hash.All(Uri.IsHexDigit);
    }
}