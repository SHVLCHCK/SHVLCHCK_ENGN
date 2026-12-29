// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Audio;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Coins that fly to a counter, and a bar of health that follows late.</summary>
internal sealed class RewardGame(GameStart start) : Game
{
    private const float SecondsBehind = 0.4f;
    private const int HealthOfOneHit = 20;
    private const float BarWidth = 4f;

    private readonly GameData data = start.Data;
    private readonly Camera camera = new() { ViewHeight = 8f };
    private readonly BlendedValue lateHealth = new(SecondsBehind, stepsPerSecond: 60);
    private readonly Vector3 table = new(-3f, -1f, 0f);
    private readonly Vector3 counter = new(4f, 3f, 0f);
    private readonly Dictionary<string, Sound> sounds = [];

    private EffectPlayer? effects;
    private Effect? coin;
    private SoundMixer? mixer;
    private SpriteSheet? white;

    public int Coins { get; private set; }

    public int Health { get; private set; } = 100;

    public float LateHealth => lateHealth.Value;

    protected override void Load(GameDevices devices)
    {
        white = new SpriteSheet(devices.Graphics.CreateTexture(new Image(8, 8)), pixelsPerUnit: 8f);
        effects = new EffectPlayer(devices.Graphics, ParticleView.Flat);
        mixer = devices.Mixer;
        coin = Effect.Read(data, "effects/coin.json");
        effects.Prepare(coin);

        foreach (string name in new[] { "sounds/pick-up.wav", "sounds/coin-count.wav" })
        {
            sounds[name] = Sound.Load(data, name);
        }

        lateHealth.JumpTo(Health);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("collect"))
        {
            Coins++;
            effects!.Start(coin!, table).ReachTo(counter);
        }

        if (input.WasPressed("hurt"))
        {
            Health = Math.Max(0, Health - HealthOfOneHit);
        }

        lateHealth.StepTo(Health);
        effects!.Step(time.StepSeconds);

        foreach (EffectWish wish in effects.Wishes)
        {
            if (wish.Kind == EffectWishKind.Sound)
            {
                mixer!.PlayEffect(sounds[wish.File!], wish.Volume, pan: 0f, wish.Pitch);
            }
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("coins", Coins);
        state.Add("health", Health);
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.12f, 0.12f, 0.2f));
        frame.UseCamera(camera);
        DrawBar(frame, lateHealth.Get(frame.Blend), new Color(1f, 0.9f, 0.7f));
        DrawBar(frame, Health, new Color(0.85f, 0.2f, 0.25f));
        effects!.Draw(frame, frame.Blend, layer: 2);
    }

    // The pale bar is drawn first, so that only the part that was just lost shows of it.
    private void DrawBar(Frame frame, float health, Color color)
    {
        float width = BarWidth * health / 100f;
        frame.Draw(new Sprite(white!)
        {
            Position = new Vector3(-2f + (width / 2f), 3f, 0f),
            Size = new Vector2(width, 0.4f),
            Tint = color,
        });
    }
}
