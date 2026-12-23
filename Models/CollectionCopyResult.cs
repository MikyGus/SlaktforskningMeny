namespace Slaktforskning.Models;

public sealed record CollectionCopyResult(
    CollectionCopyStatus Status,
    string DestinationRoot,
    int CompletedFiles,
    long BytesCopied,
    TimeSpan Duration,
    string? ErrorMessage = null,
    string? PartialDirectory = null,
    CollectionVerificationResult? Verification = null)
{
    public bool IsSuccessful =>
        Status == CollectionCopyStatus.Completed;
}