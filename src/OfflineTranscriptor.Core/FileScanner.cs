namespace OfflineTranscriptor.Core;

public sealed class FileScanner
{
    public IReadOnlyList<string> Scan(IEnumerable<string> inputPaths, bool recursive)
    {
        var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in inputPaths)
        {
            if (File.Exists(path))
            {
                if (MediaFileExtensions.IsSupported(path))
                {
                    results.Add(Path.GetFullPath(path));
                }

                continue;
            }

            if (!Directory.Exists(path))
            {
                continue;
            }

            var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            foreach (var file in Directory.EnumerateFiles(path, "*.*", searchOption))
            {
                if (MediaFileExtensions.IsSupported(file))
                {
                    results.Add(Path.GetFullPath(file));
                }
            }
        }

        return results.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
