using Slaktforskning.Models;

namespace Slaktforskning.Services;

public sealed class CollectionCopyPlanner
{
    private static readonly string[] RequiredRootFiles =
    {
        "Slaktforskning.exe",
        "LauncherPrograms.json"
    };

    private static readonly string[] OptionalRootFiles =
    {
        "Läs mig.pdf",

        // Support for development builds
        "Slaktforskning.dll",
        "Slaktforskning.deps.json",
        "Slaktforskning.runtimeconfig.json"
    };

    private static readonly string[] RequiredDirectories =
    {
        "Program",
        "Assets",
        "Säkerhetskopior"
    };

    // --------------------------------------------------
    // Create copy plan
    // --------------------------------------------------

    public CollectionCopyPlan CreatePlan(
        string sourceRoot,
        string destinationRoot,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        sourceRoot = NormalizeDirectory(sourceRoot);

        destinationRoot =
            NormalizeDirectory(destinationRoot);

        if (!Directory.Exists(sourceRoot))
        {
            throw new DirectoryNotFoundException(
                $"Källsamlingen saknas: {sourceRoot}");
        }

        if (IsSameOrWithin(
                destinationRoot,
                sourceRoot) ||
            IsSameOrWithin(
                sourceRoot,
                destinationRoot))
        {
            throw new InvalidOperationException(
                "Källan och destinationen får inte " +
                "överlapppa varandra.");
        }

        EnsureNotReparsePoint(sourceRoot);

        var files = new List<CollectionCopyFile>();

        var directories = new List<string>();

        // Required files in collection root

        foreach (string fileName in RequiredRootFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string path = Path.Combine(
                sourceRoot,
                fileName);

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"En obligatorisk fil saknas: {fileName}",
                    path);
            }

            AddFile(sourceRoot, path, files);
        }

        // Optional files in collection root

        foreach (string fileName in OptionalRootFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string path = Path.Combine(
                sourceRoot,
                fileName);

            if (File.Exists(path))
            {
                AddFile(sourceRoot, path, files);
            }
        }

        // Required collection directories

        foreach (string directoryName
                 in RequiredDirectories)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string directory = Path.Combine(
                sourceRoot,
                directoryName);

            if (!Directory.Exists(directory))
            {
                throw new DirectoryNotFoundException(
                    $"En obligatorisk katalog saknas: " +
                    directoryName);
            }

            AddDirectory(
                sourceRoot,
                directory,
                files,
                directories,
                cancellationToken);
        }

        var orderedFiles = files
            .OrderBy(
                file => file.RelativePath,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new CollectionCopyPlan(
            sourceRoot,
            destinationRoot,
            Array.AsReadOnly(orderedFiles))
        {
            Directories = directories.AsReadOnly()
        };
    }

    // --------------------------------------------------
    // Recursively inventory a directory
    // --------------------------------------------------

    private static void AddDirectory(
        string sourceRoot,
        string directory,
        List<CollectionCopyFile> files,
        List<string> directories,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        EnsureNotReparsePoint(directory);

        string relativePath =
            ManifestReader.NormalizeRelativePath(
                Path.GetRelativePath(
                    sourceRoot,
                    directory));

        directories.Add(relativePath);

        foreach (string file in
                 Directory.EnumerateFiles(directory))
        {
            cancellationToken.ThrowIfCancellationRequested();

            AddFile(sourceRoot, file, files);
        }

        foreach (string subdirectory in
                 Directory.EnumerateDirectories(directory))
        {
            cancellationToken.ThrowIfCancellationRequested();

            AddDirectory(
                sourceRoot,
                subdirectory,
                files,
                directories,
                cancellationToken);
        }
    }

    // --------------------------------------------------
    // Add individual file
    // --------------------------------------------------

    private static void AddFile(
        string sourceRoot,
        string filePath,
        List<CollectionCopyFile> files)
    {
        EnsureNotReparsePoint(filePath);

        var info = new FileInfo(filePath);

        string relativePath = Path.GetRelativePath(
            sourceRoot,
            filePath);

        relativePath =
            ManifestReader.NormalizeRelativePath(
                relativePath);

        files.Add(new CollectionCopyFile(
            RelativePath: relativePath,
            SourcePath: info.FullName,
            Size: info.Length,
            LastWriteTimeUtc: info.LastWriteTimeUtc));
    }

    // --------------------------------------------------
    // Path safety
    // --------------------------------------------------

    internal static string NormalizeDirectory(
        string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            directory);

        if (!Path.IsPathFullyQualified(directory))
        {
            throw new ArgumentException(
                "En fullständig katalogsökväg krävs.",
                nameof(directory));
        }

        return Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(directory));
    }

    internal static bool IsSameOrWithin(
        string candidate,
        string parent)
    {
        candidate = NormalizeDirectory(candidate);

        parent = NormalizeDirectory(parent);

        if (string.Equals(
                candidate,
                parent,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!Path.EndsInDirectorySeparator(parent))
        {
            parent += Path.DirectorySeparatorChar;
        }

        return candidate.StartsWith(
            parent,
            StringComparison.OrdinalIgnoreCase);
    }

    internal static void EnsureNotReparsePoint(
        string path)
    {
        FileAttributes attributes =
            File.GetAttributes(path);

        if ((attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new IOException(
                "Kopiering via symboliska länkar, " +
                "junctions eller andra reparse points " +
                $"är inte tillåten: {path}");
        }
    }
}