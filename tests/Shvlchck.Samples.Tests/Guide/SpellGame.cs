// 270101_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A witch casts lightning, a beam and ice at three others, of whom the first has a shield.</summary>
internal sealed class SpellGame(GameStart start) : Game
{
    private const float ShieldRadius = 1.35f;
    private const int StepsBetweenHits = 20;
    private const int StepsOfIce = 120;

    private readonly GameData data = start.Data;
    private readonly Camera camera = new() { ViewHeight = 8f };
    private readonly EffectFeel feel = new();
    private readonly FigureLook[] looks = [new(), new(), new()];
    private readonly Vector3[] others = [new(1f, 0f, 0f), new(3f, 1.5f, 0f), new(4f, -1.5f, 0f)];
    private readonly WorldEffects world = new();

    private EffectPlayer? effects;
    private SpriteSheet? white;
    private Effect? chain;
    private Effect? beam;
    private Effect? bubble;
    private Effect? ice;
    private PlayingEffect shield;
    private PlayingEffect ray;
    private PlayingEffect frozen;
    private Vector3 witch = new(-4f, 0f, 0f);
    private int beamSteps;
    private int iceSteps;
    private float seconds;

    public int ShieldHits { get; private set; }

    public bool IsRayPlaying => ray.IsPlaying;

    public bool IsSomebodyFrozen => looks[1].IsChanged;

    protected override void Load(GameDevices devices)
    {
        white = new SpriteSheet(devices.Graphics.CreateTexture(new Image(8, 24)), pixelsPerUnit: 12f);
        effects = new EffectPlayer(devices.Graphics, ParticleView.Flat);
        chain = Effect.Load(data, "effects/chain-lightning.json");
        beam = Effect.Load(data, "effects/steady-beam.json");
        bubble = Effect.Load(data, "effects/shield-bubble.json");
        ice = Effect.Load(data, "effects/frozen.json");
        shield = effects.Start(bubble, others[0]);
    }

    protected override void Update(StepTime time, InputState input)
    {
        seconds = (float)time.TotalSeconds;
        witch.Y = MathF.Sin(seconds);

        if (input.WasPressed("chain"))
        {
            effects!.Start(chain!, witch).ReachAlong(others);
        }

        CastIce(input);
        CastBeam(input);
        effects!.Step(time.StepSeconds);
        feel.Step(time.StepSeconds, effects.Wishes);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("shieldHits", ShieldHits);
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.12f, 0.12f, 0.2f));
        frame.UseCamera(camera);
        feel.Show(frame, frame.Blend, world);
        frame.UseEffects(world);
        DrawRunes(frame);
        frame.Draw(new Sprite(white!) { Position = witch, Tint = new Color(0.5f, 0.3f, 0.6f) });

        for (int index = 0; index < others.Length; index++)
        {
            looks[index].Draw(frame, new Sprite(white!) { Position = others[index], Tint = new Color(0.6f, 0.5f, 0.4f) });
        }

        effects!.Draw(frame, frame.Blend, layer: 1);
    }

    private void DrawRunes(Frame frame)
    {
        MixedPattern runes = new(PatternForm.RuneRing) { Repeat = 12f, Spin = 0.4f };
        frame.Draw(new PatternPainting(runes, new Vector2(2.4f))
        {
            Position = witch,
            Color = new Color(0.5f, 0.3f, 1f),
            HotColor = Color.White,
            Seconds = seconds,
        });
    }

    // A condition goes on until the game ends it.
    private void CastIce(InputState input)
    {
        if (input.WasPressed("freeze"))
        {
            frozen = effects!.Start(ice!, others[1]);
            frozen.ShowOn(looks[1]);
            iceSteps = StepsOfIce;
        }

        if (iceSteps > 0)
        {
            iceSteps--;

            if (iceSteps == 0)
            {
                frozen.End();
            }
        }
    }

    // The beam is there while the key is held, and the shield stops it.
    private void CastBeam(InputState input)
    {
        if (input.WasPressed("beam"))
        {
            ray = effects!.Start(beam!, witch);
            beamSteps = 0;
        }

        if (!input.IsDown("beam"))
        {
            ray.End();
            return;
        }

        Vector3 onShield = others[0] + (Vector3.Normalize(witch - others[0]) * ShieldRadius);
        ray.MoveTo(witch);
        ray.ReachTo(onShield);

        if (beamSteps % StepsBetweenHits == 0)
        {
            shield.Hit(onShield);
            ShieldHits++;
        }

        beamSteps++;
    }
}
