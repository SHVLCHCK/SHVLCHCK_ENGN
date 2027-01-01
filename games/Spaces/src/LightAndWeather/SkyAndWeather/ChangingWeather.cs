// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.LightAndWeather.SkyAndWeather;

/// <summary>Lets one weather go away before the next one comes up. The world stays as wet and as white as it was.</summary>
internal sealed class ChangingWeather
{
    private readonly EffectWeather?[] weathers;
    private readonly float secondsToChange;

    /// <summary>The weather that is seen now. On a clear day it is the last one, with nothing left of it, so that the world dries.</summary>
    private EffectWeather current;

    public ChangingWeather(GameData data, SkyFile file)
    {
        weathers = [.. file.Weathers.Select(choice => choice.File is string name ? EffectWeather.Load(data, name) : null)];
        secondsToChange = file.SecondsToChange;
        current = weathers.FirstOrDefault(weather => weather is not null)
            ?? throw DataMistake.In(SkyFile.FileName, "At least one of 'weathers' needs a file.");

        foreach (EffectWeather? weather in weathers)
        {
            weather?.Share = 0f;
        }
    }

    /// <summary>The number of the weather that the player has chosen.</summary>
    public int Chosen { get; private set; }

    /// <summary>How much there is of the weather that is seen now, from 0 to 1.</summary>
    public float Share => current.Share;

    public float Wetness => current.Weather.Wetness;

    public float SnowCover => current.Weather.SnowCover;

    public Wind? Wind => current.Wind?.Wind;

    public void ChooseNext()
    {
        Chosen = (Chosen + 1) % weathers.Length;
    }

    public void Step(float seconds, Vector3 viewer)
    {
        EffectWeather? wanted = weathers[Chosen];

        if (wanted is not null && wanted != current && current.Share <= 0f)
        {
            wanted.ContinueFrom(current);
            wanted.Share = 0f;
            current = wanted;
        }

        float change = seconds / secondsToChange;
        current.Share = Math.Clamp(current.Share + (wanted == current ? change : -change), 0f, 1f);
        current.Step(seconds, viewer);
    }

    /// <summary>Changes the sky, the haze and the light of a picture, and lets it fall. Call it after the sky was used.</summary>
    public void Use(Frame frame, EffectSky sky)
    {
        current.Use(frame, sky.Sky, sky.Haze, sky.Light);
    }
}
