namespace RecordingDevice.Core.Tests;

public sealed class AppPathsTests
{
    [Fact]
    public void GetRecordingsDirectory_UsesRecordingsFolderBesideApplication()
    {
        var directory = AppPaths.GetRecordingsDirectory(@"E:\录音设备\dist\录音设备");

        Assert.Equal(@"E:\录音设备\dist\录音设备\Recordings", directory);
    }
}
