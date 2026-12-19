using System.Security.Cryptography;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
public sealed class IntegrityServiceTests
{
    private readonly IntegrityService _service = new();

    private string _testDirectory = null!;

    private const string AbcSha256 =
        "BA7816BF8F01CFEA414140DE5DAE2223" +
        "B00361A396177A9CB410FF61F20015AD";

    private const string EmptySha256 =
        "E3B0C44298FC1C149AFBF4C8996FB924" +
        "27AE41E4649B934CA495991B7852B855";

    // --------------------------------------------------
    // Test setup and cleanup
    // --------------------------------------------------

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "Slaktforskning.Tests",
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

    private string CreateTestFile(
        string content,
        string fileName = "test.dat")
    {
        string path = Path.Combine(
            _testDirectory,
            fileName);

        File.WriteAllText(
            path,
            content,
            new UTF8Encoding(false));

        return path;
    }

    // --------------------------------------------------
    // K07 - Known SHA256
    // --------------------------------------------------

    [TestMethod]
    public async Task ComputeSha256_KnownContent_ReturnsCorrectHash()
    {
        string path = CreateTestFile("abc");

        string hash = await _service.ComputeSha256Async(path);

        Assert.AreEqual(AbcSha256, hash);
    }

    // --------------------------------------------------
    // K08 - Empty file
    // --------------------------------------------------

    [TestMethod]
    public async Task ComputeSha256_EmptyFile_ReturnsCorrectHash()
    {
        string path = CreateTestFile(string.Empty);

        string hash = await _service.ComputeSha256Async(path);

        Assert.AreEqual(EmptySha256, hash);
    }

    // --------------------------------------------------
    // K09 - Multiple read buffers
    // --------------------------------------------------

    [TestMethod]
    public async Task ComputeSha256_LargerFile_ReturnsCorrectHash()
    {
        byte[] content = new byte[3 * 1024 * 1024 + 123];

        new Random(42).NextBytes(content);

        string path = Path.Combine(
            _testDirectory,
            "large.dat");

        File.WriteAllBytes(path, content);

        string expected = Convert.ToHexString(
            SHA256.HashData(content));

        string actual =
            await _service.ComputeSha256Async(path);

        Assert.AreEqual(expected, actual);
    }

    // --------------------------------------------------
    // K10 - Valid file
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_MatchingHash_ReturnsValid()
    {
        string path = CreateTestFile("abc");

        var result = await _service.VerifyFileAsync(
            path,
            AbcSha256);

        Assert.AreEqual(
            IntegrityStatus.Valid,
            result.Status);

        Assert.AreEqual(
            AbcSha256,
            result.ActualHash);

        Assert.IsTrue(result.IsAcceptable);
    }

    // --------------------------------------------------
    // K11 - Lowercase hash
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_LowercaseHash_ReturnsValid()
    {
        string path = CreateTestFile("abc");

        var result = await _service.VerifyFileAsync(
            path,
            AbcSha256.ToLowerInvariant());

        Assert.AreEqual(
            IntegrityStatus.Valid,
            result.Status);
    }

    // --------------------------------------------------
    // K12 - Modified ordinary file
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_ModifiedFile_ReturnsHashMismatch()
    {
        string path = CreateTestFile("modified content");

        var result = await _service.VerifyFileAsync(
            path,
            AbcSha256);

        Assert.AreEqual(
            IntegrityStatus.HashMismatch,
            result.Status);

        Assert.IsFalse(result.IsAcceptable);
    }

    // --------------------------------------------------
    // K13 - Mutable configuration
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_ModifiedConfiguration_ReturnsWarning()
    {
        string path = CreateTestFile(
            "modified configuration",
            "program.ini");

        var result = await _service.VerifyFileAsync(
            path,
            AbcSha256,
            isMutableConfiguration: true);

        Assert.AreEqual(
            IntegrityStatus.ModifiedConfiguration,
            result.Status);

        Assert.IsTrue(result.IsAcceptable);
    }

    // --------------------------------------------------
    // K14 - Missing ordinary file
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_MissingFile_ReturnsMissing()
    {
        string path = Path.Combine(
            _testDirectory,
            "missing.dat");

        var result = await _service.VerifyFileAsync(
            path,
            AbcSha256);

        Assert.AreEqual(
            IntegrityStatus.Missing,
            result.Status);

        Assert.IsFalse(result.IsAcceptable);
    }

    // --------------------------------------------------
    // K15 - Missing mutable configuration
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_MissingConfiguration_ReturnsMissing()
    {
        string path = Path.Combine(
            _testDirectory,
            "missing.ini");

        var result = await _service.VerifyFileAsync(
            path,
            AbcSha256,
            isMutableConfiguration: true);

        Assert.AreEqual(
            IntegrityStatus.Missing,
            result.Status);

        Assert.IsFalse(result.IsAcceptable);
    }

