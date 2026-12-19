namespace Slaktforskning.Models;

public sealed record CollectionVerificationProgress(
    string TargetName,
    int CompletedTargets,
    int TotalTargets,
    int CompletedFiles,
    int TotalFiles,
    IntegrityProgress? CurrentFile = null)
{
    public double OverallPercentage =>
        TotalFiles > 0
            ? Math.Clamp(
                CompletedFiles * 100.0 / TotalFiles,
                0,
                100)
            : 0;

    public double CurrentFilePercentage =>
        CurrentFile?.Percentage ?? 0;
}