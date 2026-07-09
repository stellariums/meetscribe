namespace RecordingDevice.Core;

public static class RecordingFileNamer
{
    public static string CreateRecordingPath(string outputDirectory, RecordingMode mode, DateTimeOffset timestamp)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);

        var modeName = mode switch
        {
            RecordingMode.SystemAudio => "system-audio",
            RecordingMode.Microphone => "microphone",
            RecordingMode.Mixed => "mixed",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unsupported recording mode.")
        };

        var fileName = $"{timestamp.DateTime:yyyyMMdd_HHmmss}_{modeName}.mp3";
        return Path.Combine(outputDirectory, fileName);
    }
}
