namespace RecordingDevice.Core.Tests;

public sealed class TemporaryFileCleanerTests
{
    [Fact]
    public void TryDeleteIfExists_DeletesExistingFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"recording-device-{Guid.NewGuid():N}.tmp");
        File.WriteAllText(path, "temporary");

        var deleted = TemporaryFileCleaner.TryDeleteIfExists(path);

        Assert.True(deleted);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void TryDeleteIfExists_ReturnsTrueForMissingFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"recording-device-{Guid.NewGuid():N}.tmp");

        var deleted = TemporaryFileCleaner.TryDeleteIfExists(path);

        Assert.True(deleted);
    }
}
