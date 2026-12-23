using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Slaktforskning.Services;

internal static class WindowsPathResolver
{
    private const uint FileShareRead = 0x00000001;
    private const uint FileShareWrite = 0x00000002;
    private const uint FileShareDelete = 0x00000004;

    private const uint OpenExisting = 3;

    private const uint FileFlagBackupSemantics =
        0x02000000;

    public static string ResolveExistingDirectory(
        string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException(
                directory);
        }

        using SafeFileHandle handle = CreateFileW(
            directory,
            0,
            FileShareRead |
            FileShareWrite |
            FileShareDelete,
            IntPtr.Zero,
            OpenExisting,
            FileFlagBackupSemantics,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error());
        }

        var buffer = new StringBuilder(1024);

        uint length = GetFinalPathNameByHandleW(
            handle,
            buffer,
            (uint)buffer.Capacity,
            0);

        if (length == 0)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error());
        }

        if (length >= buffer.Capacity)
        {
            buffer = new StringBuilder(
                checked((int)length + 1));

            length = GetFinalPathNameByHandleW(
                handle,
                buffer,
                (uint)buffer.Capacity,
                0);

            if (length == 0 ||
                length >= buffer.Capacity)
            {
                throw new IOException(
                    "Katalogens verkliga sökväg " +
                    "kunde inte identifieras.");
            }
        }

        string path = buffer.ToString();

        if (path.StartsWith(
                @"\\?\UNC\",
                StringComparison.OrdinalIgnoreCase))
        {
            path = @"\\" + path[8..];
        }
        else if (path.StartsWith(
                     @"\\?\",
                     StringComparison.Ordinal))
        {
            path = path[4..];
        }

        return CollectionCopyPlanner
            .NormalizeDirectory(path);
    }

    public static string ResolveNewDirectory(
        string directory)
    {
        directory = CollectionCopyPlanner
            .NormalizeDirectory(directory);

        string parent = Path.GetDirectoryName(directory)
            ?? throw new IOException(
                "Målkatalogen saknar överordnad katalog.");

        string resolvedParent =
            ResolveExistingDirectory(parent);

        return CollectionCopyPlanner.NormalizeDirectory(
            Path.Combine(
                resolvedParent,
                Path.GetFileName(directory)));
    }

    public static void EnsureNoReparsePointsInAncestors(
        string directory)
    {
        DirectoryInfo? current =
            new DirectoryInfo(directory);

        while (current is not null)
        {
            CollectionCopyPlanner.EnsureNotReparsePoint(
                current.FullName);

            current = current.Parent;
        }
    }

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        IntPtr securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(
        SafeFileHandle file,
        StringBuilder filePath,
        uint filePathLength,
        uint flags);

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern bool CreateDirectoryW(
        string path,
        IntPtr securityAttributes);

    public static void CreateNewDirectory(
        string path)
    {
        if (!CreateDirectoryW(path, IntPtr.Zero))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error());
        }
    }
}