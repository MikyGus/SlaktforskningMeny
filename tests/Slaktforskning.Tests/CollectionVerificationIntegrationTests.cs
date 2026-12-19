using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class CollectionVerificationIntegrationTests
{
    public TestContext TestContext { get; set; } = null!;

    // --------------------------------------------------
    // Setup helpers
    // --------------------------------------------------

    private static CollectionVerificationService CreateService()
    {
        string? root =
            Environment.GetEnvironmentVariable(
                "SLAKTFORSKNING_TEST_ROOT");

        if (string.IsNullOrWhiteSpace(root))
        {
            Assert.Inconclusive(
                "Miljövariabeln SLAKTFORSKNING_TEST_ROOT saknas.");
        }

        var collection = new CollectionService(root!);

        return new CollectionVerificationService(collection);
    }

    // --------------------------------------------------
    // Verification targets
    // --------------------------------------------------

    [TestMethod]
    public void CreateTargets_ProgramFiles_ReturnsEightTargets()
    {
        var service = CreateService();

        var targets = service.CreateTargets(
            CollectionVerificationScope.ProgramFiles);

        Assert.HasCount(8, targets);

        Assert.IsTrue(
            targets.All(t => !t.IsArchiveCollection));

        foreach (var target in targets)
        {
            TestContext.WriteLine(target.Name);

            TestContext.WriteLine(
                $"  Root: {target.RootDirectory}");

            TestContext.WriteLine(
                $"  Manifest: {target.ManifestPath}");

            TestContext.WriteLine(
                $"  Mutable files: " +
                string.Join(", ", target.MutableFiles));

            TestContext.WriteLine(
                $"  Required files: " +
                string.Join(", ", target.RequiredFiles));

            Assert.IsTrue(
                Directory.Exists(target.RootDirectory));

            Assert.IsTrue(
                File.Exists(target.ManifestPath));

            Assert.IsTrue(
                target.RequiredFiles.Count > 0);

            foreach (string file in target.RequiredFiles)
            {
                Assert.IsTrue(
                    File.Exists(
                        ManifestReader.ResolveFilePath(
                            target.RootDirectory,
                            file)));
            }

            Assert.IsTrue(
                target.MutableFiles.Any());

            foreach (string file in target.MutableFiles)
            {
                Assert.IsTrue(
                    File.Exists(
                        ManifestReader.ResolveFilePath(
                            target.RootDirectory,
                            file)));
            }
        }
    }

    [TestMethod]
    public void CreateTargets_BackupArchives_ReturnsOneTarget()
    {
        var service = CreateService();

        var targets = service.CreateTargets(
            CollectionVerificationScope.BackupArchives);

        Assert.HasCount(1, targets);

        var target = targets[0];

        Assert.IsTrue(target.IsArchiveCollection);

        Assert.HasCount(8, target.RequiredFiles);

        Assert.HasCount(0, target.MutableFiles);

        Assert.IsTrue(
            Directory.Exists(target.RootDirectory));

        Assert.IsTrue(
            File.Exists(target.ManifestPath));

        foreach (string archive in target.RequiredFiles)
        {
            TestContext.WriteLine(archive);

            Assert.IsTrue(
                File.Exists(
                    ManifestReader.ResolveFilePath(
                        target.RootDirectory,
                        archive)));
        }
    }

    [TestMethod]
    public void CreateTargets_EntireCollection_ReturnsNineTargets()
    {
        var service = CreateService();

        var targets = service.CreateTargets(
            CollectionVerificationScope.EntireCollection);

        Assert.HasCount(9, targets);

        Assert.AreEqual(
            8,
            targets.Count(t => !t.IsArchiveCollection));

        Assert.AreEqual(
            1,
            targets.Count(t => t.IsArchiveCollection));
    }

    // --------------------------------------------------
    // Complete collection verification
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyEntireCollection_AllFilesAreAcceptable()
    {
        var service = CreateService();

        var completedTargets =
            new List<VerificationTargetResult>();

        CollectionVerificationProgress? lastProgress = null;

        int progressReports = 0;

        bool progressIsMonotonic = true;

        var progress =
            new InlineProgress<CollectionVerificationProgress>(
                update =>
                {
                    if (lastProgress is not null &&
                        update.CompletedFiles <
                            lastProgress.CompletedFiles)
                    {
                        progressIsMonotonic = false;
                    }

                    lastProgress = update;

                    progressReports++;
                });

        var targetProgress =
            new InlineProgress<VerificationTargetResult>(
                completedTargets.Add);

        var stopwatch = Stopwatch.StartNew();

        CollectionVerificationResult result =
            await service.VerifyAsync(
                CollectionVerificationScope.EntireCollection,
                progress: progress,
                targetCompleted: targetProgress);

        stopwatch.Stop();

        foreach (var target in result.Targets)
        {
            TestContext.WriteLine(
                target.Target.Name);

            TestContext.WriteLine(
                $"  Status: {target.Result.Status}");

            TestContext.WriteLine(
                $"  Files: {target.Result.TotalFiles}");

            TestContext.WriteLine(
                $"  Valid: {target.Result.ValidFiles}");

            TestContext.WriteLine(
                $"  Failed: {target.Result.FailedFiles}");

            TestContext.WriteLine(
                $"  Duration: " +
                $"{target.Duration.TotalSeconds:F2} s");

            if (target.Result.ErrorMessage is not null)
            {
                TestContext.WriteLine(
                    $"  Error: {target.Result.ErrorMessage}");
            }

            foreach (var file in target.Result.Files.Where(
                         f => f.Status != IntegrityStatus.Valid))
            {
                TestContext.WriteLine(
                    $"  [{file.Status}] {file.FilePath}");
            }

            TestContext.WriteLine(string.Empty);
        }

        TestContext.WriteLine(
            "------------------------------------------");

        TestContext.WriteLine("SUMMARY");

        TestContext.WriteLine(
            $"Targets: {result.TotalTargets}");

        TestContext.WriteLine(
            $"Total files: {result.TotalFiles}");

        TestContext.WriteLine(
            $"Valid files: {result.ValidFiles}");

        TestContext.WriteLine(
            $"Modified configurations: " +
            $"{result.ModifiedConfigurations}");

        TestContext.WriteLine(
            $"Failed files: {result.FailedFiles}");

        TestContext.WriteLine(
            $"Completed target callbacks: " +
            $"{completedTargets.Count}");

        TestContext.WriteLine(
            $"Progress reports: {progressReports}");

        TestContext.WriteLine(
            $"Final percentage: " +
            $"{lastProgress?.OverallPercentage:F2}");

        TestContext.WriteLine(
            $"Total duration: " +
            $"{stopwatch.Elapsed.TotalSeconds:F2} s");

        Assert.IsTrue(result.IsAcceptable);

        Assert.AreEqual(9, result.TotalTargets);

        Assert.AreEqual(752, result.TotalFiles);

        Assert.AreEqual(
            752,
            result.ValidFiles + result.ModifiedConfigurations);

        Assert.AreEqual(0, result.FailedFiles);

        Assert.HasCount(9, completedTargets);

        Assert.IsTrue(progressIsMonotonic);

        Assert.IsGreaterThan(0, progressReports);

        Assert.IsNotNull(lastProgress);

        Assert.AreEqual(
            100d,
            lastProgress!.OverallPercentage);

        Assert.AreEqual(
            752,
            lastProgress.CompletedFiles);

        Assert.AreEqual(
            752,
            lastProgress.TotalFiles);

        Assert.AreEqual(
            9,
            lastProgress.CompletedTargets);

        Assert.AreEqual(
            9,
            lastProgress.TotalTargets);
    }

    // --------------------------------------------------
    // Cancellation of collection verification
    // --------------------------------------------------

    [TestMethod]
    public async Task VerifyCollection_CancelAfterFirstFile_Stops()
    {
        var service = CreateService();

        using var cts = new CancellationTokenSource();

        int completedFiles = 0;

        bool cancelled = false;

        var progress =
            new InlineProgress<CollectionVerificationProgress>(
                update =>
                {
                    completedFiles = update.CompletedFiles;

                    if (completedFiles >= 1)
                    {
                        cts.Cancel();
                    }
                });

        try
        {
            await service.VerifyAsync(
                CollectionVerificationScope.ProgramFiles,
                progress: progress,
                cancellationToken: cts.Token);
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }

        Assert.IsTrue(cancelled);

        Assert.AreEqual(1, completedFiles);
    }

    // --------------------------------------------------
    // Synchronous progress collector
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