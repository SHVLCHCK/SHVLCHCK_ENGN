// 261227_code
// 261227_documentation
namespace Shvlchck.Audio;

/// <summary>The echoes that are heard at the moment, also those of sounds that are over.</summary>
internal sealed class ActiveEchoes
{
    private readonly SoundEcho?[] echoes = new SoundEcho?[SoundMixer.MostEchoes];

    /// <summary>Lets an echo be heard until it is silent.</summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="SoundMixer.MostEchoes"/> others are heard.
    /// </exception>
    public void Add(SoundEcho echo)
    {
        if (Array.IndexOf(echoes, echo) >= 0)
        {
            return;
        }

        int free = Array.IndexOf(echoes, null);

        if (free < 0)
        {
            throw new InvalidOperationException(
                $"{SoundMixer.MostEchoes} echoes are heard, and more are not possible. Make one SoundEcho for each place while the "
                    + "game loads, and use it for every sound there.");
        }

        echo.Clear();
        echoes[free] = echo;
    }

    /// <summary>Adds all echoes to the sounds.</summary>
    /// <param name="output">Left and right samples in turns.</param>
    public void AddTo(Span<float> output)
    {
        for (int index = 0; index < echoes.Length; index++)
        {
            if (echoes[index] is SoundEcho echo && !echo.AddTo(output))
            {
                echoes[index] = null;
            }
        }
    }
}
