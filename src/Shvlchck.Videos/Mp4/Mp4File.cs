// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Videos.Mp4;

/// <summary>The index of an .mp4 file: where each picture and each piece of sound is.</summary>
/// <remarks>
/// It reads what the engine's own videos use: one track with AV1 pictures and one with Opus sound, complete in one file. Everything else
/// is refused with a message.
/// </remarks>
/// <param name="Pictures">The pictures.</param>
/// <param name="Sound">The sound.</param>
internal sealed record Mp4File(Mp4Track Pictures, Mp4Track Sound)
{
    private const string PictureCoding = "av01";
    private const string SoundCoding = "Opus";

    /// <exception cref="ShvlchckException">The file is damaged, or is another kind of video.</exception>
    public static Mp4File Read(ReadOnlySpan<byte> file)
    {
        Mp4Box movie = Mp4Box.FromFile(file).Get("moov");
        Mp4Track? pictures = null;
        Mp4Track? sound = null;
        int place = 0;

        while (place < movie.Length)
        {
            Mp4Box box = movie.GetBoxAt(place, out place);

            if (box.Name != "trak")
            {
                continue;
            }

            Mp4Track? track = Mp4TrackReader.Read(box, file.Length);
            pictures ??= track?.Coding == PictureCoding ? track : null;
            sound ??= track?.Coding == SoundCoding ? track : null;
        }

        return pictures is not null && sound is not null
            ? new Mp4File(pictures, sound)
            : throw Mp4Box.CreateError("It must have pictures in AV1 and sound in Opus.");
    }
}
