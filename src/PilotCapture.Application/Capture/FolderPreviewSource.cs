namespace PilotCapture.Application.Capture;

/// <summary>Read-only JPEG source for the input acceptance window; waits for stable file metadata.</summary>
public sealed class FolderPreviewSource(string folder)
{
    private readonly Dictionary<string, (long Length, long Ticks)> _observed = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (long Length, long Ticks)> _shown = new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyList<string> Scan()
    {
        var ready = new List<string>();
        foreach (var path in Directory.EnumerateFiles(folder).Where(p =>
            Path.GetExtension(p).Equals(".jpg", StringComparison.OrdinalIgnoreCase) || Path.GetExtension(p).Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            .OrderBy(File.GetLastWriteTimeUtc).ThenBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var info = new FileInfo(path); var stamp = (info.Length, info.LastWriteTimeUtc.Ticks);
                if (stamp.Length < 3) continue;
                if (_observed.TryGetValue(path, out var before) && before == stamp &&
                    (!_shown.TryGetValue(path, out var shown) || shown != stamp))
                {
                    using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                    if (file.ReadByte() == 0xff && file.ReadByte() == 0xd8 && file.ReadByte() == 0xff)
                    { ready.Add(path); _shown[path] = stamp; }
                }
                _observed[path] = stamp;
            }
            catch (IOException) { } // In-progress writes and disappearing files retry on a later scan.
        }
        return ready;
    }
}
