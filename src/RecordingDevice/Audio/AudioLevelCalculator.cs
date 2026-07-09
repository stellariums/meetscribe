using NAudio.Wave;

namespace RecordingDevice.Audio;

internal static class AudioLevelCalculator
{
    public static float CalculatePeak(byte[] buffer, int bytesRecorded, WaveFormat waveFormat)
    {
        if (bytesRecorded <= 0)
        {
            return 0f;
        }

        if (waveFormat.Encoding == WaveFormatEncoding.IeeeFloat && waveFormat.BitsPerSample == 32)
        {
            return CalculateFloatPeak(buffer, bytesRecorded);
        }

        return waveFormat.BitsPerSample switch
        {
            16 => CalculatePcm16Peak(buffer, bytesRecorded),
            24 => CalculatePcm24Peak(buffer, bytesRecorded),
            32 => CalculatePcm32Peak(buffer, bytesRecorded),
            _ => 0f
        };
    }

    private static float CalculateFloatPeak(byte[] buffer, int bytesRecorded)
    {
        var peak = 0f;
        for (var index = 0; index + 3 < bytesRecorded; index += 4)
        {
            peak = Math.Max(peak, Math.Abs(BitConverter.ToSingle(buffer, index)));
        }

        return Math.Clamp(peak, 0f, 1f);
    }

    private static float CalculatePcm16Peak(byte[] buffer, int bytesRecorded)
    {
        var peak = 0f;
        for (var index = 0; index + 1 < bytesRecorded; index += 2)
        {
            peak = Math.Max(peak, Math.Abs(BitConverter.ToInt16(buffer, index) / 32768f));
        }

        return Math.Clamp(peak, 0f, 1f);
    }

    private static float CalculatePcm24Peak(byte[] buffer, int bytesRecorded)
    {
        var peak = 0f;
        for (var index = 0; index + 2 < bytesRecorded; index += 3)
        {
            var sample = buffer[index] | (buffer[index + 1] << 8) | (buffer[index + 2] << 16);
            if ((sample & 0x800000) != 0)
            {
                sample |= unchecked((int)0xFF000000);
            }

            peak = Math.Max(peak, Math.Abs(sample / 8388608f));
        }

        return Math.Clamp(peak, 0f, 1f);
    }

    private static float CalculatePcm32Peak(byte[] buffer, int bytesRecorded)
    {
        var peak = 0f;
        for (var index = 0; index + 3 < bytesRecorded; index += 4)
        {
            peak = Math.Max(peak, Math.Abs(BitConverter.ToInt32(buffer, index) / (float)int.MaxValue));
        }

        return Math.Clamp(peak, 0f, 1f);
    }
}
