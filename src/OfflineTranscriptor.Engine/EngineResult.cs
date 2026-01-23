namespace OfflineTranscriptor.Engine;

public sealed class EngineResult
{
    public bool Success { get; init; }
    public int ExitCode { get; init; }
    public string? DetectedLanguage { get; init; }
    public string? OutputPath { get; init; }
    public string? ErrorMessage { get; init; }
}
