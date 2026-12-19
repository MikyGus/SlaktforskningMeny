using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
public sealed class ManifestVerificationServiceTests
{
    private readonly ManifestVerificationService _service = new();

    private string _testDirectory = null!;

    private const string ValidHash =
        "BA7816BF8F01CFEA414140DE5DAE2223" +
        "B00361A396177A9CB410FF61F20015AD";

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "Slaktforskning.VerificationTests",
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

    private void CreateFile(
        string fileName,
        string content)
    {
        File.WriteAllText(
            Path.Combine(_testDirectory, fileName),
            content);
    }

    private string CreateManifest(
        params string[] fileNames)
    {
        string path = Path.Combine(
            _testDirectory,
            "SHA256SUMS.csv");

        var lines = new List<string>
        {
            "\"Path\",\"Size\",\"SHA256\""
        };

        foreach (string fileName in fileNames)
        {
            lines.Add(
                $"\"{fileName}\",\"3\",\"{ValidHash}\"");
        }

        File.WriteAllLines(path, lines);

        return path;
    }

    [TestMethod]
    public async Task Verify_AllFilesValid_ReturnsValid()
    {
        CreateFile("first.dat", "abc");
        CreateFile("second.dat", "abc");

        string manifest =
            CreateManifest("first.dat", "second.dat");

        var result = await _service.VerifyAsync(
            _testDirectory,
            manifest);

        Assert.AreEqual(
            ManifestVerificationStatus.Valid,
            result.Status);

        Assert.AreEqual(2, result.ValidFiles);
        Assert.AreEqual(0, result.FailedFiles);
        Assert.IsTrue(result.IsAcceptable);
    }

    [TestMethod]
    public async Task Verify_ModifiedConfiguration_ReturnsWarning()
    {
        CreateFile("program.ini", "changed");

        string manifest =
            CreateManifest("program.ini");

        var result = await _service.VerifyAsync(
            _testDirectory,
            manifest,
            new[] { "program.ini" });

        Assert.AreEqual(
            ManifestVerificationStatus.ModifiedConfiguration,
            result.Status);

        Assert.AreEqual(
            1,
            result.ModifiedConfigurations);

        Assert.IsTrue(result.IsAcceptable);
    }

    [TestMethod]
    public async Task Verify_ModifiedDatabase_ReturnsFailed()
    {
        CreateFile("database.dat", "changed");

        string manifest =
            CreateManifest("database.dat");

        var result = await _service.VerifyAsync(
            _testDirectory,
            manifest);

        Assert.AreEqual(
            ManifestVerificationStatus.Failed,
            result.Status);

        Assert.AreEqual(1, result.FailedFiles);
        Assert.IsFalse(result.IsAcceptable);
    }

    [TestMethod]
    public async Task Verify_MissingFile_ReturnsFailed()
    {
        string manifest =
            CreateManifest("missing.dat");

        var result = await _service.VerifyAsync(
            _testDirectory,
            manifest);

        Assert.AreEqual(
            ManifestVerificationStatus.Failed,
            result.Status);

        Assert.AreEqual(1, result.MissingFiles);
    }

    [TestMethod]
    public async Task Verify_MissingManifest_ReturnsCannotVerify()
    {
        string manifest = Path.Combine(
            _testDirectory,
            "missing.csv");

        var result = await _service.VerifyAsync(
            _testDirectory,
            manifest);

        Assert.AreEqual(
            ManifestVerificationStatus.CannotVerify,
            result.Status);

        Assert.IsFalse(result.IsAcceptable);
    }

    [TestMethod]
    public async Task Verify_FailureOverridesConfigurationWarning()
    {
        CreateFile("program.ini", "changed");
        CreateFile("database.dat", "changed");

        string manifest = CreateManifest(
            "program.ini",
            "database.dat");

        var result = await _service.VerifyAsync(
            _testDirectory,
            manifest,
            new[] { "program.ini" });

        Assert.AreEqual(
            ManifestVerificationStatus.Failed,
            result.Status);

        Assert.AreEqual(
            1,
            result.ModifiedConfigurations);

        Assert.AreEqual(1, result.FailedFiles);
    }

