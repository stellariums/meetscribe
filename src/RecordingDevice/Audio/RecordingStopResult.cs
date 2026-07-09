namespace RecordingDevice.Audio;

public sealed class RecordingStopResult
{
    public RecordingStopResult(string outputPath, TimeSpan duration)
    {
        OutputPath = outputPath;
        Duration = duration;
    }

    public string OutputPath { get; }

    public TimeSpan Duration { get; }
}
