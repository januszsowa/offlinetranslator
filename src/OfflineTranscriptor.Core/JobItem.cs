namespace OfflineTranscriptor.Core;

public sealed class JobItem
{
    public JobItem(string inputPath)
    {
        InputPath = inputPath;
        FileName = Path.GetFileName(inputPath);
        Status = JobStatus.Pending;
    }

    public string InputPath { get; }
    public string FileName { get; }
    public JobStatus Status { get; set; }
    public string? DetectedLanguage { get; set; }
    public string? TranscriptPath { get; set; }
    public string? TranslationPath { get; set; }
    public string? ErrorMessage { get; set; }
    public TimeSpan? Duration { get; set; }
}
