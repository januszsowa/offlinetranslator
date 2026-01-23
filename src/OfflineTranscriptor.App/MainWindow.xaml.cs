using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using Microsoft.Win32;
using OfflineTranscriptor.Core;
using OfflineTranscriptor.Engine;
using Forms = System.Windows.Forms;

namespace OfflineTranscriptor.App;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly FileScanner _scanner = new();
    private readonly JobQueue _queue = new();
    private readonly ObservableCollection<JobItemView> _queueItems = new();
    private readonly EngineRunner _engineRunner = new();
    private CancellationTokenSource? _cts;
    private bool _isRunning;
    private bool _stopAfterCurrent;
    private AppSettings _settings;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        _settings = AppSettings.Load(SettingsPath);
        ApplySettingsToUi();
        _engineRunner.ProgressChanged += (_, percent) =>
        {
            Dispatcher.Invoke(() => StatusText.Text = $"Processing... {percent}%");
        };
    }

    public ObservableCollection<JobItemView> QueueItems => _queueItems;

    public event PropertyChangedEventHandler? PropertyChanged;

    private static string AppRoot => AppContext.BaseDirectory;
    private static string SettingsPath => Path.Combine(AppRoot, "settings.json");

    private void AddFiles_OnClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "Media Files|*.mp4;*.mkv;*.mov;*.avi;*.wmv;*.webm;*.mp3;*.wav;*.m4a;*.flac;*.aac;*.ogg|All Files|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            EnqueuePaths(dialog.FileNames);
        }
    }

    private void AddFolder_OnClick(object sender, RoutedEventArgs e)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Select a folder to scan for media files"
        };

        if (dialog.ShowDialog() == Forms.DialogResult.OK)
        {
            EnqueuePaths([dialog.SelectedPath]);
        }
    }

    private void Start_OnClick(object sender, RoutedEventArgs e)
    {
        if (_isRunning)
        {
            return;
        }

        _stopAfterCurrent = false;
        SaveSettingsFromUi();
        _cts = new CancellationTokenSource();
        _ = RunQueueAsync(_cts.Token);
    }

    private void Stop_OnClick(object sender, RoutedEventArgs e)
    {
        _stopAfterCurrent = true;
        StatusText.Text = "Stopping after current file...";
    }

    private void ClearCompleted_OnClick(object sender, RoutedEventArgs e)
    {
        var remaining = _queueItems.Where(item => item.Status is JobStatus.Pending or JobStatus.Running).ToList();
        _queueItems.Clear();
        foreach (var item in remaining)
        {
            _queueItems.Add(item);
        }
    }

    private void Window_OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            EnqueuePaths(paths);
        }
    }

    private void EnqueuePaths(IEnumerable<string> paths)
    {
        var recursive = RecursiveCheck.IsChecked == true;
        var files = _scanner.Scan(paths, recursive);

        foreach (var file in files)
        {
            var job = new JobItem(file);
            if (_queue.Enqueue(job))
            {
                _queueItems.Add(new JobItemView(job));
            }
        }

        StatusText.Text = $"Queued {files.Count} item(s).";
    }

    private async Task RunQueueAsync(CancellationToken cancellationToken)
    {
        _isRunning = true;
        try
        {
            foreach (var item in _queueItems.Where(item => item.Status == JobStatus.Pending).ToList())
            {
                if (_stopAfterCurrent)
                {
                    break;
                }

                await ProcessItemAsync(item, cancellationToken);
            }
        }
        finally
        {
            _isRunning = false;
            StatusText.Text = "Idle.";
        }
    }

    private async Task ProcessItemAsync(JobItemView item, CancellationToken cancellationToken)
    {
        var modelFolder = Path.Combine(AppRoot, "_models", $"faster-whisper-{_settings.ModelName}");
        if (!Directory.Exists(modelFolder))
        {
            item.SetFailed($"Model not found locally: {modelFolder}");
            StatusText.Text = "Model missing. App is offline-only.";
            return;
        }

        var enginePath = Path.Combine(AppRoot, "faster-whisper-xxl.exe");
        if (!File.Exists(enginePath))
        {
            item.SetFailed("Missing faster-whisper-xxl.exe next to the app.");
            return;
        }

        item.Status = JobStatus.Running;
        item.ErrorMessage = null;
        item.NotifyAll();

        var workingDir = Path.Combine(AppRoot, "work", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workingDir);

        var stopwatch = Stopwatch.StartNew();
        var transcriptResult = await _engineRunner.RunAsync(BuildOptions(item.InputPath, workingDir, false, null), cancellationToken);
        if (!transcriptResult.Success)
        {
            item.SetFailed(transcriptResult.ErrorMessage ?? "Transcription failed.");
            return;
        }

        item.DetectedLanguage = transcriptResult.DetectedLanguage;
        var transcriptPath = OutputManager.GetTranscriptPath(item.InputPath);
        OutputManager.EnsureOutputPath(transcriptResult.OutputPath ?? string.Empty, transcriptPath);
        item.TranscriptPath = transcriptPath;

        var shouldTranslate = ShouldTranslate(_settings.LanguageSelection, transcriptResult.DetectedLanguage);
        if (shouldTranslate)
        {
            var translationResult = await _engineRunner.RunAsync(BuildOptions(item.InputPath, workingDir, true, transcriptResult.DetectedLanguage), cancellationToken);
            if (!translationResult.Success)
            {
                item.SetFailed(translationResult.ErrorMessage ?? "Translation failed.");
                return;
            }

            var translationPath = OutputManager.GetTranslationPath(item.InputPath);
            OutputManager.EnsureOutputPath(translationResult.OutputPath ?? string.Empty, translationPath);
            item.TranslationPath = translationPath;
        }

        stopwatch.Stop();
        item.Duration = stopwatch.Elapsed;
        item.Status = JobStatus.Completed;
        item.NotifyAll();
    }

    private EngineOptions BuildOptions(string inputPath, string outputDirectory, bool translateToEnglish, string? detectedLanguage)
    {
        var language = _settings.LanguageSelection;
        if (translateToEnglish && string.Equals(language, "auto", StringComparison.OrdinalIgnoreCase))
        {
            language = detectedLanguage ?? "auto";
        }

        return new EngineOptions
        {
            ExecutablePath = Path.Combine(AppRoot, "faster-whisper-xxl.exe"),
            ModelName = _settings.ModelName,
            InputPath = inputPath,
            OutputDirectory = outputDirectory,
            Language = language,
            EnableVocalExtraction = _settings.VocalExtractionEnabled,
            VadMethod = _settings.VadMethod,
            TranslateToEnglish = translateToEnglish
        };
    }

    private static bool ShouldTranslate(string languageSelection, string? detectedLanguage)
    {
        if (IsEnglish(languageSelection))
        {
            return false;
        }

        if (string.Equals(languageSelection, "auto", StringComparison.OrdinalIgnoreCase))
        {
            return !IsEnglish(detectedLanguage);
        }

        return true;
    }

    private static bool IsEnglish(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return false;
        }

        return language.StartsWith("en", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(language, "english", StringComparison.OrdinalIgnoreCase);
    }

    private void SaveSettingsFromUi()
    {
        _settings.LanguageSelection = LanguageText.Text.Trim();
        _settings.ModelName = ModelText.Text.Trim();
        _settings.VadMethod = VadText.Text.Trim();
        _settings.VocalExtractionEnabled = VocalExtractionCheck.IsChecked == true;
        _settings.RecursiveScan = RecursiveCheck.IsChecked == true;
        _settings.Save(SettingsPath);
    }

    private void ApplySettingsToUi()
    {
        LanguageText.Text = _settings.LanguageSelection;
        ModelText.Text = _settings.ModelName;
        VadText.Text = _settings.VadMethod;
        VocalExtractionCheck.IsChecked = _settings.VocalExtractionEnabled;
        RecursiveCheck.IsChecked = _settings.RecursiveScan;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class JobItemView : INotifyPropertyChanged
{
    private readonly JobItem _item;

    public JobItemView(JobItem item)
    {
        _item = item;
    }

    public string FileName => _item.FileName;

    public JobStatus Status
    {
        get => _item.Status;
        set
        {
            if (_item.Status != value)
            {
                _item.Status = value;
                OnPropertyChanged();
            }
        }
    }

    public string? DetectedLanguage
    {
        get => _item.DetectedLanguage;
        set
        {
            if (_item.DetectedLanguage != value)
            {
                _item.DetectedLanguage = value;
                OnPropertyChanged();
            }
        }
    }

    public string? TranscriptPath
    {
        get => _item.TranscriptPath;
        set
        {
            if (_item.TranscriptPath != value)
            {
                _item.TranscriptPath = value;
                OnPropertyChanged();
            }
        }
    }

    public string? TranslationPath
    {
        get => _item.TranslationPath;
        set
        {
            if (_item.TranslationPath != value)
            {
                _item.TranslationPath = value;
                OnPropertyChanged();
            }
        }
    }

    public string? ErrorMessage
    {
        get => _item.ErrorMessage;
        set
        {
            if (_item.ErrorMessage != value)
            {
                _item.ErrorMessage = value;
                OnPropertyChanged();
            }
        }
    }

    public TimeSpan? Duration
    {
        get => _item.Duration;
        set
        {
            if (_item.Duration != value)
            {
                _item.Duration = value;
                OnPropertyChanged();
            }
        }
    }

    public string InputPath => _item.InputPath;

    public void SetFailed(string message)
    {
        Status = JobStatus.Failed;
        ErrorMessage = message;
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(ErrorMessage));
    }

    public void NotifyAll()
    {
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(DetectedLanguage));
        OnPropertyChanged(nameof(TranscriptPath));
        OnPropertyChanged(nameof(TranslationPath));
        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(Duration));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
