namespace Slaktforskning.Models;

public sealed record ManifestEntry(
    string RelativePath,
    string Sha256,
    long? Size = null);