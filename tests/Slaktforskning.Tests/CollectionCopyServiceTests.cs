using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
public sealed class CollectionCopyServiceTests
{
    private readonly CollectionCopyService _service = new();

    private string _testDirectory = null!;

    private string _source = null!;

    private string _destination = null!;

    private string ProgramRoot =>
        Path.Combine(_source, "Program", "Testprogram");

    private string ArchiveRoot =>
        Path.Combine(_source, "Säkerhetskopior");

    // ==================================================
    // Test setup and cleanup
    // ==================================================

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "Slaktforskning.CopyServiceTests",
            Guid.NewGuid().ToString("N"));

        _source = Path.Combine(
            _testDirectory,
            "Source");

        _destination = Path.Combine(
            _testDirectory,
            "Destination");

        CreateTestCollection();
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(
                _testDirectory,
                recursive: true);
        }
    }

    // ==================================================
    // Create miniature collection
    // ==================================================

    private void CreateTestCollection()
    {
        Directory.CreateDirectory(_source);

        Directory.CreateDirectory(ProgramRoot);

        Directory.CreateDirectory(ArchiveRoot);

        Directory.CreateDirectory(
            Path.Combine(_source, "Assets"));

        CreateFile(
            "Slaktforskning.exe",
            "Test launcher");

        CreateFile(
            @"Assets\Logo.png",
            "Test illustration");

        CreateFile(
            "Läs mig.pdf",
            "Test manual");

        CreateFile(
            @"Program\Testprogram\test.exe",
            "Test program");

        CreateFile(
            @"Program\Testprogram\test.ini",
            "Configuration=Original");

        CreateFile(
            @"Program\Testprogram\hdbas\database.dat",
            "Test database");

        Directory.CreateDirectory(
            Path.Combine(
                ProgramRoot,
                "EmptyDirectory"));

        CreateConfiguration();

        CreateProgramManifest();

        CreateBackupArchive();

        CreateArchiveManifest();
    }

    private void CreateConfiguration()
    {
        var config = new CollectionConfig
        {
            SchemaVersion = 1,

            CollectionName = "Testsamling",

            Categories = new List<CategoryConfig>
            {
                new()
                {
                    Name = "Testkategori",

                    Programs = new List<ProgramConfig>
                    {
                        new()
                        {
                            Id = "test",

                            Name = "Testprogram",

                            DisplayTitle = "Test",

                            Version = "1.0",

                            Directory =
                                "Program/Testprogram",

                            Executable = "test.exe",

                            RequiredDirectories =
                                new List<string>
                                {
                                    "hdbas"
                                },

                            MutableFiles =
                                new List<string>
                                {
                                    "test.ini"
                                },

                            BackupArchive =
                                "Säkerhetskopior/Testprogram.zip"
                        }
                    }
                }
            }
        };

        string json = JsonSerializer.Serialize(
            config,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        File.WriteAllText(
            Path.Combine(
                _source,
                "LauncherPrograms.json"),
            json);
    }

    private void CreateProgramManifest()
    {
        string[] files =
        {
            "test.exe",
            "test.ini",
            @"hdbas\database.dat"
        };

        var lines = new List<string>
        {
            "\"Path\",\"Size\",\"SHA256\""
        };

        foreach (string relativePath in files)
        {
            string path = Path.Combine(
                ProgramRoot,
                relativePath);

            var info = new FileInfo(path);

            lines.Add(
                $"\"{relativePath}\"," +
                $"\"{info.Length}\"," +
                $"\"{ComputeHash(path)}\"");
        }

        File.WriteAllLines(
            Path.Combine(
                ProgramRoot,
                "SHA256SUMS.csv"),
            lines);
    }

    private void CreateBackupArchive()
    {
        string archivePath = Path.Combine(
            ArchiveRoot,
            "Testprogram.zip");

        ZipFile.CreateFromDirectory(
            ProgramRoot,
            archivePath);
    }

    private void CreateArchiveManifest()
    {
        string archivePath = Path.Combine(
            ArchiveRoot,
            "Testprogram.zip");

        string[] lines =
        {
            "\"Path\",\"Hash\"",

            $"\"Testprogram.zip\"," +
            $"\"{ComputeHash(archivePath)}\""
        };

        File.WriteAllLines(
            Path.Combine(
                ArchiveRoot,
                "ZIP-SHA256.csv"),
            lines);
    }

    // ==================================================
    // Test helpers
    // ==================================================

    private void CreateFile(
        string relativePath,
        string content)
    {
        string path = Path.Combine(
            _source,
            relativePath);

        Directory.CreateDirectory(
            Path.GetDirectoryName(path)!);

        File.WriteAllText(path, content);
    }

    private static string ComputeHash(string path)
    {
        using var stream = File.OpenRead(path);

        return Convert.ToHexString(
            SHA256.HashData(stream));
    }

    private static Dictionary<string, string>
        CaptureFileHashes(string root)
    {
        return Directory
            .EnumerateFiles(
                root,
                "*",
                SearchOption.AllDirectories)
            .ToDictionary(
                path => Path.GetRelativePath(
                    root,
                    path),

                ComputeHash,

                StringComparer.OrdinalIgnoreCase);
    }

    private void AssertNoPartialDirectories()
    {
        string[] partialDirectories =
            Directory.GetDirectories(
                _testDirectory,
                ".sf-partial-*");

        Assert.HasCount(
            0,
            partialDirectories);
    }

    // ==================================================
    // W01 - Complete collection copy
    // ==================================================

    [TestMethod]
    public async Task Copy_ValidCollection_ReturnsCompleted()
    {
        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.AreEqual(
            CollectionCopyStatus.Completed,
            result.Status,
            result.ErrorMessage);

        Assert.IsTrue(result.IsSuccessful);

        Assert.IsTrue(
            Directory.Exists(_destination));

        Assert.AreEqual(
            _destination,
            result.DestinationRoot);

        Assert.IsNull(result.PartialDirectory);

        Assert.IsNotNull(result.Verification);

        Assert.IsTrue(
            result.Verification!.IsAcceptable);

        AssertNoPartialDirectories();
    }

    // ==================================================
    // W02 - Binary equality
    // ==================================================

    [TestMethod]
    public async Task Copy_AllFiles_HaveIdenticalHashes()
    {
        var sourceHashes =
            CaptureFileHashes(_source);

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.IsTrue(
            result.IsSuccessful,
            result.ErrorMessage);

        var destinationHashes =
            CaptureFileHashes(_destination);

        Assert.HasCount(
            sourceHashes.Count,
            destinationHashes);

        foreach (var sourceFile in sourceHashes)
        {
            Assert.IsTrue(
                destinationHashes.ContainsKey(
                    sourceFile.Key));

            Assert.AreEqual(
                sourceFile.Value,
                destinationHashes[sourceFile.Key],
                sourceFile.Key);
        }
    }

    // ==================================================
    // W03 - Original collection unchanged
    // ==================================================

    [TestMethod]
    public async Task Copy_SourceFiles_RemainUnchanged()
    {
        var before =
            CaptureFileHashes(_source);

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.IsTrue(
            result.IsSuccessful,
            result.ErrorMessage);

        var after =
            CaptureFileHashes(_source);
        
        Assert.HasCount(
            before.Count,
            after);

        foreach (var file in before)
        {
            Assert.AreEqual(
                file.Value,
                after[file.Key],
                file.Key);
        }
    }

    // ==================================================
    // W04 - Preserve modification timestamps
    // ==================================================

    [TestMethod]
    public async Task Copy_PreservesLastWriteTimeUtc()
    {
        string relativePath =
            @"Program\Testprogram\test.exe";

        string sourceFile = Path.Combine(
            _source,
            relativePath);

        DateTime expected = new(
            2020, 5, 15, 12, 30, 0,
            DateTimeKind.Utc);

        File.SetLastWriteTimeUtc(
            sourceFile,
            expected);

        expected = File.GetLastWriteTimeUtc(
            sourceFile);

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.IsTrue(
            result.IsSuccessful,
            result.ErrorMessage);

        string destinationFile = Path.Combine(
            _destination,
            relativePath);

        Assert.AreEqual(
            expected,
            File.GetLastWriteTimeUtc(
                destinationFile));
    }

    // ==================================================
    // W05 - Preserve empty directories
    // ==================================================

    [TestMethod]
    public async Task Copy_PreservesEmptyDirectories()
    {
        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.IsTrue(
            result.IsSuccessful,
            result.ErrorMessage);

        string directory = Path.Combine(
            _destination,
            "Program",
            "Testprogram",
            "EmptyDirectory");

        Assert.IsTrue(
            Directory.Exists(directory));

        Assert.HasCount(
            0,
            Directory.GetFileSystemEntries(
                directory));
    }

    // ==================================================
    // W06 - Exclude unrelated root files
    // ==================================================

    [TestMethod]
    public async Task Copy_UnrelatedFiles_AreExcluded()
    {
        CreateFile(
            "PrivateNotes.txt",
            "Do not copy");

        CreateFile(
            @"Private\PersonalFile.txt",
            "Do not copy");

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.IsTrue(
            result.IsSuccessful,
            result.ErrorMessage);

        Assert.IsFalse(
            File.Exists(
                Path.Combine(
                    _destination,
                    "PrivateNotes.txt")));

        Assert.IsFalse(
            Directory.Exists(
                Path.Combine(
                    _destination,
                    "Private")));
    }

    // ==================================================
    // W07 - Existing destination must remain untouched
    // ==================================================

    [TestMethod]
    public async Task Copy_ExistingDestination_DoesNotOverwrite()
    {
        Directory.CreateDirectory(_destination);

        string existingFile = Path.Combine(
            _destination,
            "Existing.txt");

        File.WriteAllText(
            existingFile,
            "Existing content");

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.AreEqual(
            CollectionCopyStatus.Failed,
            result.Status);

        Assert.AreEqual(
            "Existing content",
            File.ReadAllText(existingFile));

        Assert.HasCount(
            1,
            Directory.GetFileSystemEntries(
                _destination));

        AssertNoPartialDirectories();
    }

    // ==================================================
    // W08 - Destination inside source
    // ==================================================

    [TestMethod]
    public async Task Copy_DestinationInsideSource_IsRejected()
    {
        string destination = Path.Combine(
            _source,
            "NestedCopy");

        var result = await _service.CopyAsync(
            _source,
            destination);

        Assert.AreEqual(
            CollectionCopyStatus.Failed,
            result.Status);

        Assert.IsFalse(
            Directory.Exists(destination));

        AssertNoPartialDirectories();
    }

    // ==================================================
    // W09 - Same source and destination
    // ==================================================

    [TestMethod]
    public async Task Copy_SameDestination_IsRejected()
    {
        var before =
            CaptureFileHashes(_source);

        var result = await _service.CopyAsync(
            _source,
            _source);

        Assert.AreEqual(
            CollectionCopyStatus.Failed,
            result.Status);

        var after =
            CaptureFileHashes(_source);

        Assert.HasCount(
            before.Count,
            after);

        foreach (var file in before)
        {
            Assert.AreEqual(
                file.Value,
                after[file.Key]);
        }
    }

    // ==================================================
    // W10 - Cancel before copying
    // ==================================================

    [TestMethod]
    public async Task Copy_CancelledBeforeStart_ReturnsCancelled()
    {
        using var cts =
            new CancellationTokenSource();

        cts.Cancel();

        var result = await _service.CopyAsync(
            _source,
            _destination,
            cancellationToken: cts.Token);

        Assert.AreEqual(
            CollectionCopyStatus.Cancelled,
            result.Status);

        Assert.AreEqual(
            0L,
            result.BytesCopied);

        Assert.IsFalse(
            Directory.Exists(_destination));

        AssertNoPartialDirectories();
    }

    // ==================================================
    // W11 - Cancel during file copying
    // ==================================================

    [TestMethod]
    public async Task Copy_CancelledDuringCopy_CleansUp()
    {
        using var cts =
            new CancellationTokenSource();

        string database = Path.Combine(
            ProgramRoot,
            "hdbas",
            "database.dat");

        File.WriteAllBytes(
            database,
            new byte[8 * 1024 * 1024]);

        CreateProgramManifest();

        var progress =
            new InlineProgress<CollectionCopyProgress>(
                update =>
                {
                    if (update.Stage ==
                            CollectionCopyStage.Copying &&
                        update.CurrentFile.EndsWith(
                            "database.dat",
                            StringComparison.OrdinalIgnoreCase) &&
                        update.CurrentFileBytesCopied >=
                            1024 * 1024)
                    {
                        cts.Cancel();
                    }
                });

        var result = await _service.CopyAsync(
            _source,
            _destination,
            progress,
            cts.Token);

        Assert.AreEqual(
            CollectionCopyStatus.Cancelled,
            result.Status);

        Assert.IsGreaterThan(
            0L,
            result.BytesCopied);

        Assert.IsFalse(
            Directory.Exists(_destination));

        Assert.IsNull(result.PartialDirectory);

        AssertNoPartialDirectories();
    }

    // ==================================================
    // W12 - Corrupted source database
    // ==================================================

    [TestMethod]
    public async Task Copy_CorruptedDatabase_FailsVerification()
    {
        CreateFile(
            @"Program\Testprogram\hdbas\database.dat",
            "Corrupted database content");

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.AreEqual(
            CollectionCopyStatus.Failed,
            result.Status);

        Assert.IsNotNull(result.Verification);

        Assert.IsFalse(
            result.Verification!.IsAcceptable);

        Assert.IsFalse(
            Directory.Exists(_destination));

        AssertNoPartialDirectories();
    }

    // ==================================================
    // W13 - Corrupted backup archive
    // ==================================================

    [TestMethod]
    public async Task Copy_CorruptedArchive_FailsVerification()
    {
        string archive = Path.Combine(
            ArchiveRoot,
            "Testprogram.zip");

        using (var stream = new FileStream(
            archive,
            FileMode.Append,
            FileAccess.Write))
        {
            stream.WriteByte(0x42);
        }

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.AreEqual(
            CollectionCopyStatus.Failed,
            result.Status);

        Assert.IsFalse(
            Directory.Exists(_destination));

        Assert.IsNotNull(result.Verification);

        Assert.IsFalse(
            result.Verification!.IsAcceptable);

        AssertNoPartialDirectories();
    }

    // ==================================================
    // W14 - Missing manifest
    // ==================================================

    [TestMethod]
    public async Task Copy_MissingManifest_FailsVerification()
    {
        File.Delete(
            Path.Combine(
                ProgramRoot,
                "SHA256SUMS.csv"));

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.AreEqual(
            CollectionCopyStatus.Failed,
            result.Status);

        Assert.IsFalse(
            Directory.Exists(_destination));

        AssertNoPartialDirectories();
    }

    // ==================================================
    // W15 - Allowed configuration changes
    // ==================================================

    [TestMethod]
    public async Task Copy_ModifiedConfiguration_IsAccepted()
    {
        CreateFile(
            @"Program\Testprogram\test.ini",
            "Configuration=Modified");

        var result = await _service.CopyAsync(
            _source,
            _destination);

        Assert.AreEqual(
            CollectionCopyStatus.Completed,
            result.Status,
            result.ErrorMessage);

        Assert.IsNotNull(result.Verification);

        Assert.AreEqual(
            1,
            result.Verification!
                .ModifiedConfigurations);

        Assert.AreEqual(
            "Configuration=Modified",

            File.ReadAllText(
                Path.Combine(
                    _destination,
                    "Program",
                    "Testprogram",
                    "test.ini")));
    }

    // ==================================================
    // W16 - Preserve unexpected temporary files
    // ==================================================

    [TestMethod]
    public async Task Copy_UnexpectedPartialFile_IsPreserved()
    {
        using var cts =
            new CancellationTokenSource();

        string? unexpectedFile = null;

        var progress =
            new InlineProgress<CollectionCopyProgress>(
                update =>
                {
                    if (unexpectedFile is not null ||
                        update.Stage !=
                            CollectionCopyStage.Copying ||
                        update.BytesCopied == 0)
                    {
                        return;
                    }

                    string partialDirectory =
                        Directory.GetDirectories(
                            _testDirectory,
                            ".sf-partial-*")
                        .Single();

                    unexpectedFile = Path.Combine(
                        partialDirectory,
                        "Unexpected.txt");

                    File.WriteAllText(
                        unexpectedFile,
                        "Do not delete");

                    cts.Cancel();
                });

        var result = await _service.CopyAsync(
            _source,
            _destination,
            progress,
            cts.Token);

        Assert.AreEqual(
            CollectionCopyStatus.Cancelled,
            result.Status);

        Assert.IsNotNull(
            result.PartialDirectory);

        Assert.IsNotNull(unexpectedFile);

        Assert.IsTrue(
            File.Exists(unexpectedFile));

        Assert.AreEqual(
            "Do not delete",
            File.ReadAllText(unexpectedFile!));

        Assert.IsFalse(
            Directory.Exists(_destination));
    }

    // ==================================================
    // W17 - Progress reporting
    // ==================================================

    [TestMethod]
    public async Task Copy_ReportsProgressAndFinalResult()
    {
        var updates =
            new List<CollectionCopyProgress>();

        var progress =
            new InlineProgress<CollectionCopyProgress>(
                updates.Add);

        var result = await _service.CopyAsync(
            _source,
            _destination,
            progress);

        Assert.IsTrue(
            result.IsSuccessful,
            result.ErrorMessage);

        Assert.IsNotEmpty(updates);

        Assert.IsTrue(
            updates.Any(update =>
                update.Stage ==
                    CollectionCopyStage.Copying));

        Assert.IsTrue(
            updates.Any(update =>
                update.Stage ==
                    CollectionCopyStage.VerifyingFile));

        Assert.IsTrue(
            updates.Any(update =>
                update.Stage ==
                    CollectionCopyStage.VerifyingCollection));

        Assert.AreEqual(
            CollectionCopyStage.Completed,
            updates.Last().Stage);

        Assert.AreEqual(
            100d,
            updates.Last().OverallPercentage);

        Assert.AreEqual(
            updates.Last().TotalFiles,
            result.CompletedFiles);

        Assert.AreEqual(
            updates.Last().TotalBytes,
            result.BytesCopied);

        for (int index = 1;
             index < updates.Count;
             index++)
        {
            Assert.IsGreaterThanOrEqualTo(
                updates[index - 1].BytesCopied,
                updates[index].BytesCopied);
        }
    }

    // ==================================================
    // W18 - Destination created during copying
    // ==================================================

    [TestMethod]
    public async Task Copy_DestinationAppearsDuringCopy_IsPreserved()
    {
        bool destinationCreated = false;

        string existingFile = Path.Combine(
            _destination,
            "Existing.txt");

        var progress =
            new InlineProgress<CollectionCopyProgress>(
                update =>
                {
                    if (destinationCreated ||
                        update.Stage !=
                            CollectionCopyStage.Finalizing)
                    {
                        return;
                    }

                    Directory.CreateDirectory(
                        _destination);

                    File.WriteAllText(
                        existingFile,
                        "Existing content");

                    destinationCreated = true;
                });

        var result = await _service.CopyAsync(
            _source,
            _destination,
            progress);

        Assert.AreEqual(
            CollectionCopyStatus.Failed,
            result.Status);

        Assert.IsTrue(destinationCreated);

        Assert.AreEqual(
            "Existing content",
            File.ReadAllText(existingFile));

        Assert.HasCount(
            1,
            Directory.GetFileSystemEntries(
                _destination));

        AssertNoPartialDirectories();
    }

    // ==================================================
    // Synchronous progress adapter
    // ==================================================

    private sealed class InlineProgress<T> : IProgress<T>
    {
        private readonly Action<T> _handler;

        public InlineProgress(Action<T> handler)
        {
            _handler = handler;
        }

        public void Report(T value)
        {
            _handler(value);
        }
    }
}