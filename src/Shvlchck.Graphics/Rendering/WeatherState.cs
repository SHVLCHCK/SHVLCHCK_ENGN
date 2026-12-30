// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>What a <see cref="Weather"/> remembers from one step to the next. Ways are counted in double, so that they are still exact after days.</summary>
internal record struct WeatherState
{
    public float Wetness;

    /// <summary>How much snow lies there.</summary>
    public float Cover;

    /// <summary>How far a usual drop has fallen since the start.</summary>
    public double Fallen;

    /// <summary>How far the wind has carried it.</summary>
    public double CarriedX;
    public double CarriedZ;
    public double Seconds;

    public static WeatherState Mix(in WeatherState before, in WeatherState after, float share)
    {
        return new WeatherState
        {
            Wetness = float.Lerp(before.Wetness, after.Wetness, share),
            Cover = float.Lerp(before.Cover, after.Cover, share),
            Fallen = double.Lerp(before.Fallen, after.Fallen, share),
            CarriedX = double.Lerp(before.CarriedX, after.CarriedX, share),
            CarriedZ = double.Lerp(before.CarriedZ, after.CarriedZ, share),
            Seconds = double.Lerp(before.Seconds, after.Seconds, share),
        };
    }
}
