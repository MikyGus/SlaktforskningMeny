namespace Slaktforskning.Models;

public sealed record VerificationTargetResult(
    VerificationTarget Target,
    ManifestVerificationResult Result,
    TimeSpan Duration)
{
    public bool IsAcceptable =>
        Result.IsAcceptable;
}