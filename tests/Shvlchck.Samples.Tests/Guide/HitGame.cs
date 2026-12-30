// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Somebody swings an axe at a post, while a cart rolls by.</summary>
internal sealed class HitGame(GameStart start) : Game
{
    private const float SecondsOfSwing = 0.2f;

    private readonly GameData data = start.Data;
    private readonly Camera camera = new() { ViewHeight = 8f };
    private readonly EffectFeel feel = new();
    private readonly FigureLook postLook = new();
    private readonly WorldEffects world = new();

    private EffectPlayer? effects;
    private SpriteSheet? white;
    private Effect? swing;
    private Effect? splinters;
    private Effect? heavy;
    private Effect? damage;
    private Effect? flash;
    private PlayingEffect band;
    private float swingAge = SecondsOfSwing;
    private float cart;

    /// <summary>False for a game that never stands still, such as one that several people play at once.</summary>
    public bool CanFreeze
    {
        get => feel.CanFreeze;
        set => feel.CanFreeze = value;
    }

    /// <summary>True for a player who does not want strong shaking and flashes.</summary>
    public bool IsCalm { get; set; }

    public int WordCount => effects!.WordCount;

    public bool IsPostChanged => postLook.IsChanged;

    protected override void Load(GameDevices devices)
    {
        feel.Vibration = devices.Vibration;
        white = new SpriteSheet(devices.Graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f);
        effects = new EffectPlayer(devices.Graphics, ParticleView.Flat, mostMarks: 32)
        {
            WordFont = Font.Load(data, "fonts/plain.json", devices.Graphics),
        };
        swing = Effect.Read(data, "effects/heavy-axe.json");
        splinters = Effect.Read(data, "effects/splinters.json");
        heavy = Effect.Read(data, "effects/freeze-and-zoom.json");
        damage = Effect.Read(data, "effects/damage.json");
        flash = Effect.Read(data, "effects/white-flash.json");
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (!feel.IsFrozen)
        {
            StepWorld(time.StepSeconds, input);
        }

        effects!.IsCalm = IsCalm;
        effects.Step(time.StepSeconds);
        feel.Step(time.StepSeconds, effects.Wishes);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("cart", cart);
        state.Add("isFrozen", feel.IsFrozen);
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.25f, 0.32f, 0.28f));
        frame.UseCamera(camera);
        feel.Show(frame, frame.Blend, world);
        frame.UseEffects(world);
        frame.Draw(new Sprite(white!) { Position = new Vector3(cart, -2f, 0f), Size = new Vector2(1f, 0.5f), Tint = Color.Black });
        postLook.Draw(frame, new Sprite(white!) { Position = new Vector3(1.5f, 0f, 0f), Size = new Vector2(0.4f, 2f), Tint = new Color(0.6f, 0.4f, 0.2f) });
        effects!.Draw(frame, frame.Blend, layer: 1);
    }

    // Everything that belongs to the game and not to its effects.
    private void StepWorld(float seconds, InputState input)
    {
        cart += seconds;

        if (swingAge >= SecondsOfSwing && input.WasPressed("hit"))
        {
            swingAge = 0f;
            band = effects!.Start(swing!, FindOnAxe(distance: 1.5f));
        }

        if (swingAge < SecondsOfSwing)
        {
            swingAge += seconds;
            band.Swing(handle: FindOnAxe(distance: 0.5f), tip: FindOnAxe(distance: 1.5f));

            if (swingAge >= SecondsOfSwing)
            {
                band.End();
                Hit(new Vector3(1.4f, 0.2f, 0f), points: 12);
            }
        }
    }

    private void Hit(Vector3 place, int points)
    {
        effects!.Start(splinters!, place).PointAlong(-Vector3.UnitX);
        effects.Start(heavy!, place);
        effects.Start(damage!, place).Say(points);
        effects.Start(flash!, place).ShowOn(postLook);
    }

    // The axe goes from behind the head down to the post.
    private Vector3 FindOnAxe(float distance)
    {
        float turn = float.Lerp(2.5f, 0.1f, MathF.Min(swingAge / SecondsOfSwing, 1f));
        return new Vector3(MathF.Cos(turn), MathF.Sin(turn), 0f) * distance;
    }
}
