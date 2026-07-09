namespace RecordingDevice.Audio;

public sealed class AudioDeviceInfo
{
    public AudioDeviceInfo(string id, string name, bool isDefault, bool isStereoMixCapture)
    {
        Id = id;
        Name = name;
        IsDefault = isDefault;
        IsStereoMixCapture = isStereoMixCapture;
    }

    public string Id { get; }

    public string Name { get; }

    public bool IsDefault { get; }

    public bool IsStereoMixCapture { get; }

    public string DisplayName
    {
        get
        {
            if (IsDefault)
            {
                return $"{Name}（默认）";
            }

            if (IsStereoMixCapture)
            {
                return $"{Name}（电脑混音输入，不是你的麦克风）";
            }

            return Name;
        }
    }

    public override string ToString()
    {
        return DisplayName;
    }
}
