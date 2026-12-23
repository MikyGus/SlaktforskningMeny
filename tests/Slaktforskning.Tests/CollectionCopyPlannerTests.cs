using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
public sealed class CollectionCopyPlannerTests
{
    private readonly CollectionCopyPlanner _planner = new();

    private string _testDirectory = null!;

    private string _source = null!;

    private string _destination = null!;

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "Slaktforskning.CopyTests",
            Guid.NewGuid().ToString("N"));

        _source = Path.Combine(
            _testDirectory,
            "Source");

        _destination = Path.Combine(
            _testDirectory,
            "Destination");

        Directory.CreateDirectory(_source);

        Directory.CreateDirectory(
            Path.Combine(_source, "Program"));

        Directory.CreateDirectory(
            Path.Combine(_source, "Assets"));

        Directory.CreateDirectory(
            Path.Combine(_source, "Säkerhetskopior"));

        CreateFile("Slaktforskning.exe", 100);

        CreateFile("LauncherPrograms.json", 50);

        CreateFile(@"Program\database.dat", 1000);

        CreateFile(@"Assets\Header.png", 200);

        CreateFile(
            @"Säkerhetskopior\program.zip",
            500);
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
        string relativePath,
        int size)
    {
        string path = Path.Combine(
            _source,
            relativePath);

        Directory.CreateDirectory(
            Path.GetDirectoryName(path)!);

        File.WriteAllBytes(
            path,
            new byte[size]);
    }

    // --------------------------------------------------
    // Complete inventory
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_ValidCollection_ReturnsAllFiles()
    {
        var plan = _planner.CreatePlan(
            _source,
            _destination);

        Assert.AreEqual(5, plan.TotalFiles);

        Assert.AreEqual(1850L, plan.TotalBytes);

        Assert.AreEqual(_source, plan.SourceRoot);

        Assert.AreEqual(
            _destination,
            plan.DestinationRoot);
    }

    // --------------------------------------------------
    // Nested directories
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_NestedFiles_AreIncluded()
    {
        CreateFile(
            @"Program\Sveriges befolkning 1880\hdbas\data.b",
            500);

        var plan = _planner.CreatePlan(
            _source,
            _destination);

        Assert.AreEqual(6, plan.TotalFiles);

        Assert.AreEqual(2350L, plan.TotalBytes);

        Assert.IsTrue(
            plan.Files.Any(file =>
                file.RelativePath ==
                @"Program\Sveriges befolkning 1880\hdbas\data.b"));
    }

    // --------------------------------------------------
    // Unrelated files
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_UnrelatedRootFiles_AreExcluded()
    {
        CreateFile("PersonalNotes.txt", 100);

        CreateFile("Slaktforskning.pdb", 200);

        CreateFile(@"Private\test.dat", 300);

        var plan = _planner.CreatePlan(
            _source,
            _destination);

        Assert.AreEqual(5, plan.TotalFiles);

        Assert.AreEqual(1850L, plan.TotalBytes);
    }

    // --------------------------------------------------
    // Optional manual
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_ManualExists_IsIncluded()
    {
        CreateFile("Läs mig.pdf", 250);

        var plan = _planner.CreatePlan(
            _source,
            _destination);

        Assert.AreEqual(6, plan.TotalFiles);

        Assert.AreEqual(2100L, plan.TotalBytes);
    }

    // --------------------------------------------------
    // Development build files
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_DevelopmentFiles_AreIncluded()
    {
        CreateFile("Slaktforskning.dll", 100);

        CreateFile("Slaktforskning.deps.json", 50);

        CreateFile(
            "Slaktforskning.runtimeconfig.json",
            25);

        var plan = _planner.CreatePlan(
            _source,
            _destination);

        Assert.AreEqual(8, plan.TotalFiles);

        Assert.AreEqual(2025L, plan.TotalBytes);
    }

    // --------------------------------------------------
    // Missing required files
    // --------------------------------------------------

    [TestMethod]
    [DataRow("Slaktforskning.exe")]
    [DataRow("LauncherPrograms.json")]
    public void CreatePlan_MissingRequiredFile_Throws(
        string fileName)
    {
        File.Delete(
            Path.Combine(_source, fileName));

        Assert.ThrowsExactly<FileNotFoundException>(
            () => _planner.CreatePlan(
                _source,
                _destination));
    }

    // --------------------------------------------------
    // Missing required directories
    // --------------------------------------------------

    [TestMethod]
    [DataRow("Program")]
    [DataRow("Assets")]
    [DataRow("Säkerhetskopior")]
    public void CreatePlan_MissingRequiredDirectory_Throws(
        string directory)
    {
        Directory.Delete(
            Path.Combine(_source, directory),
            recursive: true);

        Assert.ThrowsExactly<DirectoryNotFoundException>(
            () => _planner.CreatePlan(
                _source,
                _destination));
    }

    // --------------------------------------------------
    // Same directory
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_SameDestination_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(
            () => _planner.CreatePlan(
                _source,
                _source));
    }

    // --------------------------------------------------
    // Destination inside source
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_DestinationInsideSource_Throws()
    {
        string destination = Path.Combine(
            _source,
            "LocalCopy");

        Assert.ThrowsExactly<InvalidOperationException>(
            () => _planner.CreatePlan(
                _source,
                destination));
    }

    // --------------------------------------------------
    // Destination contains source
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_DestinationContainsSource_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(
            () => _planner.CreatePlan(
                _source,
                _testDirectory));
    }

    // --------------------------------------------------
    // Similar directory names
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_SimilarDirectoryName_IsAllowed()
    {
        string destination = _source + "-Copy";

        var plan = _planner.CreatePlan(
            _source,
            destination);

        Assert.AreEqual(
            destination,
            plan.DestinationRoot);
    }

    // --------------------------------------------------
    // Cancellation
    // --------------------------------------------------

    [TestMethod]
    public void CreatePlan_Cancelled_Throws()
    {
        using var cts = new CancellationTokenSource();

        cts.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(
            () => _planner.CreatePlan(
                _source,
                _destination,
                cts.Token));
    }
}