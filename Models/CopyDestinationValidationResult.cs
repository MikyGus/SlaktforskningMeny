namespace Slaktforskning.Models;

public sealed record CopyDestinationValidationResult(
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings,
    long RequiredBytes,
    long? AvailableBytes = null)
{
    public bool IsValid => Errors.Count == 0;
}