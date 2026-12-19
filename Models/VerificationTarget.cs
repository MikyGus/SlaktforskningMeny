namespace Slaktforskning.Models;

public sealed record VerificationTarget(
    string Name,
    string RootDirectory,
    string ManifestPath,
    IReadOnlyList<string> MutableFiles,
    IReadOnlyList<string> RequiredFiles,
    bool IsArchiveCollection = false);