using System.Runtime.InteropServices;

namespace Slaktforskning.Services;

public sealed class DesktopShortcutService
{
    public string CreateShortcut(string collectionRoot)
    {
        string executable = Path.Combine(
            collectionRoot,
            "Slaktforskning.exe");

        if (!File.Exists(executable))
        {
            throw new FileNotFoundException(
                "Startmenyn saknas i den lokala samlingen.",
                executable);
        }

        string desktop = Environment.GetFolderPath(
            Environment.SpecialFolder.DesktopDirectory);

        if (string.IsNullOrWhiteSpace(desktop) ||
            !Directory.Exists(desktop))
        {
            throw new DirectoryNotFoundException(
                "Skrivbordskatalogen kunde inte hittas.");
        }

        string shortcutPath = GetAvailableShortcutPath(
            desktop);

        string temporaryPath = Path.Combine(
            desktop,
            $".sf-shortcut-{Guid.NewGuid():N}.lnk");

        Type shellType =
            Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException(
                "Windows stöd för genvägar är inte tillgängligt.");

        object? shellObject = null;
        object? shortcutObject = null;

        try
        {
            shellObject = Activator.CreateInstance(shellType)
                ?? throw new InvalidOperationException(
                    "Windows genvägstjänst kunde inte startas.");

            dynamic shell = shellObject;

            shortcutObject =
                shell.CreateShortcut(temporaryPath);

            dynamic shortcut = shortcutObject;

            shortcut.TargetPath = executable;

            shortcut.WorkingDirectory = collectionRoot;

            shortcut.Description =
                "Starta släktforskningssamlingen";

            shortcut.IconLocation =
                executable + ",0";

            shortcut.Save();

            File.Move(
                temporaryPath,
                shortcutPath,
                overwrite: false);

            return shortcutPath;
        }
        finally
        {
            if (shortcutObject is not null &&
                Marshal.IsComObject(shortcutObject))
            {
                Marshal.ReleaseComObject(shortcutObject);
            }

            if (shellObject is not null &&
                Marshal.IsComObject(shellObject))
            {
                Marshal.ReleaseComObject(shellObject);
            }

            try
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            catch
            {
                // Cleanup is best effort.
            }
        }
    }

    private static string GetAvailableShortcutPath(
        string desktop)
    {
        string path = Path.Combine(
            desktop,
            "Släktforskning.lnk");

        if (!File.Exists(path) &&
            !Directory.Exists(path))
        {
            return path;
        }

        for (int index = 2; index < 1000; index++)
        {
            path = Path.Combine(
                desktop,
                $"Släktforskning ({index}).lnk");

            if (!File.Exists(path) &&
                !Directory.Exists(path))
            {
                return path;
            }
        }

        throw new IOException(
            "Ett ledigt namn för genvägen kunde inte hittas.");
    }
}