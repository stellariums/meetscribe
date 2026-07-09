namespace RecordingDevice.Core.Tests;

public sealed class AudioDevicePreferenceTests
{
    [Fact]
    public void GetSortRank_PrefersDefaultCaptureDeviceOverStereoMix()
    {
        var defaultMicRank = AudioDevicePreference.GetSortRank("麦克风 (Realtek(R) Audio)", isDefault: true, isCapture: true);
        var stereoMixRank = AudioDevicePreference.GetSortRank("立体声混音 (Realtek(R) Audio)", isDefault: false, isCapture: true);

        Assert.True(defaultMicRank < stereoMixRank);
    }

    [Fact]
    public void GetSortRank_PrefersLikelyMicrophoneOverStereoMixWhenNoDefaultExists()
    {
        var microphoneRank = AudioDevicePreference.GetSortRank("麦克风阵列 (Realtek(R) Audio)", isDefault: false, isCapture: true);
        var stereoMixRank = AudioDevicePreference.GetSortRank("Stereo Mix (Realtek(R) Audio)", isDefault: false, isCapture: true);

        Assert.True(microphoneRank < stereoMixRank);
    }

    [Theory]
    [InlineData("立体声混音 (Realtek(R) Audio)")]
    [InlineData("Stereo Mix (Realtek(R) Audio)")]
    public void IsStereoMixName_DetectsLoopbackLikeCaptureDevices(string name)
    {
        Assert.True(AudioDevicePreference.IsStereoMixName(name));
    }

    [Theory]
    [InlineData("麦克风 (Realtek(R) Audio)")]
    [InlineData("麦克风阵列 (Realtek(R) Audio)")]
    [InlineData("Microphone Array (Realtek(R) Audio)")]
    public void IsLikelyMicrophoneName_DetectsRealMicrophoneNames(string name)
    {
        Assert.True(AudioDevicePreference.IsLikelyMicrophoneName(name));
    }
}
