namespace RecordingDevice.Core;

public sealed record RecordingSettings(
    RecordingMode Mode,
    string? PlaybackDeviceId,
    string? MicrophoneDeviceId,
    string OutputDirectory,
    int Mp3BitRate)
{
    public ValidationResult Validate()
    {
        var errors = new List<string>();

        if (Mode is RecordingMode.SystemAudio or RecordingMode.Mixed &&
            string.IsNullOrWhiteSpace(PlaybackDeviceId))
        {
            errors.Add("请选择电脑声音设备。");
        }

        if (Mode is RecordingMode.Microphone or RecordingMode.Mixed &&
            string.IsNullOrWhiteSpace(MicrophoneDeviceId))
        {
            errors.Add("请选择麦克风设备。");
        }

        if (string.IsNullOrWhiteSpace(OutputDirectory))
        {
            errors.Add("请选择保存目录。");
        }

        if (Mp3BitRate < 96000 || Mp3BitRate > 320000)
        {
            errors.Add("MP3 码率必须在 96kbps 到 320kbps 之间。");
        }

        return new ValidationResult(errors.Count == 0, errors);
    }
}
