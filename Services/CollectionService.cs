using System.Diagnostics;
using System.Text.Json;
using Slaktforskning.Models;
namespace Slaktforskning.Services;
public sealed class CollectionService
{
    public string Root { get; }
    public CollectionConfig Config { get; }
    public CollectionService(string root)
    {
        Root = Path.GetFullPath(root);
        Config = JsonSerializer.Deserialize<CollectionConfig>(File.ReadAllText(Resolve("LauncherPrograms.json")), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidDataException("Konfigurationen är tom.");
        if (Config.SchemaVersion != 1) throw new InvalidDataException("Konfigurationsversionen stöds inte.");
        foreach (var p in Config.Categories.SelectMany(c => c.Programs)) { _ = Resolve(p.Directory); _ = Child(p, p.Executable); foreach(var d in p.RequiredDirectories) _ = Child(p,d); if(p.Illustration != null) _ = Resolve(p.Illustration); }
    }
    public string Resolve(string relative) => Within(Root, relative);
    private static string Within(string root, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative))
        {
            throw new InvalidDataException(
                "Ogiltig relativ sökväg: " + relative);
        }

        string prefix = Path.GetFullPath(root);

        if (!Path.EndsInDirectorySeparator(prefix))
        {
            prefix += Path.DirectorySeparatorChar;
        }

        string full = Path.GetFullPath(Path.Combine(prefix, relative));

        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Sökvägen ligger utanför samlingen: " + relative);
        }

        return full;
    }
    public string Child(ProgramConfig p,string relative) => Within(Resolve(p.Directory),relative);
    public string? Missing(ProgramConfig p)
    {
        if (!File.Exists(Child(p,p.Executable))) return "Programfil saknas.";
        foreach(var d in p.RequiredDirectories) if(!Directory.Exists(Child(p,d))) return "Databaskatalog saknas: " + d;
        return null;
    }
    public void Launch(ProgramConfig p)
    {
        if (Missing(p) is string reason) throw new InvalidOperationException(reason);
        using var process = Process.Start(new ProcessStartInfo { FileName = Child(p,p.Executable), WorkingDirectory = Resolve(p.Directory), UseShellExecute = false });
    }
}
