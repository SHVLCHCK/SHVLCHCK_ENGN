// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Moves the camera and the light of a place with depth.</summary>
internal sealed class SpaceView
{
    /// <summary>How long the light takes to go on or off.</summary>
    private const float SecondsToSwitch = 0.25f;

    private const float UsualSwingSeconds = 20f;
    private const float UsualLowSeconds = 40f;

    /// <summary>How far somebody can raise the camera, in degrees around the spot at which it looks.</summary>
    private const float MostRaisedDegrees = 80f;

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly Light light = new();
    private readonly Sky sky = new();
    private readonly Haze clearAir = new() { MostHaze = 0f };
    private float previousCameraSeconds;
    private float cameraSeconds;
    private float seconds;
    private float ownTurn;
    private float ownRaise;

    /// <summary>The camera as it was aimed last.</summary>
    public Camera Camera => camera;

    /// <summary>Where the camera was when it was aimed last.</summary>
    public Vector3 Eye { get; private set; }

    /// <summary>The light, the sky and the haze that <see cref="UseLight"/> gave to a picture. A weather changes them.</summary>
    public Light Light => light;

    public Sky Sky => sky;

    public Haze Haze => clearAir;

    /// <summary>Whether the camera stands still, such as while somebody drags something in the picture.</summary>
    public bool IsCameraHeld { get; set; }

    /// <summary>Goes on.</summary>
    public void Step(float stepSeconds)
    {
        seconds += stepSeconds;
        previousCameraSeconds = cameraSeconds;
        cameraSeconds += IsCameraHeld ? 0f : stepSeconds;
    }

    /// <summary>Turns the camera around its spot, and raises or lowers it, on top of how it moves by itself.</summary>
    /// <param name="turn">How many degrees farther around.</param>
    /// <param name="raise">How many degrees higher.</param>
    public void Turn(float turn, float raise)
    {
        ownTurn = (ownTurn + turn) % 360f;
        ownRaise = Math.Clamp(ownRaise + raise, -MostRaisedDegrees, MostRaisedDegrees);
    }

    /// <summary>Forgets how somebody turned the camera.</summary>
    public void PutBack()
    {
        ownTurn = 0f;
        ownRaise = 0f;
    }

