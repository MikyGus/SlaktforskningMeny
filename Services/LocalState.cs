using System.Text.Json;
namespace Slaktforskning.Services;
internal static class LocalState
{
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Slaktforskning");
    public static string LogPath => Path.Combine(Folder,"Logs","Slaktforskning.log");
    private static string SettingsPath => Path.Combine(Folder,"Settings.json");
    public static void Log(Exception ex, string operation)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!); File.AppendAllText(LogPath,$"{DateTimeOffset.Now:O} {operation}: {ex.GetType().Name}: {ex.Message}{Environment.NewLine}"); } catch { }
    }
    public static void Restore(Form form)
    {
        try {
            if (!File.Exists(SettingsPath)) return;
            var s=JsonSerializer.Deserialize<WindowState>(File.ReadAllText(SettingsPath));
            if(s==null || s.Width<form.MinimumSize.Width || s.Height<form.MinimumSize.Height) return;
            var r=new Rectangle(s.X,s.Y,s.Width,s.Height);
            if(!Screen.AllScreens.Any(x=>x.WorkingArea.Contains(new Rectangle(r.X,r.Y,Math.Min(120,r.Width),Math.Min(40,r.Height))) && r.Width<=x.WorkingArea.Width && r.Height<=x.WorkingArea.Height)) return;
            form.StartPosition=FormStartPosition.Manual; form.Bounds=r;
            if(s.Maximized) form.WindowState=FormWindowState.Maximized;
        } catch(Exception ex) { Log(ex,"Läsa fönsterinställningar"); }
    }
    public static void Save(Form form)
    {
        try { var r=form.WindowState==FormWindowState.Normal?form.Bounds:form.RestoreBounds; Directory.CreateDirectory(Folder); File.WriteAllText(SettingsPath,JsonSerializer.Serialize(new WindowState(r.X,r.Y,r.Width,r.Height,form.WindowState==FormWindowState.Maximized))); } catch(Exception ex) { Log(ex,"Spara fönsterinställningar"); }
    }
    public sealed record WindowState(int X,int Y,int Width,int Height,bool Maximized);
}
