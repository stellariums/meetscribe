using System.Diagnostics;
using NAudio.MediaFoundation;
using NAudio.Wave;
using RecordingDevice.Core;

namespace RecordingDevice.Audio;

public sealed class RecordingSession : IDisposable
{
    private readonly RecordingMode _mode;
    private readonly int _mp3BitRate;
    private readonly string _tempDirectory;
    private readonly IReadOnlyList<CapturePipeline> _pipelines;
    private readonly Stopwatch _elapsed = new();
    private readonly object _stateLock = new();
    private readonly object _levelLock = new();
    private Task<RecordingStopResult>? _stopTask;
    private float _playbackLevel;
    private float _microphoneLevel;
    private bool _isDisposed;

    internal RecordingSession(
        RecordingMode mode,
        string outputPath,
        int mp3BitRate,
        string tempDirectory,
        IReadOnlyList<CapturePipeline> pipelines)
    {
        _mode = mode;
        OutputPath = outputPath;
        _mp3BitRate = mp3BitRate;
        _tempDirectory = tempDirectory;
        _pipelines = pipelines;

        foreach (var pipeline in _pipelines)
        {
            pipeline.LevelChanged += OnPipelineLevelChanged;
        }
    }

    public event EventHandler<RecordingLevelChangedEventArgs>? LevelChanged;

    public string OutputPath { get; }

    public TimeSpan Elapsed => _elapsed.Elapsed;

    public bool IsPaused { get; private set; }

    internal void Start()
    {
        foreach (var pipeline in _pipelines)
        {
            pipeline.Start();
        }

        _elapsed.Start();
    }

    public void Pause()
    {
        if (IsPaused)
        {
            return;
        }

        IsPaused = true;
        _elapsed.Stop();
        foreach (var pipeline in _pipelines)
        {
            pipeline.IsPaused = true;
        }
    }

    public void Resume()
    {
        if (!IsPaused)
        {
            return;
        }

        IsPaused = false;
        foreach (var pipeline in _pipelines)
        {
            pipeline.IsPaused = false;
        }

        _elapsed.Start();
    }

    public Task<RecordingStopResult> StopAsync()
    {
        lock (_stateLock)
        {
            _stopTask ??= StopCoreAsync();
            return _stopTask;
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        foreach (var pipeline in _pipelines)
        {
            pipeline.LevelChanged -= OnPipelineLevelChanged;
            pipeline.Dispose();
        }
    }

    private async Task<RecordingStopResult> StopCoreAsync()
    {
        _elapsed.Stop();

        try
        {
            foreach (var pipeline in _pipelines)
            {
                pipeline.IsPaused = false;
            }

            await Task.WhenAll(_pipelines.Select(pipeline => pipeline.StopAsync())).ConfigureAwait(false);

            var sourceWavePath = _mode == RecordingMode.Mixed ? CreateMixedWaveFile() : _pipelines[0].TempPath;
            await Task.Run(() => EncodeMp3(sourceWavePath, OutputPath, _mp3BitRate)).ConfigureAwait(false);
            return new RecordingStopResult(OutputPath, _elapsed.Elapsed);
        }
        finally
        {
            Dispose();
            TryDeleteDirectory(_tempDirectory);
        }
    }

    private string CreateMixedWaveFile()
    {
        var playback = _pipelines.Single(pipeline => pipeline.Source == CaptureSource.Playback);
        var microphone = _pipelines.Single(pipeline => pipeline.Source == CaptureSource.Microphone);
        var mixedPath = Path.Combine(_tempDirectory, "mixed.wav");
        WaveFileMixer.MixToWaveFile(playback.TempPath, microphone.TempPath, mixedPath);
        return mixedPath;
    }

    private static void EncodeMp3(string sourceWavePath, string outputPath, int mp3BitRate)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        MediaFoundationApi.Startup();
        using var reader = new AudioFileReader(sourceWavePath);
        MediaFoundationEncoder.EncodeToMp3(reader, outputPath, mp3BitRate);
    }

    private void OnPipelineLevelChanged(object? sender, float level)
    {
        if (sender is not CapturePipeline pipeline)
        {
            return;
        }

        RecordingLevelChangedEventArgs args;
        lock (_levelLock)
        {
            if (pipeline.Source == CaptureSource.Playback)
            {
                _playbackLevel = level;
            }
            else
            {
                _microphoneLevel = level;
            }

            args = new RecordingLevelChangedEventArgs(_playbackLevel, _microphoneLevel);
        }

        LevelChanged?.Invoke(this, args);
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
