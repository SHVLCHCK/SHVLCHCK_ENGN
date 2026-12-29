// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A flat level with a pond, rain, a puddle of slime and a hero of jelly, who jumps into the water.</summary>
internal sealed class SplashGame(GameStart start) : Game
{
    private const float Gravity = 25f;
    private const float JumpSpeed = 9f;
    private const float RunSpeed = 4f;
    private const int WaterLayer = 5;

    /// <summary>What rain can land on: a bank, whose right end is the shore, and a thin ledge above it.</summary>
    private static readonly Ledge[] Ledges = [new Ledge(-12f, -4f, 0f), new Ledge(-11f, -9f, 2.5f) { Thickness = 0.3f }];

    private readonly Camera camera = new() { Target = new Vector3(0f, 1f, 0f), ViewHeight = 9f };
    private readonly WorldEffects world = new();

    private SpriteSheet? white;
    private EffectPlayer? effects;
    private EffectSideWater? water;
    private EffectFlatWeather? rain;
    private EffectSlime? slime;
    private EffectJelly? jelly;
    private Vector2 speed;

    public Vector2 Hero { get; private set; } = new(-5f, 0f);

    public WaterLine Pond { get; private set; } = null!;

    public JellyWobble Wobble => jelly!.Wobble;

    protected override void Load(GameDevices devices)
    {
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(whitePixel), pixelsPerUnit: 1f);
        effects = new EffectPlayer(devices.Graphics, ParticleView.Flat);

        ArtStyle style = ArtStyle.PixelArt with { PixelsPerUnit = 32f };
        water = EffectSideWater.Read(start.Data, "effects/calm-pond-2d.json", style);
        Pond = water.AddLine(left: -4f, right: 6f, height: -0.5f);

        rain = EffectFlatWeather.Read(start.Data, "effects/downpour-2d.json", style);
        rain.Falling.SetLedges(Ledges);
        rain.Falling.AddWater(Pond);

        slime = EffectSlime.Read(start.Data, "effects/green-slime-2d.json", style);
        slime.Place = new Vector2(-9f, 0f);
        jelly = EffectJelly.Read(start.Data, "effects/wobbling-jelly-2d.json", style);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("jump") && Hero.Y == 0f)
        {
            speed = new Vector2(RunSpeed, JumpSpeed);
            jelly!.Wobble.Jump(JumpSpeed);
        }

        MoveHero(time.StepSeconds);
        slime!.Push(Hero, reach: 1f, pushSpeed: 2f);

        // The weather starts the lightning, so its step comes before that of the player.
        rain!.Step(time.StepSeconds, new Vector2(0f, 1f), new Vector2(16f, 9f), effects!);
        effects!.Step(time.StepSeconds);
        water!.Step(time.StepSeconds);
        slime.Step(time.StepSeconds);
        jelly!.Step(time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        world.LightColor = rain!.FindLight(Color.White);
        frame.UseEffects(world);
        DrawBox(frame, new Vector2(-8f, -2f), new Vector2(8f, 4f), new Color(0.4f, 0.28f, 0.2f));
        slime!.Draw(frame);
        jelly!.Draw(frame, CreateBox(Hero + new Vector2(0f, 0.5f), Vector2.One, Color.White));

        // Whatever is on a lower layer is mirrored in the water, and colored below its surface.
        water!.Draw(frame, WaterLayer, bottom: -4f);
        rain.Draw(frame);
        effects!.Draw(frame, WaterLayer);
    }

    private void MoveHero(float seconds)
    {
        if (speed == Vector2.Zero)
        {
            return;
        }

        bool wasAbove = Hero.Y > Pond.FindHeight(Hero.X);
        speed.Y -= Gravity * seconds;
        Hero += speed * seconds;

        if (wasAbove && Hero.Y <= Pond.FindHeight(Hero.X))
        {
            // The faster the fall, the higher the splash and the waves.
            Pond.Splash(Hero.X, width: 1f, fallSpeed: -speed.Y);
            jelly!.Wobble.Land(-speed.Y);
            speed = Vector2.Zero;
        }
    }

    private void DrawBox(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.Draw(CreateBox(middle, size, color));
    }

    private Sprite CreateBox(Vector2 middle, Vector2 size, Color color)
    {
        return new Sprite(white!) { Position = new Vector3(middle, 0f), Size = size, Tint = color };
    }
}
