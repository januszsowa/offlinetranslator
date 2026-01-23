namespace OfflineTranscriptor.Engine;

public static class OutputManager
{
    public static string GetTranscriptPath(string inputPath)
        => Path.Combine(Path.GetDirectoryName(inputPath) ?? string.Empty, Path.GetFileNameWithoutExtension(inputPath) + ".srt");

    public static string GetTranslationPath(string inputPath)
        => Path.Combine(Path.GetDirectoryName(inputPath) ?? string.Empty, Path.GetFileNameWithoutExtension(inputPath) + ".en.srt");

    public static string GetEngineOutputPath(string inputPath, string outputDirectory)
        => Path.Combine(outputDirectory, Path.GetFileNameWithoutExtension(inputPath) + ".srt");

    public static void EnsureOutputPath(string engineOutputPath, string desiredOutputPath)
    {
        if (!File.Exists(engineOutputPath))
        {
            return;
        }

        if (string.Equals(engineOutputPath, desiredOutputPath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        File.Copy(engineOutputPath, desiredOutputPath, overwrite: true);
    }
}
