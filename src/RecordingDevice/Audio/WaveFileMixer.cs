using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace RecordingDevice.Audio;

internal static class WaveFileMixer
{
    private const int TargetSampleRate = 48000;
    private const int TargetChannels = 2;

    public static void MixToWaveFile(string playbackWavePath, string microphoneWavePath, string outputWavePath)
    {
        using var playbackReader = new AudioFileReader(playbackWavePath);
        using var microphoneReader = new AudioFileReader(microphoneWavePath);

        var playback = Normalize(playbackReader);
        var microphone = Normalize(microphoneReader);
        var mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(TargetSampleRate, TargetChannels));
        mixer.AddMixerInput(playback);
        mixer.AddMixerInput(microphone);

        WaveFileWriter.CreateWaveFile16(outputWavePath, mixer);
    }

    private static ISampleProvider Normalize(AudioFileReader reader)
    {
        ISampleProvider provider = reader;

        provider = provider.WaveFormat.Channels switch
        {
            1 => new MonoToStereoSampleProvider(provider),
            2 => provider,
            _ => throw new InvalidOperationException("混音模式暂不支持超过 2 声道的设备。")
        };

        if (provider.WaveFormat.SampleRate != TargetSampleRate)
        {
            provider = new WdlResamplingSampleProvider(provider, TargetSampleRate);
        }

        return provider;
    }
}
