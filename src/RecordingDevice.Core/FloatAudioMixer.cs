namespace RecordingDevice.Core;

public static class FloatAudioMixer
{
    public static float[] Mix(IReadOnlyList<float> left, IReadOnlyList<float> right, int sampleCount)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (sampleCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleCount), sampleCount, "Sample count cannot be negative.");
        }

        var mixed = new float[sampleCount];
        for (var i = 0; i < sampleCount; i++)
        {
            var leftSample = i < left.Count ? left[i] : 0f;
            var rightSample = i < right.Count ? right[i] : 0f;
            mixed[i] = Math.Clamp(leftSample + rightSample, -1f, 1f);
        }

        return mixed;
    }
}
