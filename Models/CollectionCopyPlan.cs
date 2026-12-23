namespace Slaktforskning.Models;

public sealed record CollectionCopyPlan(
    string SourceRoot,
    string DestinationRoot,
    IReadOnlyList<CollectionCopyFile> Files)
{
    public int TotalFiles => Files.Count;

    public long TotalBytes =>
        Files.Sum(file => file.Size);

    public double TotalGiB =>
        TotalBytes / 1073741824d;

    public IReadOnlyList<string> Directories { get; init; }
    = Array.Empty<string>();
}