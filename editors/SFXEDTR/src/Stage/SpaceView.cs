// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Moves the camera and the light of a place with depth.</summary>
internal sealed class SpaceView
{
    /// <summary>How long the light takes to go on or off.</summary>
    private const float SecondsToSwitch = 0.25f;

    private const float UsualSwingSeconds = 20f;

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly Light light = new();
    private readonly Sky sky = new();
    private float previousCameraSeconds;
    private float cameraSeconds;
    private float seconds;

    /// <summary>The camera as it was aimed last.</summary>
    public Camera Camera => camera;

    /// <summary>Whether the camera stands still, such as while somebody drags something in the picture.</summary>
    public bool IsCameraHeld { get; set; }

    /// <summary>Goes on.</summary>
    public void Step(float stepSeconds)
    {
        seconds += stepSeconds;
        previousCameraSeconds = cameraSeconds;
        cameraSeconds += IsCameraHeld ? 0f : stepSeconds;
    }

    /// <summary>Lets the camera look from where it is at a moment between the last two steps.</summary>
    /// <param name="entry">Where it is.</param>
    /// <param name="blend">How far the moment is between the steps.</param>
    /// <param name="seen">From where to where something reaches that fills the view, or null to stay where the entry says.</param>
    public void Aim(CameraEntry entry, float blend, (float Bottom, float Height)? seen = null)
    {
        entry = seen is (float bottom, float seenHeight) ? Fit(entry, bottom, seenHeight) : entry;
        float moment = float.Lerp(previousCameraSeconds, cameraSeconds, blend);
        float swing = MathF.Sin(moment * MathF.Tau / (entry.SwingSeconds ?? UsualSwingSeconds)) * (entry.SwingDegrees ?? 0f);
        float degrees = (entry.StartDegrees ?? 0f) + ((entry.TurnDegreesPerSecond ?? 0f) * moment) + swing;
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(degrees));
        Vector3 spot = new(entry.TargetX ?? 0f, 0f, entry.TargetZ ?? 0f);
        camera.LookFrom(
            spot + new Vector3(sine * entry.Distance, entry.Height, cosine * entry.Distance), spot with { Y = entry.TargetHeight });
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
    public void UseLight(Frame frame, SpaceEntry place, bool getsDark)
    {
        SunEntry sun = place.Sun;
        float share = getsDark && place.Darkness is DarknessEntry darkness ? FindLight(darkness, seconds) : 1f;
        (float height, float length) = MathF.SinCos(float.DegreesToRadians(sun.HeightDegrees));
        (float sine, float cosine) = MathF.SinCos(float.DegreesToRadians(sun.TurnDegrees));
        light.Direction = -new Vector3(sine * length, height, cosine * length);
        light.Color = sun.Color;
        light.Strength = sun.Strength * share;
        light.AmbientColor = sun.Shade;
        light.AmbientStrength = sun.ShadeStrength * share;
        light.ShadowDistance = sun.ShadowDistance;
        frame.UseLight(light);

        if (place.Sky is SkyEntry entry)
        {
            sky.TopColor = entry.Top;
            sky.HorizonColor = entry.Horizon;
            sky.GroundColor = entry.Below;
            sky.HorizonDegrees = entry.HorizonDegrees;
            frame.UseSky(sky);
        }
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
