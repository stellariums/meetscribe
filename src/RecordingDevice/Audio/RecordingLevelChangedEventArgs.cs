namespace RecordingDevice.Audio;

public sealed class RecordingLevelChangedEventArgs : EventArgs
{
    public RecordingLevelChangedEventArgs(float playbackLevel, float microphoneLevel)
    {
        PlaybackLevel = Math.Clamp(playbackLevel, 0f, 1f);
        MicrophoneLevel = Math.Clamp(microphoneLevel, 0f, 1f);
    }

    public float PlaybackLevel { get; }

    public float MicrophoneLevel { get; }
}
