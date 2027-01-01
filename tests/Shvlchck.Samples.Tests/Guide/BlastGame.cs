// 270101_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.SoundMaking;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Each click makes a heavy hit from the library at that place.</summary>
internal sealed class BlastGame(GameStart start) : Game
{
    private readonly GameData data = start.Data;
    private readonly Camera camera = new() { ViewHeight = 10f };
    private readonly ViewShake shake = new();
    private readonly ViewFlash flash = new();
    private readonly WorldEffects world = new();

    private EffectPlayer? effects;
    private Effect? heavyHit;
    private EffectSounds? sounds;

    /// <summary>True for a player who does not want strong shaking and flashes.</summary>
    public bool IsCalm { get; set; }

    public int ThingCount => effects!.ThingCount;

    public bool IsShaking => shake.IsShaking;

    protected override void Load(GameDevices devices)
    {
        effects = new EffectPlayer(devices.Graphics, ParticleView.Flat);
        heavyHit = Effect.Load(data, "effects/heavy-hit.json");
        effects.Prepare(heavyHit);
        sounds = new EffectSounds(data, devices.Mixer);
        sounds.Prepare("sounds/heavy-hit.wav");
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("hit") && input.MousePosition is Vector2 mouse
            && camera.ScreenToWorld(mouse, input.ScreenSize) is Vector3 place)
        {
            effects!.Start(heavyHit!, place);
        }

        effects!.IsCalm = IsCalm;
        effects.Step(time.StepSeconds);
        shake.Step(time.StepSeconds);
        flash.Step(time.StepSeconds);
        DoWhatEffectsWishFor();
    }

    // An effect never shakes the view or plays a sound itself. It asks, and the game decides.
    private void DoWhatEffectsWishFor()
    {
        foreach (EffectWish wish in effects!.Wishes)
        {
            switch (wish.Kind)
            {
                case EffectWishKind.Shake:
                    shake.Begin(wish.Strength, wish.Seconds);
                    break;

                case EffectWishKind.Flash:
                    flash.Begin(wish);
                    break;
            }
        }

        sounds!.Play(effects.Wishes);
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.Clear(new Color(0.2f, 0.25f, 0.3f));
        world.Flash = flash.GetColor(frame.Blend);
        frame.UseEffects(world);
        frame.ShakeView(shake.GetOffset(frame.Blend));
        effects!.Draw(frame, frame.Blend, layer: 1);
    }
}
