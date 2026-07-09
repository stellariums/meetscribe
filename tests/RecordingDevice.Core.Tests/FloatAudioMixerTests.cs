namespace RecordingDevice.Core.Tests;

public sealed class FloatAudioMixerTests
{
    [Fact]
    public void Mix_AddsMatchingSamplesAndClamps()
    {
        var left = new[] { 0.25f, 0.90f, -0.80f };
        var right = new[] { 0.25f, 0.40f, -0.50f };

        var mixed = FloatAudioMixer.Mix(left, right, sampleCount: 3);

        Assert.Equal(new[] { 0.50f, 1.00f, -1.00f }, mixed);
    }

    [Fact]
    public void Mix_TreatsMissingSamplesAsSilence()
    {
        var left = new[] { 0.10f, 0.20f, 0.30f };
        var right = new[] { 0.40f };

        var mixed = FloatAudioMixer.Mix(left, right, sampleCount: 4);

        Assert.Equal(new[] { 0.50f, 0.20f, 0.30f, 0.00f }, mixed);
    }
}
