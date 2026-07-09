namespace RecordingDevice.Core.Tests;

public sealed class RecordingFileNamerTests
{
    [Fact]
    public void CreateRecordingPath_UsesTimestampModeAndMp3Extension()
    {
        var timestamp = new DateTimeOffset(2026, 5, 27, 14, 5, 6, TimeSpan.FromHours(8));

        var path = RecordingFileNamer.CreateRecordingPath(@"E:\录音设备\dist\录音设备\Recordings", RecordingMode.SystemAudio, timestamp);

        Assert.Equal(@"E:\录音设备\dist\录音设备\Recordings\20260527_140506_system-audio.mp3", path);
    }

    [Theory]
    [InlineData(RecordingMode.Microphone, "microphone")]
    [InlineData(RecordingMode.Mixed, "mixed")]
    public void CreateRecordingPath_UsesStableModeNames(RecordingMode mode, string expectedName)
    {
        var timestamp = new DateTimeOffset(2026, 5, 27, 14, 5, 6, TimeSpan.Zero);

        var path = RecordingFileNamer.CreateRecordingPath(@"D:\out", mode, timestamp);

        Assert.EndsWith($@"20260527_140506_{expectedName}.mp3", path);
    }
}
