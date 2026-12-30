// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The weather over a place while somebody looks at it. The world stays as it is while they drag a slider, and no drop jumps.</summary>
internal sealed class WeatherScene
{
    /// <summary>Lightning strikes only where the camera looks, so that nobody waits for it in vain.</summary>
    private const float SpreadOfLightning = 24f;

    private EffectFile file;
    private EffectWeather weather;

    /// <summary>The wind that carries what falls. It stays the same while somebody drags a slider.</summary>
    private Wind? wind;

    /// <param name="shown">An effect with a weather, with its controls used.</param>
    public WeatherScene(EffectFile shown)
    {
        file = shown;
        weather = new EffectWeather(shown);
        wind = weather.Wind?.Wind;
    }

    public Weather Weather => weather.Weather;

    /// <summary>The flat ground of the place whose puddles mirror the world itself, or null.</summary>
    public PuddleArea? MirrorArea { get; set; }

    /// <summary>The wind that the effect brings, or null.</summary>
    public Wind? Wind => wind;

    /// <summary>The sound of thunder, in the steps in which one hears it.</summary>
    public ReadOnlySpan<EffectWish> Wishes => weather.Wishes;

    /// <summary>How bright lightning lights the world now.</summary>
    public float FlashStrength => weather.FlashStrength;

    /// <summary>Uses changed numbers at once, also for how wet and how white the world is.</summary>
    public void Change(EffectFile shown)
    {
        EffectWeather changed = new(shown);
        changed.ContinueFrom(weather);
        file = shown;
        weather = changed;
        weather.Settle();

        if (wind is not null && changed.Wind?.Wind is Wind newWind)
        {
            wind.Speed = newWind.Speed;
            wind.Degrees = newWind.Degrees;
            wind.Gusts = newWind.Gusts;
            wind.GustSize = newWind.GustSize;
            weather.Weather.Wind = wind;
        }
    }

    /// <summary>Begins again over a dry and green world.</summary>
    public void Restart()
    {
        weather = new EffectWeather(file);
        wind = weather.Wind?.Wind;
    }

    /// <summary>Makes the world as wet and as white as this weather can make it.</summary>
    public void Settle()
    {
        weather.Settle();
    }

    /// <summary>Lets a wind of the place carry what falls, in place of the one that the effect brings.</summary>
    public void BlowWith(Wind windOfPlace)
    {
        weather.Weather.Wind = windOfPlace;
    }

    /// <summary>Lets time go by. Do this before the player's step, which then shows the lightning at once.</summary>
    /// <param name="seconds">The length of the step.</param>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="target">What it looks at.</param>
    /// <param name="player">What plays the lightning.</param>
    /// <param name="isCalm">Whether effects are calm.</param>
    public void Step(float seconds, Vector3 eye, Vector3 target, EffectPlayer player, bool isCalm)
    {
        // A new weather after a slider steps a wind of its own, which nobody uses.
        if (wind is not null && wind != weather.Wind?.Wind)
        {
            wind.Step(seconds);
        }

        Vector3 way = target - eye;
        weather.LightningDegrees = float.RadiansToDegrees(MathF.Atan2(-way.Z, way.X));
        weather.LightningSpread = SpreadOfLightning;
        weather.IsCalm = isCalm;
        weather.Step(seconds, eye, player);
    }

    /// <summary>Uses the weather, and lets it change the sky, the haze and the light that the picture has already.</summary>
    public void Use(Frame frame, Sky sky, Haze haze, Light light)
    {
        weather.Weather.MirrorArea = MirrorArea;
        weather.Use(frame, sky, haze, light);
    }
}
