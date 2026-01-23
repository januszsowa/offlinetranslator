namespace OfflineTranscriptor.Engine;

public sealed class EngineOptions
{
    public required string ExecutablePath { get; init; }
    public required string ModelName { get; init; }
    public required string InputPath { get; init; }
    public required string OutputDirectory { get; init; }
    public string? Language { get; init; }
    public bool EnableVocalExtraction { get; init; }
    public string VadMethod { get; init; } = "silero";
    public bool TranslateToEnglish { get; init; }
    public bool PrintProgress { get; init; } = true;
}
