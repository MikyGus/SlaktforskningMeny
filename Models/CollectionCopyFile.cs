namespace Slaktforskning.Models;

public sealed record CollectionCopyFile(
    string RelativePath,
    string SourcePath,
    long Size,
    DateTime LastWriteTimeUtc);