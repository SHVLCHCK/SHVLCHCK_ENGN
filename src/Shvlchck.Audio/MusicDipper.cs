// 261227_code
// 261227_documentation
namespace Shvlchck.Audio;

/// <summary>Makes the music quieter while a voice speaks, and lets it come back softly.</summary>
internal struct MusicDipper()
{
    /// <summary>What the volume of the music is multiplied with. It is exactly 1 while nobody speaks.</summary>
    private float share = 1f;

    /// <summary>The dip of the last voice, which also says how the music comes back.</summary>
    private MusicDip? lastDip;

    private int heldSamples;

    /// <summary>Works out the volume of the music for the next samples.</summary>
    /// <param name="volumes">Gets a volume for each pair of samples.</param>
    /// <param name="musicVolume">The volume that the player chose.</param>
    /// <param name="dip">The dip of the voice that speaks now, or null while nobody does.</param>
    public void Fill(Span<float> volumes, float musicVolume, MusicDip? dip)
    {
        if (dip is not null)
        {
            lastDip = dip;
            heldSamples = CountSamples(dip.SecondsHeld);
        }

        foreach (ref float volume in volumes)
        {
            MoveOn(isSpeaking: dip is not null);
            volume = musicVolume * share;
        }
    }

    private void MoveOn(bool isSpeaking)
    {
        if (lastDip is null)
        {
            return;
        }

        if (isSpeaking)
        {
            MoveShare(lastDip.Volume, lastDip.SecondsDown);
        }
        else if (heldSamples > 0)
        {
            heldSamples--;
            MoveShare(lastDip.Volume, lastDip.SecondsDown);
        }
        else
        {
            MoveShare(1f, lastDip.SecondsUp);

            if (share == 1f)
            {
                lastDip = null;
            }
        }
    }

    private void MoveShare(float wanted, float seconds)
    {
        float wholeWay = 1f - lastDip!.Volume;
        float largestChange = wholeWay / Math.Max(1, CountSamples(seconds));

        // At the end it must be exactly 1, because music at full volume is not changed at all.
        share = MathF.Abs(wanted - share) <= largestChange || wholeWay == 0f
            ? wanted
            : share + MathF.CopySign(largestChange, wanted - share);
    }

    private static int CountSamples(float seconds)
    {
        return (int)(seconds * SoundMixer.SamplesPerSecond);
    }
}
