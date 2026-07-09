using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using RecordingDevice.Core;

namespace RecordingDevice.Audio;

public sealed class NaudioRecorder : IDisposable
{
    private readonly MMDeviceEnumerator _deviceEnumerator = new();

    public IReadOnlyList<AudioDeviceInfo> GetPlaybackDevices()
    {
        return EnumerateDevices(DataFlow.Render);
    }

    public IReadOnlyList<AudioDeviceInfo> GetMicrophoneDevices()
    {
        return EnumerateDevices(DataFlow.Capture);
    }

    public RecordingSession Start(RecordingSettings settings)
    {
        var validation = settings.Validate();
        if (!validation.IsValid)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, validation.Errors));
        }

        Directory.CreateDirectory(settings.OutputDirectory);

        var timestamp = DateTimeOffset.Now;
        var outputPath = RecordingFileNamer.CreateRecordingPath(settings.OutputDirectory, settings.Mode, timestamp);
        var tempDirectory = Path.Combine(Path.GetTempPath(), "RecordingDevice", timestamp.ToString("yyyyMMdd_HHmmss_fff"));
        Directory.CreateDirectory(tempDirectory);

        var pipelines = new List<CapturePipeline>();
        try
        {
            if (settings.Mode is RecordingMode.SystemAudio or RecordingMode.Mixed)
            {
                var playbackDevice = FindDevice(settings.PlaybackDeviceId, DataFlow.Render);
                pipelines.Add(CapturePipeline.CreateLoopback(playbackDevice, Path.Combine(tempDirectory, "system.wav")));
            }

            if (settings.Mode is RecordingMode.Microphone or RecordingMode.Mixed)
            {
                var microphoneDevice = FindDevice(settings.MicrophoneDeviceId, DataFlow.Capture);
                pipelines.Add(CapturePipeline.CreateMicrophone(microphoneDevice, Path.Combine(tempDirectory, "microphone.wav")));
            }

            var session = new RecordingSession(settings.Mode, outputPath, settings.Mp3BitRate, tempDirectory, pipelines);
            session.Start();
            return session;
        }
        catch
        {
            foreach (var pipeline in pipelines)
            {
                pipeline.Dispose();
            }

            TryDeleteDirectory(tempDirectory);
            throw;
        }
    }

    public void Dispose()
    {
        _deviceEnumerator.Dispose();
    }

    private IReadOnlyList<AudioDeviceInfo> EnumerateDevices(DataFlow dataFlow)
    {
        var defaultDeviceId = TryGetDefaultDeviceId(dataFlow);
        var isCapture = dataFlow == DataFlow.Capture;

        return _deviceEnumerator
            .EnumerateAudioEndPoints(dataFlow, DeviceState.Active)
            .Select(device =>
            {
                var isDefault = string.Equals(device.ID, defaultDeviceId, StringComparison.Ordinal);
                return new AudioDeviceInfo(
                    device.ID,
                    device.FriendlyName,
                    isDefault,
                    isCapture && AudioDevicePreference.IsStereoMixName(device.FriendlyName));
            })
            .OrderBy(device => AudioDevicePreference.GetSortRank(device.Name, device.IsDefault, isCapture))
            .ThenBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private string? TryGetDefaultDeviceId(DataFlow dataFlow)
    {
        try
        {
            return _deviceEnumerator.GetDefaultAudioEndpoint(dataFlow, Role.Communications).ID;
        }
        catch (COMException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private MMDevice FindDevice(string? deviceId, DataFlow dataFlow)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            throw new InvalidOperationException(dataFlow == DataFlow.Render ? "请选择电脑声音设备。" : "请选择麦克风设备。");
        }

        return _deviceEnumerator
            .EnumerateAudioEndPoints(dataFlow, DeviceState.Active)
            .FirstOrDefault(device => string.Equals(device.ID, deviceId, StringComparison.Ordinal))
            ?? throw new InvalidOperationException("选择的音频设备已不可用，请刷新设备列表后重试。");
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
