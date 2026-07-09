namespace RecordingDevice.Core;

public static class AudioDevicePreference
{
    public static int GetSortRank(string name, bool isDefault, bool isCapture)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (isDefault)
        {
            return 0;
        }

        if (!isCapture)
        {
            return 10;
        }

        if (IsLikelyMicrophoneName(name))
        {
            return 10;
        }

        if (IsStereoMixName(name))
        {
            return 30;
        }

        return 20;
    }

    public static bool IsLikelyMicrophoneName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return name.Contains("麦克风", StringComparison.CurrentCultureIgnoreCase) ||
               name.Contains("microphone", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("mic", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsStereoMixName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return name.Contains("立体声混音", StringComparison.CurrentCultureIgnoreCase) ||
               name.Contains("stereo mix", StringComparison.OrdinalIgnoreCase);
    }
}
