using System.Runtime.InteropServices;
using System.Text;

namespace FolderSync;

public static class PathUtil
{
    private const uint FileNameNormalized = 0;
    private const int VolumeNameBufferLength = 1024;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeNameForVolumeMountPoint(
        string lpszVolumeMountPoint, StringBuilder lpszVolumeName, uint cchBufferLength);

    /// <summary>
    /// True if <paramref name="a"/> and <paramref name="b"/> are the same folder, or one is
    /// nested inside the other. Used to stop a mirror sync from targeting (and deleting) the
    /// source — or looping by writing into a subfolder of itself.
    /// </summary>
    public static bool SameOrNested(string a, string b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;

        string na = Normalize(a);
        string nb = Normalize(b);
        const StringComparison ic = StringComparison.OrdinalIgnoreCase;
        char sep = Path.DirectorySeparatorChar;

        return na.Equals(nb, ic)
            || na.StartsWith(nb + sep, ic)
            || nb.StartsWith(na + sep, ic);
    }

    private static string Normalize(string p)
    {
        try { p = Path.GetFullPath(p); } catch { /* keep as-is if it can't be resolved */ }
        return p.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    /// <summary>
    /// Resolves a drive-letter path to a Windows volume-GUID path. The returned path identifies
    /// the same mounted volume even if Windows later assigns it a different drive letter.
    /// Returns null when the volume cannot be resolved. UNC paths are deliberately not converted.
    /// </summary>
    public static string? ToVolumeGuidPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !OperatingSystem.IsWindows()) return null;

        try
        {
            string full = Path.GetFullPath(path);
            string? root = Path.GetPathRoot(full);
            if (string.IsNullOrEmpty(root) || root.Length != 3 || root[1] != ':' || root[2] != '\\')
                return null;

            var volumeName = new StringBuilder(VolumeNameBufferLength);
            if (!GetVolumeNameForVolumeMountPoint(root, volumeName, VolumeNameBufferLength))
                return null;

            string relative = full[root.Length..];
            string guidRoot = volumeName.ToString();
            return relative.Length == 0 ? guidRoot : Path.Combine(guidRoot, relative);
        }
        catch { return null; }
    }

    /// <summary>True when path begins with a Windows volume-GUID root.</summary>
    public static bool IsVolumeGuidPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        return path.StartsWith(@"\\?\\Volume{", StringComparison.OrdinalIgnoreCase)
            && path.IndexOf('}', StringComparison.Ordinal) is int end
            && end > 11
            && (path.Length == end + 1 || path[end + 1] == '\\');
    }

    /// <summary>
    /// True if the drive/share that hosts <paramref name="path"/> is currently mounted and ready.
    /// A volume-GUID path is checked directly, so it remains usable when its drive letter changes.
    /// </summary>
    public static bool DriveAvailable(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        try
        {
            if (IsVolumeGuidPath(path)) return Directory.Exists(path);

            string full = Path.GetFullPath(path);
            string? root = Path.GetPathRoot(full);
            if (string.IsNullOrEmpty(root)) return false;
            if (root.StartsWith(@"\\\\", StringComparison.Ordinal)) return Directory.Exists(root);
            return new DriveInfo(root).IsReady;
        }
        catch { return false; }
    }
}
