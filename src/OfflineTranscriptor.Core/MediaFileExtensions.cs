using System.Collections.Immutable;

namespace OfflineTranscriptor.Core;

public static class MediaFileExtensions
{
    public static readonly ImmutableHashSet<string> Video = ImmutableHashSet.CreateRange(StringComparer.OrdinalIgnoreCase,
    [
        ".mp4", ".mkv", ".mov", ".avi", ".wmv", ".webm"
    ]);

    public static readonly ImmutableHashSet<string> Audio = ImmutableHashSet.CreateRange(StringComparer.OrdinalIgnoreCase,
    [
        ".mp3", ".wav", ".m4a", ".flac", ".aac", ".ogg"
    ]);

    public static readonly ImmutableHashSet<string> All = Video.Union(Audio);

    public static bool IsSupported(string path)
        => All.Contains(Path.GetExtension(path));
}