    // --------------------------------------------------
    // K16 - Invalid expected hashes
    // --------------------------------------------------

    [TestMethod]
    [DataRow("")]
    [DataRow("1234")]
    [DataRow("NotAHash")]
    public async Task VerifyFile_InvalidHash_ReturnsInvalidExpectedHash(
        string expectedHash)
    {
        string path = CreateTestFile("abc");

        var result = await _service.VerifyFileAsync(
            path,
            expectedHash);

        Assert.AreEqual(
            IntegrityStatus.InvalidExpectedHash,
            result.Status);

        Assert.IsFalse(result.IsAcceptable);
    }

    // --------------------------------------------------
    // K17 - Locked file
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_LockedFile_ReturnsReadError()
    {
        string path = CreateTestFile("abc");

        using var lockedFile = new FileStream(
            path,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None);

        var result = await _service.VerifyFileAsync(
            path,
            AbcSha256);

        Assert.AreEqual(
            IntegrityStatus.ReadError,
            result.Status);

        Assert.IsFalse(result.IsAcceptable);
    }

    // --------------------------------------------------
    // K18 - Cancellation
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_Cancelled_ReturnsCancellationException()
    {
        string path = CreateTestFile("abc");

        using var cts = new CancellationTokenSource();

        cts.Cancel();

        bool cancelled = false;

        try
        {
            await _service.VerifyFileAsync(
                path,
                AbcSha256,
                cancellationToken: cts.Token);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }

        Assert.IsTrue(cancelled);
    }

    // --------------------------------------------------
    // K19 - Progress reporting
    // --------------------------------------------------

    [TestMethod]
    public async Task ComputeSha256_ReportsProgress()
    {
        string path = CreateTestFile("abc");

        var updates = new List<IntegrityProgress>();

        var progress =
            new InlineProgress<IntegrityProgress>(
                updates.Add);

        await _service.ComputeSha256Async(
            path,
            progress);

        Assert.IsGreaterThanOrEqualTo(2, updates.Count);

        Assert.AreEqual(
            0d,
            updates.First().Percentage);

        Assert.AreEqual(
            100d,
            updates.Last().Percentage);

        Assert.IsTrue(
            updates.All(p =>
                p.Percentage >= 0 &&
                p.Percentage <= 100));
    }

    // --------------------------------------------------
    // K20 - Non-destructive verification
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyFile_DoesNotModifyOriginalFile()
    {
        string path = CreateTestFile("abc");

        byte[] before = File.ReadAllBytes(path);

        await _service.VerifyFileAsync(
            path,
            AbcSha256);

        byte[] after = File.ReadAllBytes(path);

        CollectionAssert.AreEqual(before, after);
    }

    // --------------------------------------------------
    // K21 - Result classification
    // --------------------------------------------------

    [TestMethod]
    [DataRow(IntegrityStatus.Valid, true)]
    [DataRow(IntegrityStatus.ModifiedConfiguration, true)]
    [DataRow(IntegrityStatus.HashMismatch, false)]
    [DataRow(IntegrityStatus.Missing, false)]
    [DataRow(IntegrityStatus.ReadError, false)]
    [DataRow(IntegrityStatus.InvalidExpectedHash, false)]
    public void IntegrityResult_ClassifiesResultCorrectly(
        IntegrityStatus status,
        bool expected)
    {
        var result = new IntegrityResult(
            "test.dat",
            status);

        Assert.AreEqual(
            expected,
            result.IsAcceptable);
    }

    [TestMethod]
    public async Task ComputeSha256_CancelDuringRead_StopsVerification()
    {
        string path = Path.Combine(
            _testDirectory,
            "large.dat");

        byte[] content = new byte[8 * 1024 * 1024];

        File.WriteAllBytes(path, content);

        using var cts = new CancellationTokenSource();

        long processedBytes = 0;

        var progress =
            new InlineProgress<IntegrityProgress>(
                update =>
                {
                    processedBytes = update.BytesProcessed;

                    if (processedBytes >= 1024 * 1024)
                    {
                        cts.Cancel();
                    }
                });

        bool cancelled = false;

        try
        {
            await _service.ComputeSha256Async(
                path,
                progress,
                cts.Token);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }

        Assert.IsTrue(cancelled);

        Assert.IsGreaterThan(
            0L,
            processedBytes);

        Assert.IsLessThan(
            content.LongLength,
            processedBytes);
    }

    // --------------------------------------------------
    // Synchronous progress collector for unit tests
    // --------------------------------------------------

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