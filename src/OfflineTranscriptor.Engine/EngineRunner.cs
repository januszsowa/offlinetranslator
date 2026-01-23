using System.Diagnostics;
using System.Text.RegularExpressions;

namespace OfflineTranscriptor.Engine;

public sealed class EngineRunner
{
    private static readonly Regex ProgressRegex = new(@"(?<percent>\d{1,3})%", RegexOptions.Compiled);
    private static readonly Regex LanguageRegex = new(@"Detected\s+language\s*:\s*(?<lang>\w+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public event EventHandler<int>? ProgressChanged;

    public async Task<EngineResult> RunAsync(EngineOptions options, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = options.ExecutablePath,
            Arguments = BuildArguments(options),
            WorkingDirectory = Path.GetDirectoryName(options.ExecutablePath) ?? Environment.CurrentDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        var output = new List<string>();
        var error = new List<string>();
        string? detectedLanguage = null;

        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is null)
            {
                return;
            }

            output.Add(args.Data);
            var match = ProgressRegex.Match(args.Data);
            if (match.Success && int.TryParse(match.Groups["percent"].Value, out var percent))
            {
                ProgressChanged?.Invoke(this, percent);
            }

            var langMatch = LanguageRegex.Match(args.Data);
            if (langMatch.Success)
            {
                detectedLanguage = langMatch.Groups["lang"].Value;
            }
        };

        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is null)
            {
                return;
            }

            error.Add(args.Data);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(cancellationToken);

        var success = process.ExitCode == 0;
        var outputPath = OutputManager.GetEngineOutputPath(options.InputPath, options.OutputDirectory);

        return new EngineResult
        {
            Success = success,
            ExitCode = process.ExitCode,
            DetectedLanguage = detectedLanguage,
            OutputPath = outputPath,
            ErrorMessage = success ? null : string.Join(Environment.NewLine, error)
        };
    }

    private static string BuildArguments(EngineOptions options)
    {
        var args = new List<string>
        {
            Quote(options.InputPath),
            "--model",
            options.ModelName,
            "--output_dir",
            Quote(options.OutputDirectory),
            "--output_format",
            "srt"
        };

        if (options.PrintProgress)
        {
            args.Add("-pp");
        }

        if (!string.IsNullOrWhiteSpace(options.Language) && !string.Equals(options.Language, "auto", StringComparison.OrdinalIgnoreCase))
        {
            args.Add("--language");
            args.Add(options.Language);
        }

        if (options.EnableVocalExtraction)
        {
            args.Add("--vad_filter");
            args.Add("--mdx23");
        }

        if (!string.IsNullOrWhiteSpace(options.VadMethod))
        {
            args.Add("--vad_method");
            args.Add(options.VadMethod);
        }

        if (options.TranslateToEnglish)
        {
            args.Add("--task");
            args.Add("translate");
        }

        return string.Join(' ', args);
    }

    private static string Quote(string value)
        => value.Contains(' ') ? $"\"{value}\"" : value;
}