    /// <summary>Lets the camera look from where it is at a moment between the last two steps.</summary>
    /// <param name="entry">Where it is.</param>
    /// <param name="blend">How far the moment is between the steps.</param>
    /// <param name="seen">From where to where something reaches that fills the view, or null to stay where the entry says.</param>
    public void Aim(CameraEntry entry, float blend, (float Bottom, float Height)? seen = null)
    {
        entry = seen is (float bottom, float seenHeight) ? Fit(entry, bottom, seenHeight) : entry;
        float moment = float.Lerp(previousCameraSeconds, cameraSeconds, blend);
        entry = Lower(entry, moment);
        entry = ownRaise == 0f ? entry : Raise(entry, ownRaise);
        float swing = MathF.Sin(moment * MathF.Tau / (entry.SwingSeconds ?? UsualSwingSeconds)) * (entry.SwingDegrees ?? 0f);
        float degrees = (entry.StartDegrees ?? 0f) + ((entry.TurnDegreesPerSecond ?? 0f) * moment) + swing + ownTurn;
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degrees));
        Vector3 spot = new(entry.TargetX ?? 0f, 0f, entry.TargetZ ?? 0f);
        Eye = spot + new Vector3(sine * entry.Distance, entry.Height, cosine * entry.Distance);
        camera.LookFrom(Eye, spot with { Y = entry.TargetHeight });
    }

    /// <summary>Finds how low the camera is at a moment, when it goes down and up again.</summary>
    internal static CameraEntry Lower(CameraEntry entry, float moment)
    {
        if (entry.LowHeight is not float low)
        {
            return entry;
        }

        float share = (1f - MathF.Cos(moment * MathF.Tau / (entry.LowSeconds ?? UsualLowSeconds))) / 2f;
        return entry with
        {
            Height = float.Lerp(entry.Height, low, share),
            Distance = float.Lerp(entry.Distance, entry.LowDistance ?? entry.Distance, share),
        };
    }

    /// <summary>Goes up or down around the spot. The camera never goes to the ground or straight above the spot.</summary>
    internal static CameraEntry Raise(CameraEntry entry, float degrees)
    {
        float above = entry.Height - entry.TargetHeight;
        float distance = MathF.Sqrt((entry.Distance * entry.Distance) + (above * above));
        float lowest = MathF.Asin(Math.Clamp(((entry.LowHeight ?? entry.Height) - entry.TargetHeight) / distance, -1f, 1f));
        float highest = float.DegreesToRadians(MostRaisedDegrees);
        float angle = Math.Clamp(MathF.Atan2(above, entry.Distance) + float.DegreesToRadians(degrees), MathF.Min(lowest, highest), highest);
        (float sine, float cosine) = MathF.SinCos(angle);
        return entry with { Height = entry.TargetHeight + (sine * distance), Distance = cosine * distance };
    }

    /// <summary>Goes so near or far that something fills most of the view.</summary>
    internal static CameraEntry Fit(CameraEntry entry, float bottom, float height)
    {
        const float SeenForDistance = 0.62f;
        const float Nearest = 1.6f;
        float distance = MathF.Max(height / SeenForDistance, Nearest);
        float nearer = MathF.Min(distance / entry.Distance, 1f);

        return entry with
        {
            Distance = distance,
            Height = bottom + (entry.Height * nearer),
            TargetHeight = bottom + (height * 0.46f),
        };
    }

    /// <summary>Uses the light and the sky of a place itself.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="place">The place.</param>
    /// <param name="getsDark">Whether its light goes on and off, for eyes that get used to it.</param>
    public void UseLight(Frame frame, SpaceEntry place, bool getsDark, bool hasWeather = false, bool isEvening = false)
    {
        frame.UseLight(FindLight(place, getsDark, hasWeather, isEvening));
        SkyEntry? ofWeather = isEvening ? place.EveningSky : place.WeatherSky;

        if ((hasWeather ? ofWeather ?? place.Sky : place.Sky) is SkyEntry entry)
        {
            sky.TopColor = entry.Top;
            sky.HorizonColor = entry.Horizon;
            sky.GroundColor = entry.Below;
            sky.HorizonDegrees = entry.HorizonDegrees;
            frame.UseSky(sky);
        }
    }

    /// <summary>Gives the light of a place itself, without using it.</summary>
    /// <param name="place">The place.</param>
    /// <param name="getsDark">Whether its light goes on and off, for eyes that get used to it.</param>
    public Light FindLight(SpaceEntry place, bool getsDark, bool hasWeather = false, bool isEvening = false)
    {
        SunEntry? ofWeather = isEvening ? place.EveningSun : place.WeatherSun;
        SunEntry sun = hasWeather ? ofWeather ?? place.Sun : place.Sun;
        float share = getsDark && place.Darkness is DarknessEntry darkness ? FindLight(darkness, seconds) : 1f;
        (float height, float length) = MathF.SinCos(float.DegreesToRadians(sun.HeightDegrees));
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(sun.TurnDegrees));
        light.Direction = -new Vector3(sine * length, height, cosine * length);
        light.Color = sun.Color;
        light.Strength = sun.Strength * share;
        light.AmbientColor = sun.Shade;
        light.AmbientStrength = sun.ShadeStrength * share;
        light.ShadowDistance = sun.ShadowDistance;
        return light;
    }

    /// <summary>Gives by how much the light of a place is multiplied at a moment.</summary>
    internal static float FindLight(DarknessEntry darkness, float moment)
    {
        float phase = moment % (darkness.BrightSeconds + darkness.DarkSeconds);
        bool isBright = phase < darkness.BrightSeconds;
        float sinceSwitch = isBright ? phase : phase - darkness.BrightSeconds;
        float share = Math.Clamp(sinceSwitch / SecondsToSwitch, 0f, 1f);
        return isBright
            ? float.Lerp(darkness.DarkLight, darkness.BrightLight, share)
            : float.Lerp(darkness.BrightLight, darkness.DarkLight, share);
    }
}
