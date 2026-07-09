namespace RecordingDevice.Core;

public static class AppPaths
{
    public static string GetRecordingsDirectory(string applicationDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationDirectory);
        return Path.Combine(applicationDirectory, "Recordings");
    }
}
