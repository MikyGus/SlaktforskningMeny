using Microsoft.VisualStudio.TestTools.UnitTesting;
using Slaktforskning.Services;

namespace Slaktforskning.Tests;

[TestClass]
public sealed class ManifestReaderTests
{
    private readonly ManifestReader _reader = new();

    private string _testDirectory = null!;

    private const string ValidHash =
        "BA7816BF8F01CFEA414140DE5DAE2223" +
        "B00361A396177A9CB410FF61F20015AD";

    [TestInitialize]
    public void Initialize()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            "Slaktforskning.ManifestTests",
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

    private string CreateManifest(string content)
    {
        string path = Path.Combine(
            _testDirectory,
            "manifest.csv");

        File.WriteAllText(path, content);

        return path;
    }

    [TestMethod]
    public void Read_ProgramManifest_ReturnsEntry()
    {
        string manifest = CreateManifest(
            "\"Path\",\"Size\",\"SHA256\"\n" +
            $"\"hdbas\\test.b\",\"123\",\"{ValidHash}\"");

        var entries = _reader.Read(manifest);

        Assert.HasCount(1, entries);
        Assert.AreEqual(
            @"hdbas\test.b",
            entries[0].RelativePath);

        Assert.AreEqual(123L, entries[0].Size!.Value);
        Assert.AreEqual(ValidHash, entries[0].Sha256);
    }

    [TestMethod]
    public void Read_ZipManifest_ReturnsEntry()
    {
        string manifest = CreateManifest(
            "\"Path\",\"Hash\"\n" +
            $"\"Sveriges dödbok.zip\",\"{ValidHash}\"");

        var entries = _reader.Read(manifest);

        Assert.HasCount(1, entries);

        Assert.AreEqual(
            "Sveriges dödbok.zip",
            entries[0].RelativePath);

        Assert.IsNull(entries[0].Size);
    }

    [TestMethod]
    public void Read_QuotedCommaInFilename_ReturnsEntry()
    {
        string manifest = CreateManifest(
            "\"Path\",\"Hash\"\n" +
            $"\"Manual, svensk.pdf\",\"{ValidHash}\"");

        var entries = _reader.Read(manifest);

        Assert.AreEqual(
            "Manual, svensk.pdf",
            entries[0].RelativePath);
    }

    [TestMethod]
    public void Read_InvalidHash_ThrowsException()
    {
        string manifest = CreateManifest(
            "\"Path\",\"Hash\"\n" +
            "\"test.dat\",\"1234\"");

        Assert.ThrowsExactly<InvalidDataException>(
            () => _reader.Read(manifest));
    }

    [TestMethod]
    public void Read_DuplicatePath_ThrowsException()
    {
        string manifest = CreateManifest(
            "\"Path\",\"Hash\"\n" +
            $"\"test.dat\",\"{ValidHash}\"\n" +
            $"\"TEST.DAT\",\"{ValidHash}\"");

        Assert.ThrowsExactly<InvalidDataException>(
            () => _reader.Read(manifest));
    }

    [TestMethod]
    public void Read_EmptyManifest_ThrowsException()
    {
        string manifest = CreateManifest(
            "\"Path\",\"Hash\"");

        Assert.ThrowsExactly<InvalidDataException>(
            () => _reader.Read(manifest));
    }

    [TestMethod]
    public void Read_MissingColumn_ThrowsException()
    {
        string manifest = CreateManifest(
            "\"Path\",\"Size\"\n" +
            "\"test.dat\",\"123\"");

        Assert.ThrowsExactly<InvalidDataException>(
            () => _reader.Read(manifest));
    }

    [TestMethod]
    public void Read_NegativeSize_ThrowsException()
    {
        string manifest = CreateManifest(
            "\"Path\",\"Size\",\"SHA256\"\n" +
            $"\"test.dat\",\"-1\",\"{ValidHash}\"");

        Assert.ThrowsExactly<InvalidDataException>(
            () => _reader.Read(manifest));
    }

    [TestMethod]
    [DataRow(@"..\test.dat")]
    [DataRow(@"C:\test.dat")]
    [DataRow(@"C:test.dat")]
    [DataRow(@"\\server\share\test.dat")]
    [DataRow(@"hdbas\..\test.dat")]
    [DataRow("/test.dat")]
    [DataRow("")]
    public void NormalizeRelativePath_InvalidPath_ThrowsException(
        string relativePath)
    {
        Assert.ThrowsExactly<InvalidDataException>(
            () => ManifestReader.NormalizeRelativePath(
                relativePath));
    }

    [TestMethod]
    public void NormalizeRelativePath_ForwardSlash_Normalizes()
    {
        string result =
            ManifestReader.NormalizeRelativePath(
                "hdbas/test.dat");

        Assert.AreEqual(
            @"hdbas\test.dat",
            result);
    }

    [TestMethod]
    public void ResolveFilePath_DriveRoot_ReturnsCorrectPath()
    {
        string result =
            ManifestReader.ResolveFilePath(
                @"T:\",
                "test.dat");

        Assert.AreEqual(
            @"T:\test.dat",
            result);
    }
}