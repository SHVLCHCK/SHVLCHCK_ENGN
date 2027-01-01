// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.SoundMaking;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A yard with a roof on posts, over which a thunderstorm comes. While a button is held, it goes away.</summary>
internal sealed class WeatherGame(GameStart start) : Game
{
    private const float SecondsToClear = 2f;

    private static readonly Vector3 Eye = new(0f, 2.2f, 9f);

    private readonly Camera camera = new() { View = CameraView.Perspective };
    private readonly Sky sky = new();
    private readonly Haze haze = new() { MostHaze = 0f };
    private readonly Light sun = new() { Direction = new Vector3(-0.5f, -1f, -0.4f) };

    private readonly Material stone = new() { Color = new Color(0.5f, 0.48f, 0.45f), Pattern = MaterialPattern.Paving, IsPatternInWorld = true };

    private Texture? white;
    private Mesh? ground;
    private Mesh? roof;
    private EffectPlayer? effects;
    private EffectWeather? storm;
    private SoundMaker? sounds;
    private OngoingSound? rain;
    private SoundRecipe? thunder;

    /// <summary>What a saved game keeps of the weather.</summary>
    public SavedWorld World => new(storm!.Weather.Wetness, storm.Weather.SnowCover);

    /// <summary>Makes the world as it was in a saved game.</summary>
    public void LoadWorld(SavedWorld saved)
    {
        storm!.Weather.Wetness = saved.Wetness;
        storm.Weather.SnowCover = saved.SnowCover;
    }

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(whitePixel);
        ground = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(60f, 1f, 60f)));
        roof = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(6f, 0.2f, 5f)));
        camera.LookFrom(Eye, new Vector3(0f, 1f, 0f));

        effects = new EffectPlayer(devices.Graphics, ParticleView.Space);
        storm = EffectWeather.Load(start.Data, "effects/thunderstorm.json");
        storm.Weather.MirrorArea = new PuddleArea(new Vector2(-30f, -30f), new Vector2(30f, 30f), Height: 0f);

        sounds = new SoundMaker(devices.Mixer);
        rain = sounds.Start(SoundRecipe.Load(start.Data, "effects/thunderstorm.json"), share: storm.Share);
        thunder = SoundRecipe.Load(start.Data, "effects/sounds/thunder-over-the-hills.json");
    }

    protected override void Update(StepTime time, InputState input)
    {
        float change = time.StepSeconds / SecondsToClear;
        storm!.Share = Math.Clamp(storm.Share + (input.IsDown("fair") ? -change : change), 0f, 1f);

        // The weather starts the lightning, so its step comes before that of the player.
        storm.Step(time.StepSeconds, Eye, effects!);
        effects!.Step(time.StepSeconds);

        // Less rain is not only softer, but has fewer drops.
        rain!.Share = storm.Share;

        foreach (EffectWish wish in storm.Wishes)
        {
            if (wish.Kind == EffectWishKind.Sound)
            {
                sounds!.Play(thunder!, wish.Volume, distance: wish.Distance);
            }
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseSky(sky);
        frame.UseHaze(haze);
        frame.UseLight(sun);

        // After the sky, the haze and the light, because it makes them darker.
        storm!.Use(frame, sky, haze, sun);

        frame.Draw(new MeshInstance(ground!, stone) { Position = new Vector3(0f, -0.5f, 0f) });
        frame.Draw(new MeshInstance(roof!, white!) { Position = new Vector3(0f, 3f, 0f), Tint = new Color(0.6f, 0.3f, 0.25f) });
        effects!.Draw(frame, frame.Blend);
    }
}

/// <summary>How wet and how white the world was.</summary>
internal readonly record struct SavedWorld(float Wetness, float SnowCover);
