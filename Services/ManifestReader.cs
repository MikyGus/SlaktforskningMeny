using System.Globalization;
using System.Text;
using Microsoft.VisualBasic.FileIO;
using Slaktforskning.Models;

namespace Slaktforskning.Services;

public sealed class ManifestReader
{
    public IReadOnlyList<ManifestEntry> Read(
        string manifestPath)
    {
        using var parser = new TextFieldParser(
            manifestPath,
            Encoding.UTF8,
            detectEncoding: true);

        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;

        string[] headers = parser.ReadFields()
            ?? throw new InvalidDataException(
                "Manifestet saknar kolumnrubriker.");

        int pathIndex = FindColumn(headers, "Path");

        int hashIndex = FindColumn(headers, "SHA256");

        if (hashIndex < 0)
        {
            hashIndex = FindColumn(headers, "Hash");
        }

        int sizeIndex = FindColumn(headers, "Size");

        if (pathIndex < 0 || hashIndex < 0)
        {
            throw new InvalidDataException(
                "Manifestet saknar obligatoriska kolumner.");
        }

        var entries = new List<ManifestEntry>();

        var knownPaths = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        while (!parser.EndOfData)
        {
            long lineNumber = parser.LineNumber;

            string[]? fields = parser.ReadFields();

            if (fields is null)
                continue;

            if (fields.Length != headers.Length)
            {
                throw new InvalidDataException(
                    $"Felaktigt antal kolumner på rad {lineNumber}.");
            }

            string relativePath =
                NormalizeRelativePath(fields[pathIndex]);

            string hash = fields[hashIndex].Trim();

            if (!IntegrityService.IsValidSha256(hash))
            {
                throw new InvalidDataException(
                    $"Ogiltig SHA256 på rad {lineNumber}: " +
                    relativePath);
            }

            if (!knownPaths.Add(relativePath))
            {
                throw new InvalidDataException(
                    $"Duplicerad filsökväg: {relativePath}");
            }

            long? size = null;

            if (sizeIndex >= 0)
            {
                if (!long.TryParse(
                        fields[sizeIndex],
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out long parsedSize)
                    || parsedSize < 0)
                {
                    throw new InvalidDataException(
                        $"Ogiltig filstorlek på rad {lineNumber}.");
                }

                size = parsedSize;
            }

            entries.Add(new ManifestEntry(
                relativePath,
                hash.ToUpperInvariant(),
                size));
        }

        if (entries.Count == 0)
        {
            throw new InvalidDataException(
                "Manifestet innehåller inga filer.");
        }

        return entries;
    }

    private static int FindColumn(
        string[] headers,
        string name)
    {
        return Array.FindIndex(
            headers,
            header => string.Equals(
                header.Trim(),
                name,
                StringComparison.OrdinalIgnoreCase));
    }

    public static string NormalizeRelativePath(
        string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new InvalidDataException(
                "Manifestet innehåller en tom filsökväg.");
        }

        string normalized = relativePath.Replace(
            '/',
            '\\');

        if (Path.IsPathRooted(normalized)
            || normalized.Contains(':'))
        {
            throw new InvalidDataException(
                $"Absolut sökväg är inte tillåten: {relativePath}");
        }

        string[] segments = normalized.Split('\\');

        foreach (string segment in segments)
        {
            if (string.IsNullOrWhiteSpace(segment)
                || segment is "." or ".."
                || segment.EndsWith('.')
                || segment.EndsWith(' ')
                || segment.IndexOfAny(
                    Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new InvalidDataException(
                    $"Ogiltig filsökväg: {relativePath}");
            }
        }

        return normalized;
    }

    public static string ResolveFilePath(
        string rootDirectory,
        string relativePath)
    {
        string normalized =
            NormalizeRelativePath(relativePath);

        string root = Path.GetFullPath(rootDirectory);

        if (!Path.EndsInDirectorySeparator(root))
        {
            root += Path.DirectorySeparatorChar;
        }

        string fullPath = Path.GetFullPath(
            Path.Combine(root, normalized));

        if (!fullPath.StartsWith(
                root,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Filsökvägen ligger utanför katalogen: " +
                relativePath);
        }

        return fullPath;
    }
}