using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace RecordingDevice.Audio;

internal enum CaptureSource
{
    Playback,
    Microphone
}

internal sealed class CapturePipeline : IDisposable
{
    private readonly IWaveIn _capture;
    private readonly WaveFileWriter _writer;
    private readonly object _writerLock = new();
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _hasAudio;
    private bool _isDisposed;

    private CapturePipeline(CaptureSource source, IWaveIn capture, string tempPath)
    {
        Source = source;
        TempPath = tempPath;
        WaveFormat = capture.WaveFormat;
        _capture = capture;
        _writer = new WaveFileWriter(tempPath, WaveFormat);
        _capture.DataAvailable += OnDataAvailable;
        _capture.RecordingStopped += OnRecordingStopped;
    }

    public event EventHandler<float>? LevelChanged;

    public CaptureSource Source { get; }

    public string TempPath { get; }

    public WaveFormat WaveFormat { get; }

    public bool IsPaused { get; set; }

    public static CapturePipeline CreateLoopback(MMDevice playbackDevice, string tempPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(tempPath)!);
        return new CapturePipeline(CaptureSource.Playback, new WasapiLoopbackCapture(playbackDevice), tempPath);
    }

    public static CapturePipeline CreateMicrophone(MMDevice microphoneDevice, string tempPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(tempPath)!);
        return new CapturePipeline(CaptureSource.Microphone, new WasapiCapture(microphoneDevice), tempPath);
    }

    public void Start()
    {
        _capture.StartRecording();
    }

    public async Task StopAsync()
    {
        _capture.StopRecording();
        await _stopped.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        Dispose();
        EnsureWaveContainsAudio();
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _capture.DataAvailable -= OnDataAvailable;
        _capture.RecordingStopped -= OnRecordingStopped;

        lock (_writerLock)
        {
            _writer.Dispose();
        }

        _capture.Dispose();
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded <= 0)
        {
            return;
        }

        LevelChanged?.Invoke(this, AudioLevelCalculator.CalculatePeak(e.Buffer, e.BytesRecorded, WaveFormat));

        if (IsPaused)
        {
            return;
        }

        lock (_writerLock)
        {
            _writer.Write(e.Buffer, 0, e.BytesRecorded);
            _hasAudio = true;
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception is null)
        {
            _stopped.TrySetResult();
        }
        else
        {
            _stopped.TrySetException(e.Exception);
        }
    }

    private void EnsureWaveContainsAudio()
    {
        var hasData = _hasAudio && File.Exists(TempPath) && new FileInfo(TempPath).Length > 44;
        if (hasData)
        {
            return;
        }

        using var writer = new WaveFileWriter(TempPath, WaveFormat);
        var byteCount = Math.Max(WaveFormat.AverageBytesPerSecond / 2, WaveFormat.BlockAlign);
        byteCount -= byteCount % WaveFormat.BlockAlign;
        if (byteCount <= 0)
        {
            byteCount = WaveFormat.BlockAlign;
        }

        writer.Write(new byte[byteCount], 0, byteCount);
    }
}
