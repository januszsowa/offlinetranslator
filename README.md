# OfflineTranscriptor

OfflineTranscriptor is a portable, offline-first Windows desktop app that wraps the Purfview Faster-Whisper-XXL executable for transcription and translation workflows.

## Features

- Drag & drop files or folders (recursive scan supported).
- Sequential queue processing.
- Produces `basename.srt` (original language) and `basename.en.srt` (English translation when needed).
- Exposes Purfview enhancement toggles (vocal extraction, VAD method) and offline-only model checks.

## Expected runtime layout

```
OfflineTranscriptorPortable\
  OfflineTranscriptor.exe
  faster-whisper-xxl.exe
  _models\
    faster-whisper-medium\
  settings.json
  logs\
```

The app does **not** download models. If a model folder is missing under `_models`, the app will show an offline-only error.

## Build (Windows)

```
# From the repo root
# Requires .NET 8 SDK

dotnet publish src/OfflineTranscriptor.App/OfflineTranscriptor.App.csproj -c Release -r win-x64 \
  /p:PublishSingleFile=true /p:SelfContained=true /p:IncludeNativeLibrariesForSelfExtract=true
```

## Packaging

See `build/package.ps1` for a reference packaging script.
