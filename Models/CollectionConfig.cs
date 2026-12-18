namespace Slaktforskning.Models;
public sealed class CollectionConfig
{
    public int SchemaVersion { get; set; }
    public string CollectionName { get; set; } = "Släktforskning";
    public List<CategoryConfig> Categories { get; set; } = new();
}
public sealed class CategoryConfig
{
    public string Name { get; set; } = "";
    public List<ProgramConfig> Programs { get; set; } = new();
}
public sealed class ProgramConfig
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string DisplayTitle { get; set; } = "";
    public string Version { get; set; } = "";
    public string? DatabaseDate { get; set; }
    public string Directory { get; set; } = "";
    public string Executable { get; set; } = "";
    public List<string> RequiredDirectories { get; set; } = new();
    public List<string> MutableFiles { get; set; } = new();
    public string? Illustration { get; set; }
    public string? BackupArchive { get; set; }
}
