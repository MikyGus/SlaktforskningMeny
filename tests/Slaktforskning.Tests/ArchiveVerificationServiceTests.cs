using System.IO.Compression;
using System.Security.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
public sealed class ArchiveVerificationServiceTests
{
    private readonly ArchiveVerificationService _service = new();

    private string _testDirectory = null!;

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "Slaktforskning.ArchiveTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_testDirectory);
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

    // --------------------------------------------------
    // Test helpers
    // --------------------------------------------------

    private string CreateArchive(
        string fileName = "program.zip")
    {
        string path = Path.Combine(
            _testDirectory,
            fileName);

        using var archive = ZipFile.Open(
            path,
            ZipArchiveMode.Create);

        var entry = archive.CreateEntry("test.txt");

        using var writer = new StreamWriter(
            entry.Open());

        writer.Write("Test content");

        return path;
    }

    private static string ComputeHash(string filePath)
    {
        using var stream = File.OpenRead(filePath);

        return Convert.ToHexString(
            SHA256.HashData(stream));
    }

    private string CreateManifest(
        params (string FileName, string Hash)[] entries)
    {
        string path = Path.Combine(
            _testDirectory,
            ArchiveVerificationService.ManifestFileName);

        var lines = new List<string>
        {
            "\"Path\",\"Hash\""
        };

        foreach (var entry in entries)
        {
            lines.Add(
                $"\"{entry.FileName}\",\"{entry.Hash}\"");
        }

        File.WriteAllLines(path, lines);

        return path;
    }

    // --------------------------------------------------
    // Valid archive
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_ValidArchive_ReturnsValid()
    {
        string archive = CreateArchive();

        CreateManifest(
            ("program.zip", ComputeHash(archive)));

        var result = await _service.VerifyAsync(
            _testDirectory);

        Assert.AreEqual(
            ManifestVerificationStatus.Valid,
            result.Status);

        Assert.AreEqual(1, result.ValidFiles);
        Assert.IsTrue(result.IsAcceptable);
    }

    // --------------------------------------------------
    // Multiple valid archives
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_MultipleArchives_ReturnsValid()
    {
        string first = CreateArchive("first.zip");
        string second = CreateArchive("second.zip");

        CreateManifest(
            ("first.zip", ComputeHash(first)),
            ("second.zip", ComputeHash(second)));

        var result = await _service.VerifyAsync(
            _testDirectory);

        Assert.AreEqual(
            ManifestVerificationStatus.Valid,
            result.Status);

        Assert.AreEqual(2, result.ValidFiles);
        Assert.AreEqual(0, result.FailedFiles);
    }

    // --------------------------------------------------
    // Modified archive
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_ModifiedArchive_ReturnsFailed()
    {
        string archive = CreateArchive();

        CreateManifest(
            ("program.zip", ComputeHash(archive)));

        using (var stream = new FileStream(
            archive,
            FileMode.Append,
            FileAccess.Write))
        {
            stream.WriteByte(0x42);
        }

        var result = await _service.VerifyAsync(
            _testDirectory);

        Assert.AreEqual(
            ManifestVerificationStatus.Failed,
            result.Status);

        Assert.AreEqual(
            IntegrityStatus.HashMismatch,
            result.Files[0].Status);

        Assert.IsFalse(result.IsAcceptable);
    }

    // --------------------------------------------------
    // Missing archive
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_MissingArchive_ReturnsFailed()
    {
        string archive = CreateArchive();

        CreateManifest(
            ("program.zip", ComputeHash(archive)));

        File.Delete(archive);

        var result = await _service.VerifyAsync(
            _testDirectory);

        Assert.AreEqual(
            ManifestVerificationStatus.Failed,
            result.Status);

        Assert.AreEqual(1, result.MissingFiles);
    }

    // --------------------------------------------------
    // Missing manifest
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_MissingManifest_ReturnsCannotVerify()
    {
        CreateArchive();

        var result = await _service.VerifyAsync(
            _testDirectory);

        Assert.AreEqual(
            ManifestVerificationStatus.CannotVerify,
            result.Status);

        Assert.IsFalse(result.IsAcceptable);
    }

    // --------------------------------------------------
    // Invalid manifest
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_InvalidManifest_ReturnsCannotVerify()
    {
        CreateArchive();

        CreateManifest(
            ("program.zip", "INVALID"));

        var result = await _service.VerifyAsync(
            _testDirectory);

        Assert.AreEqual(
            ManifestVerificationStatus.CannotVerify,
            result.Status);
    }

    // --------------------------------------------------
    // Swedish characters in archive names
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_SwedishFilename_ReturnsValid()
    {
        const string fileName =
            "Sveriges dödbok 1860-2017.zip";

        string archive = CreateArchive(fileName);

        CreateManifest(
            (fileName, ComputeHash(archive)));

        var result = await _service.VerifyAsync(
            _testDirectory);

        Assert.AreEqual(
            ManifestVerificationStatus.Valid,
            result.Status);
    }

    // --------------------------------------------------
    // Manifest stored outside archive directory
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_SeparateManifestPath_ReturnsValid()
    {
        string archive = CreateArchive();

        string manifest = CreateManifest(
            ("program.zip", ComputeHash(archive)));

        string manifestDirectory = Path.Combine(
            _testDirectory,
            "Manifests");

        Directory.CreateDirectory(manifestDirectory);

        string separateManifest = Path.Combine(
            manifestDirectory,
            ArchiveVerificationService.ManifestFileName);

        File.Move(manifest, separateManifest);

        var result = await _service.VerifyAsync(
            archiveDirectory: _testDirectory,
            manifestPath: separateManifest);

        Assert.AreEqual(
            ManifestVerificationStatus.Valid,
            result.Status);
    }

    // --------------------------------------------------
    // Cancellation
    // --------------------------------------------------

    [TestMethod]
    public async Task Verify_Cancelled_ThrowsException()
    {
        using var cts = new CancellationTokenSource();

        cts.Cancel();

        bool cancelled = false;

        try
        {
            await _service.VerifyAsync(
                _testDirectory,
                cancellationToken: cts.Token);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }

        Assert.IsTrue(cancelled);
    }
}