    [TestMethod]
    public async Task Verify_InvalidManifest_ReturnsCannotVerify()
    {
        string manifest = Path.Combine(
            _testDirectory,
            "invalid.csv");

        File.WriteAllText(
            manifest,
            "\"Path\",\"Hash\"\n" +
            "\"test.dat\",\"invalid\"");

        var result = await _service.VerifyAsync(
            _testDirectory,
            manifest);

        Assert.AreEqual(
            ManifestVerificationStatus.CannotVerify,
            result.Status);
    }

    [TestMethod]
    public async Task VerifyEntries_ValidEntries_ReturnsValid()
    {
        CreateFile("first.dat", "abc");
        CreateFile("second.dat", "abc");

        var entries = new[]
        {
        new ManifestEntry(
            "first.dat",
            ValidHash,
            3),

        new ManifestEntry(
            "second.dat",
            ValidHash,
            3)
    };

        var result = await _service.VerifyEntriesAsync(
            _testDirectory,
            "SHA256SUMS.csv",
            entries);

        Assert.AreEqual(
            ManifestVerificationStatus.Valid,
            result.Status);

        Assert.AreEqual(2, result.ValidFiles);
        Assert.AreEqual(0, result.FailedFiles);
    }

    [TestMethod]
    public async Task VerifyEntries_ReportsCompletedFiles()
    {
        CreateFile("first.dat", "abc");
        CreateFile("second.dat", "abc");

        var entries = new[]
        {
        new ManifestEntry("first.dat", ValidHash),
        new ManifestEntry("second.dat", ValidHash)
    };

        var completed = new List<IntegrityResult>();

        await _service.VerifyEntriesAsync(
            _testDirectory,
            "SHA256SUMS.csv",
            entries,
            fileCompleted: completed.Add);

        Assert.HasCount(2, completed);

        Assert.AreEqual(
            "first.dat",
            Path.GetFileName(completed[0].FilePath));

        Assert.AreEqual(
            "second.dat",
            Path.GetFileName(completed[1].FilePath));
    }

    [TestMethod]
    public async Task VerifyEntries_MissingFile_ReportsCompletion()
    {
        var entries = new[]
        {
        new ManifestEntry("missing.dat", ValidHash)
    };

        var completed = new List<IntegrityResult>();

        var result = await _service.VerifyEntriesAsync(
            _testDirectory,
            "SHA256SUMS.csv",
            entries,
            fileCompleted: completed.Add);

        Assert.HasCount(1, completed);

        Assert.AreEqual(
            IntegrityStatus.Missing,
            completed[0].Status);

        Assert.AreEqual(
            ManifestVerificationStatus.Failed,
            result.Status);
    }

    [TestMethod]
    public async Task VerifyEntries_CancelAfterFirstFile_StopsVerification()
    {
        CreateFile("first.dat", "abc");
        CreateFile("second.dat", "abc");

        var entries = new[]
        {
        new ManifestEntry("first.dat", ValidHash),
        new ManifestEntry("second.dat", ValidHash)
    };

        using var cts = new CancellationTokenSource();

        var completed = new List<IntegrityResult>();

        bool cancelled = false;

        try
        {
            await _service.VerifyEntriesAsync(
                _testDirectory,
                "SHA256SUMS.csv",
                entries,

                fileCompleted:
                    result =>
                    {
                        completed.Add(result);
                        cts.Cancel();
                    },

                cancellationToken: cts.Token);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }

        Assert.IsTrue(cancelled);

        Assert.HasCount(1, completed);
    }

    [TestMethod]
    public async Task VerifyEntries_EmptyEntries_ReturnsCannotVerify()
    {
        var result = await _service.VerifyEntriesAsync(
            _testDirectory,
            "SHA256SUMS.csv",
            Array.Empty<ManifestEntry>());

        Assert.AreEqual(
            ManifestVerificationStatus.CannotVerify,
            result.Status);

        Assert.IsFalse(result.IsAcceptable);
    }
}