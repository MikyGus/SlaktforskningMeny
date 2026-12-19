namespace Slaktforskning.Models;

public sealed record ManifestVerificationResult(
    string ManifestPath,
    ManifestVerificationStatus Status,
    IReadOnlyList<IntegrityResult> Files,
    string? ErrorMessage = null)
{
    public int TotalFiles => Files.Count;

    public int ValidFiles =>
        Files.Count(f =>
            f.Status == IntegrityStatus.Valid);

    public int ModifiedConfigurations =>
        Files.Count(f =>
            f.Status == IntegrityStatus.ModifiedConfiguration);

    public int MissingFiles =>
        Files.Count(f =>
            f.Status == IntegrityStatus.Missing);

    public int FailedFiles =>
        Files.Count(f => !f.IsAcceptable);

    public bool IsAcceptable =>
        Status is ManifestVerificationStatus.Valid
            or ManifestVerificationStatus.ModifiedConfiguration;
}