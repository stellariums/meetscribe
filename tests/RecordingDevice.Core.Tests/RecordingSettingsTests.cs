namespace RecordingDevice.Core.Tests;

public sealed class RecordingSettingsTests
{
    [Fact]
    public void Validate_AllowsSystemAudioWithPlaybackDeviceOnly()
    {
        var settings = new RecordingSettings(
            RecordingMode.SystemAudio,
            PlaybackDeviceId: "playback-1",
            MicrophoneDeviceId: null,
            OutputDirectory: @"E:\录音设备\Recordings",
            Mp3BitRate: 128000);

        var result = settings.Validate();

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_RequiresMicrophoneForMixedMode()
    {
        var settings = new RecordingSettings(
            RecordingMode.Mixed,
            PlaybackDeviceId: "playback-1",
            MicrophoneDeviceId: "",
            OutputDirectory: @"E:\录音设备\Recordings",
            Mp3BitRate: 128000);

        var result = settings.Validate();

        Assert.False(result.IsValid);
        Assert.Contains("请选择麦克风设备。", result.Errors);
    }

    [Fact]
    public void Validate_RequiresOutputDirectoryAndSupportedBitRate()
    {
        var settings = new RecordingSettings(
            RecordingMode.Microphone,
            PlaybackDeviceId: null,
            MicrophoneDeviceId: "mic-1",
            OutputDirectory: " ",
            Mp3BitRate: 64000);

        var result = settings.Validate();

        Assert.False(result.IsValid);
        Assert.Contains("请选择保存目录。", result.Errors);
        Assert.Contains("MP3 码率必须在 96kbps 到 320kbps 之间。", result.Errors);
    }
}
