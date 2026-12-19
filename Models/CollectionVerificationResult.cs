namespace Slaktforskning.Models;

public sealed record CollectionVerificationResult(
    IReadOnlyList<VerificationTargetResult> Targets,
    TimeSpan Duration)
{
    public int TotalTargets => Targets.Count;

    public int TotalFiles =>
        Targets.Sum(t => t.Result.TotalFiles);

    public int ValidFiles =>
        Targets.Sum(t => t.Result.ValidFiles);

    public int ModifiedConfigurations =>
        Targets.Sum(t =>
            t.Result.ModifiedConfigurations);

    public int FailedFiles =>
        Targets.Sum(t => t.Result.FailedFiles);

    public bool IsAcceptable =>
        Targets.Count > 0 &&
        Targets.All(t => t.IsAcceptable);
}