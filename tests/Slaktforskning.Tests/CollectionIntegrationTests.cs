using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
[DoNotParallelize]
public sealed class CollectionIntegrationTests
{
    private readonly ManifestVerificationService _service = new();

    public TestContext TestContext { get; set; } = null!;

    private static readonly (string Directory, string MutableFile)[]
        Programs =
        {
            (
                "Sveriges befolkning 1880",
                "bef1880.ini"
            ),
            (
                "Sveriges befolkning 1890",
                "bef1890.ini"
            ),
            (
                "Sveriges befolkning 1910",
                "bef1910.ini"
            ),
            (
                "Sveriges befolkning 1970",
                "bef70.ini"
            ),
            (
                "Sveriges befolkning 1980",
                "bef80.ini"
            ),
            (
                "Sveriges befolkning 1990",
                "bef1990.ini"
            ),
            (
                "Sveriges dödbok 1860-2017",
                "sdb72.ini"
            ),
            (
                "Sveriges dödbok 1901-2013",
                "sdb6.ini"
            )
        };

    [TestMethod]
    [TestCategory("Integration")]
    public async Task VerifyCollection_AllPrograms_AreAcceptable()
    {
        string? collectionRoot =
            Environment.GetEnvironmentVariable(
                "SLAKTFORSKNING_TEST_ROOT");

        if (string.IsNullOrWhiteSpace(collectionRoot))
        {
            Assert.Inconclusive(
                "Integrationstestet kräver miljövariabeln " +
                "SLAKTFORSKNING_TEST_ROOT.");
        }

        string programsRoot = Path.Combine(
            collectionRoot!,
            "Program");

        if (!Directory.Exists(programsRoot))
        {
            Assert.Fail(
                $"Programkatalogen saknas: {programsRoot}");
        }

        var stopwatch = Stopwatch.StartNew();

        var failedPrograms = new List<string>();

        int totalFiles = 0;
        int validFiles = 0;
        int modifiedConfigurations = 0;
        int failedFiles = 0;

        TestContext.WriteLine(
            $"Collection: {collectionRoot}");

        TestContext.WriteLine(
            $"Started: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

        TestContext.WriteLine(string.Empty);

        foreach (var program in Programs)
        {
            string programRoot = Path.Combine(
                programsRoot,
                program.Directory);

            string manifestPath = Path.Combine(
                programRoot,
                "SHA256SUMS.csv");

            var programStopwatch = Stopwatch.StartNew();

            ManifestVerificationResult result =
                await _service.VerifyAsync(
                    rootDirectory: programRoot,
                    manifestPath: manifestPath,
                    mutableFiles:
                        new[] { program.MutableFile });

            programStopwatch.Stop();

            totalFiles += result.TotalFiles;
            validFiles += result.ValidFiles;

            modifiedConfigurations +=
                result.ModifiedConfigurations;

            failedFiles += result.FailedFiles;

            TestContext.WriteLine(
                program.Directory);

            TestContext.WriteLine(
                $"  Status:        {result.Status}");

            TestContext.WriteLine(
                $"  Files:         {result.TotalFiles}");

            TestContext.WriteLine(
                $"  Valid:         {result.ValidFiles}");

            TestContext.WriteLine(
                $"  Configuration: {result.ModifiedConfigurations}");

            TestContext.WriteLine(
                $"  Failed:        {result.FailedFiles}");

            TestContext.WriteLine(
                $"  Duration:      " +
                $"{programStopwatch.Elapsed.TotalSeconds:F2} s");

            if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
            {
                TestContext.WriteLine(
                    $"  Error: {result.ErrorMessage}");
            }

            foreach (var file in result.Files.Where(
                         f => f.Status != IntegrityStatus.Valid))
            {
                TestContext.WriteLine(
                    $"  [{file.Status}] " +
                    Path.GetRelativePath(
                        programRoot,
                        file.FilePath));

                if (!string.IsNullOrWhiteSpace(
                        file.ErrorMessage))
                {
                    TestContext.WriteLine(
                        $"    {file.ErrorMessage}");
                }
            }

            if (!result.IsAcceptable)
            {
                failedPrograms.Add(program.Directory);
            }

            TestContext.WriteLine(string.Empty);
        }

        stopwatch.Stop();

        TestContext.WriteLine(
            "------------------------------------------");

        TestContext.WriteLine("SUMMARY");

        TestContext.WriteLine(
            $"Programs:                {Programs.Length}");

        TestContext.WriteLine(
            $"Acceptable programs:     " +
            $"{Programs.Length - failedPrograms.Count}");

        TestContext.WriteLine(
            $"Failed programs:         {failedPrograms.Count}");

        TestContext.WriteLine(
            $"Total files:             {totalFiles}");

        TestContext.WriteLine(
            $"Valid files:             {validFiles}");

        TestContext.WriteLine(
            $"Modified configurations: {modifiedConfigurations}");

        TestContext.WriteLine(
            $"Failed files:            {failedFiles}");

        TestContext.WriteLine(
            $"Total duration:          " +
            $"{stopwatch.Elapsed.TotalSeconds:F2} s");

        Assert.HasCount(
            0,
            failedPrograms,
            "Programs that failed verification: " +
            string.Join(", ", failedPrograms));
    }
}