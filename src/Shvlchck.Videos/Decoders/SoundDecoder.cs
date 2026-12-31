// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Videos.Mp4;

namespace Shvlchck.Videos.Decoders;

/// <summary>Turns Opus into samples.</summary>
internal static unsafe class SoundDecoder
{
    /// <summary>The longest packet that Opus allows has 120 milliseconds.</summary>
    private const int MostSamplesPerPacket = SoundMixer.SamplesPerSecond * 120 / 1000;

    /// <summary>Ten minutes. A damaged file could ask for so much that the memory is full.</summary>
    private const int MostSamples = SoundMixer.SamplesPerSecond * 600;

    /// <summary>Decodes a whole track at once. A few seconds of sound need little time and memory, and then it can never be late.</summary>
    /// <param name="file">The whole file.</param>
    /// <param name="track">Its track with sound.</param>
    /// <returns>Left and right samples in turns, as the mixer wants them.</returns>
    /// <exception cref="ShvlchckException">The sound is damaged, or not stereo at 48 kHz.</exception>
    public static float[] Decode(ReadOnlySpan<byte> file, Mp4Track track)
    {
        if (track.ChannelCount != SoundMixer.ChannelCount || track.UnitsPerSecond != SoundMixer.SamplesPerSecond)
        {
            throw Mp4Box.CreateError($"Its sound must have two channels and {SoundMixer.SamplesPerSecond} samples per second.");
        }

        if (track.Length > MostSamples)
        {
            throw Mp4Box.CreateError("Its sound is too long.");
        }

        float[] samples = new float[((int)track.Length + MostSamplesPerPacket) * SoundMixer.ChannelCount];
        int length = 0;
        int error;
        OpusDecoder* decoder = Opus.Create(SoundMixer.SamplesPerSecond, SoundMixer.ChannelCount, &error);

        if (decoder == null)
        {
            throw Mp4Box.CreateError($"The decoder for its sound could not start (libopus says {error}).");
        }

        try
        {
            foreach (Mp4Sample packet in track.Samples)
            {
                length += DecodePacket(decoder, file.Slice(packet.Offset, packet.Length), samples.AsSpan(length));
            }
        }
        finally
        {
            Opus.Destroy(decoder);
        }

        int start = (int)Math.Min(track.FirstShown * SoundMixer.ChannelCount, length);

        // The end is not always the end of a packet, so the last one can have samples that nobody should hear.
        int end = (int)Math.Clamp(track.Length * SoundMixer.ChannelCount, start, length);
        return samples[start..end];
    }

    private static int DecodePacket(OpusDecoder* decoder, ReadOnlySpan<byte> packet, Span<float> output)
    {
        fixed (byte* bytes = packet)
        fixed (float* samples = output)
        {
            int room = Math.Min(output.Length / SoundMixer.ChannelCount, MostSamplesPerPacket);
            int count = Opus.Decode(decoder, bytes, packet.Length, samples, room, repairsLastPacket: 0);
            return count >= 0
                ? count * SoundMixer.ChannelCount
                : throw Mp4Box.CreateError($"Its sound is damaged (libopus says {count}).");
        }
    }
}
