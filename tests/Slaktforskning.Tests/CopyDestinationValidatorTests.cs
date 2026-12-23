using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Models;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
public sealed class CopyDestinationValidatorTests
{
    private readonly CopyDestinationValidator
        _validator = new();

    private string _testDirectory = null!;

    private string _source = null!;

    private string _destination = null!;

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "Slaktforskning.DestinationTests",
            Guid.NewGuid().ToString("N"));

        _source = Path.Combine(
            _testDirectory,
            "Source");

        _destination = Path.Combine(
            _testDirectory,
            "Destination");

        Directory.CreateDirectory(_source);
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

    private CollectionCopyPlan CreatePlan(
        string? destination = null,
        long size = 1024)
    {
        return new CollectionCopyPlan(
            _source,
            destination ?? _destination,
            new[]
            {
                new CollectionCopyFile(
                    "test.dat",
                    Path.Combine(_source, "test.dat"),
                    size,
                    DateTime.UtcNow)
            });
    }

    // --------------------------------------------------
    // Valid destination
    // --------------------------------------------------

    [TestMethod]
    public void Validate_NewDestination_IsValid()
    {
        var result = _validator.Validate(
            CreatePlan());

        Assert.IsTrue(result.IsValid);

        Assert.HasCount(0, result.Errors);

        Assert.IsNotNull(result.AvailableBytes);
    }

    // --------------------------------------------------
    // Existing directory
    // --------------------------------------------------

    [TestMethod]
    public void Validate_ExistingDirectory_IsInvalid()
    {
        Directory.CreateDirectory(_destination);

        var result = _validator.Validate(
            CreatePlan());

        Assert.IsFalse(result.IsValid);
    }

    // --------------------------------------------------
    // Existing file
    // --------------------------------------------------

    [TestMethod]
    public void Validate_ExistingFile_IsInvalid()
    {
        File.WriteAllText(
            _destination,
            "Existing content");

        var result = _validator.Validate(
            CreatePlan());

        Assert.IsFalse(result.IsValid);
    }

    // --------------------------------------------------
    // Destination equals source
    // --------------------------------------------------

    [TestMethod]
    public void Validate_SameAsSource_IsInvalid()
    {
        var result = _validator.Validate(
            CreatePlan(_source));

        Assert.IsFalse(result.IsValid);
    }

    // --------------------------------------------------
    // Destination inside source
    // --------------------------------------------------

    [TestMethod]
    public void Validate_InsideSource_IsInvalid()
    {
        string destination = Path.Combine(
            _source,
            "Copy");

        var result = _validator.Validate(
            CreatePlan(destination));

        Assert.IsFalse(result.IsValid);
    }

    // --------------------------------------------------
    // Missing parent directory
    // --------------------------------------------------

    [TestMethod]
    public void Validate_MissingParent_IsInvalid()
    {
        string destination = Path.Combine(
            _testDirectory,
            "Missing",
            "Destination");

        var result = _validator.Validate(
            CreatePlan(destination));

        Assert.IsFalse(result.IsValid);
    }

    // --------------------------------------------------
    // Insufficient storage
    // --------------------------------------------------

    [TestMethod]
    public void Validate_InsufficientSpace_IsInvalid()
    {
        var result = _validator.Validate(
            CreatePlan(size: long.MaxValue / 2));

        Assert.IsFalse(result.IsValid);

        Assert.IsTrue(
            result.Errors.Any(error =>
                error.Contains(
                    "lagringsutrymme",
                    StringComparison.OrdinalIgnoreCase)));
    }

    // --------------------------------------------------
    // Long destination path
    // --------------------------------------------------

    [TestMethod]
    public void Validate_LongPath_ReturnsWarning()
    {
        string destination = Path.Combine(
            _testDirectory,
            new string('A', 50));

        var result = _validator.Validate(
            CreatePlan(destination));

        Assert.IsTrue(
            result.Warnings.Any(warning =>
                warning.Contains(
                    "sökväg",
                    StringComparison.OrdinalIgnoreCase)));
    }
}