using Slaktforskning.Models;
using System.ComponentModel;

namespace Slaktforskning.Services;

public sealed class CopyDestinationValidator
{
    private const long MinimumReserveBytes =
        64L * 1024 * 1024;

    private const int RecommendedRootLength = 30;

    public CopyDestinationValidationResult Validate(
        CollectionCopyPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var errors = new List<string>();

        var warnings = new List<string>();

        long requiredBytes = checked(
            plan.TotalBytes +
            Math.Max(
                MinimumReserveBytes,
                plan.TotalBytes / 100));

        long? availableBytes = null;

        string source = plan.SourceRoot;

        string destination = plan.DestinationRoot;

        // --------------------------------------------------
        // Collection and destination must not overlap
        // --------------------------------------------------

        if (CollectionCopyPlanner.IsSameOrWithin(
                destination,
                source) ||
            CollectionCopyPlanner.IsSameOrWithin(
                source,
                destination))
        {
            errors.Add(
                "Källsamlingen och destinationen " +
                "får inte överlappa varandra.");
        }

        // --------------------------------------------------
        // Destination must not already exist
        // --------------------------------------------------

        if (Directory.Exists(destination))
        {
            errors.Add(
                "Målkatalogen finns redan. " +
                "Välj en ny katalog.");
        }

        if (File.Exists(destination))
        {
            errors.Add(
                "Det finns redan en fil med " +
                "målkatalogens namn.");
        }

        // --------------------------------------------------
        // Validate parent directory
        // --------------------------------------------------

        string? parent =
            Path.GetDirectoryName(destination);

        if (string.IsNullOrWhiteSpace(parent))
        {
            errors.Add(
                "En hel enhet kan inte användas " +
                "som målkatalog.");

            return CreateResult();
        }

        if (!Directory.Exists(parent))
        {
            errors.Add(
                "Målkatalogens överordnade katalog " +
                $"finns inte: {parent}");
        }
        else
        {
            try
            {
                var current = new DirectoryInfo(parent);

                while (current is not null)
                {
                    CollectionCopyPlanner
                        .EnsureNotReparsePoint(
                            current.FullName);

                    current = current.Parent;
                }
            }
            catch (Exception ex) when (
                ex is IOException
                    or UnauthorizedAccessException)
            {
                errors.Add(
                    "Målkatalogens sökväg kunde inte " +
                    $"valideras: {ex.Message}");
            }
        }

        // --------------------------------------------------
        // Resolve physical source and destination paths
        // --------------------------------------------------

        if (Directory.Exists(source) &&
            Directory.Exists(parent))
        {
            try
            {
                WindowsPathResolver
                    .EnsureNoReparsePointsInAncestors(source);

                string physicalSource =
                    WindowsPathResolver
                        .ResolveExistingDirectory(source);

                string physicalDestination =
                    WindowsPathResolver
                        .ResolveNewDirectory(destination);

                WindowsPathResolver
                    .EnsureNoReparsePointsInAncestors(
                        physicalSource);

                WindowsPathResolver
                    .EnsureNoReparsePointsInAncestors(
                        Path.GetDirectoryName(
                            physicalDestination)!);

                if (CollectionCopyPlanner.IsSameOrWithin(
                        physicalDestination,
                        physicalSource) ||
                    CollectionCopyPlanner.IsSameOrWithin(
                        physicalSource,
                        physicalDestination))
                {
                    errors.Add(
                        "Källsamlingen och destinationen " +
                        "överlappar varandra på den " +
                        "fysiska lagringsenheten.");
                }
            }
            catch (Exception ex) when (
                ex is IOException
                    or UnauthorizedAccessException
                    or Win32Exception
                    or ArgumentException)
            {
                errors.Add(
                    "Källans och destinationens verkliga " +
                    $"sökvägar kunde inte valideras: {ex.Message}");
            }
        }

        // --------------------------------------------------
        // Legacy application path warning
        // --------------------------------------------------

        if (destination.Length > RecommendedRootLength)
        {
            warnings.Add(
                "Målkatalogens sökväg är relativt lång. " +
                "Vissa äldre släktforskningsprogram " +
                "kan få problem med långa sökvägar. " +
                "En kort katalog nära enhetsroten " +
                "rekommenderas.");
        }

        // --------------------------------------------------
        // Drive and available storage
        // --------------------------------------------------

        try
        {
            string? driveRoot =
                Path.GetPathRoot(destination);

            if (string.IsNullOrWhiteSpace(driveRoot))
            {
                errors.Add(
                    "Målenheten kunde inte identifieras.");

                return CreateResult();
            }

            var drive = new DriveInfo(driveRoot);

            if (!drive.IsReady)
            {
                errors.Add(
                    "Målenheten är inte tillgänglig.");

                return CreateResult();
            }

            availableBytes = drive.AvailableFreeSpace;

            if (availableBytes.Value < requiredBytes)
            {
                errors.Add(
                    "Det finns inte tillräckligt med " +
                    "ledigt lagringsutrymme.");
            }

            if (drive.DriveType == DriveType.Network)
            {
                warnings.Add(
                    "Destinationen ligger på en " +
                    "nätverksenhet. En lokal hårddisk " +
                    "eller SSD rekommenderas.");
            }

            if (drive.DriveType == DriveType.Removable)
            {
                warnings.Add(
                    "Destinationen ligger på en " +
                    "flyttbar enhet.");
            }

            // FAT32 cannot store individual files >= 4 GiB

            if (string.Equals(
                    drive.DriveFormat,
                    "FAT32",
                    StringComparison.OrdinalIgnoreCase)
                && plan.Files.Any(
                    file => file.Size > uint.MaxValue))
            {
                errors.Add(
                    "Målenheten använder FAT32 och " +
                    "samlingen innehåller filer som är " +
                    "för stora för filsystemet.");
            }
        }
        catch (Exception ex) when (
            ex is IOException
                or UnauthorizedAccessException
                or ArgumentException)
        {
            errors.Add(
                "Målenhetens lagringsutrymme kunde " +
                $"inte kontrolleras: {ex.Message}");
        }

        return CreateResult();

        CopyDestinationValidationResult CreateResult()
        {
            return new CopyDestinationValidationResult(
                errors.AsReadOnly(),
                warnings.AsReadOnly(),
                requiredBytes,
                availableBytes);
        }
    }
}