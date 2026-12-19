using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
[DoNotParallelize]
public sealed class ArchiveIntegrationTests
{
    private readonly ArchiveVerificationService _service = new();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [TestCategory("Integration")]
    public async Task VerifyArchives_AllArchives_AreValid()
    {
        string? archiveDirectory =
            Environment.GetEnvironmentVariable(
                "SLAKTFORSKNING_TEST_ARCHIVES");

        string? manifestPath =
            Environment.GetEnvironmentVariable(
                "SLAKTFORSKNING_TEST_ARCHIVE_MANIFEST");

        if (string.IsNullOrWhiteSpace(archiveDirectory))
        {
            Assert.Inconclusive(
                "Integrationstestet kräver miljövariabeln " +
                "SLAKTFORSKNING_TEST_ARCHIVES.");

            return;
        }

        if (string.IsNullOrWhiteSpace(manifestPath))
        {
            manifestPath = null;
        }

        var stopwatch = Stopwatch.StartNew();

        TestContext.WriteLine(
            $"Archive directory: {archiveDirectory}");

        TestContext.WriteLine(
            $"Started: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

        TestContext.WriteLine(string.Empty);

        var result = await _service.VerifyAsync(
            archiveDirectory,
            manifestPath);

        stopwatch.Stop();

        foreach (var file in result.Files)
        {
            TestContext.WriteLine(
                Path.GetFileName(file.FilePath));

            TestContext.WriteLine(
                $"  Status:   {file.Status}");

            TestContext.WriteLine(
                $"  Expected: {file.ExpectedHash}");

            TestContext.WriteLine(
                $"  Actual:   {file.ActualHash}");

            if (!string.IsNullOrWhiteSpace(
                    file.ErrorMessage))
            {
                TestContext.WriteLine(
                    $"  Error:    {file.ErrorMessage}");
            }

            TestContext.WriteLine(string.Empty);
        }

        TestContext.WriteLine(
            "------------------------------------------");

        TestContext.WriteLine("SUMMARY");

        TestContext.WriteLine(
            $"Status:          {result.Status}");

        TestContext.WriteLine(
            $"Total archives:  {result.TotalFiles}");

        TestContext.WriteLine(
            $"Valid archives:  {result.ValidFiles}");

        TestContext.WriteLine(
            $"Failed archives: {result.FailedFiles}");

        TestContext.WriteLine(
            $"Duration:        " +
            $"{stopwatch.Elapsed.TotalSeconds:F2} s");

        if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
        {
            TestContext.WriteLine(
                $"Error: {result.ErrorMessage}");
        }

        Assert.AreEqual(
            ManifestVerificationStatus.Valid,
            result.Status);

        Assert.AreEqual(8, result.TotalFiles);

        Assert.AreEqual(8, result.ValidFiles);

        Assert.AreEqual(0, result.FailedFiles);

        string[] expectedArchives =
        {
            "Sveriges befolkning 1880.zip",
            "SVBEF1890.zip",
            "Sveriges befolkning 1910.zip",
            "SVBEF70.zip",
            "SVBEF80.zip",
            "Sveriges befolkning 1990.zip",
            "Sveriges dödbok 1860-2017.zip",
            "Sveriges dödbok 1901-2013.zip"
        };

        string[] actualArchives = result.Files
            .Select(f => Path.GetFileName(f.FilePath))
            .ToArray();

        CollectionAssert.AreEquivalent(
            expectedArchives,
            actualArchives);
    }
}