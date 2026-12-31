// 261230_code
// 261230_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Videos.Decoders;

/// <summary>Stands for OpusDecoder, whose contents are private to libopus.</summary>
internal struct OpusDecoder;

/// <summary>The functions of libopus, which turns Opus into samples.</summary>
internal static unsafe partial class Opus
{
    /// <summary>An export links this name into the program. See build/Shvlchck.Game.targets.</summary>
    public const string LibraryName = "opus";

    [LibraryImport(LibraryName, EntryPoint = "opus_decoder_create")]
    public static partial OpusDecoder* Create(int samplesPerSecond, int channelCount, int* error);

    /// <summary>Decodes one packet.</summary>
    /// <returns>How many samples each channel got, or an error below 0.</returns>
    [LibraryImport(LibraryName, EntryPoint = "opus_decode_float")]
    public static partial int Decode(
        OpusDecoder* decoder, byte* packet, int packetLength, float* samples, int mostSamplesPerChannel, int repairsLastPacket);

    [LibraryImport(LibraryName, EntryPoint = "opus_decoder_destroy")]
    public static partial void Destroy(OpusDecoder* decoder);
}
