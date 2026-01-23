using System.Text.Json;

namespace OfflineTranscriptor.Core;

public sealed class AppSettings
{
    public string ModelName { get; set; } = "medium";
    public bool RecursiveScan { get; set; } = true;
    public bool VocalExtractionEnabled { get; set; } = true;
    public string VadMethod { get; set; } = "silero";
    public int MaxConcurrency { get; set; } = 1;
    public string LanguageSelection { get; set; } = "auto";

    public static AppSettings Load(string path)
    {
        if (!File.Exists(path))
        {
            return new AppSettings();
        }

        var json = File.ReadAllText(path);
        var settings = JsonSerializer.Deserialize<AppSettings>(json);
        return settings ?? new AppSettings();
    }

    public void Save(string path)
    {
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }
}
