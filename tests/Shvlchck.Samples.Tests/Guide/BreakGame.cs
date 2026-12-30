// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A pot breaks, a letter burns, a ghost is seen only in the light of a lamp, and the whole picture changes.</summary>
internal sealed class BreakGame(GameStart start) : Game
{
    private readonly GameData data = start.Data;
    private readonly Camera camera = new() { ViewHeight = 8f };
    private readonly FigureLook pot = new() { Height = 1.5f };
    private readonly FigureLook letter = new() { Height = 1.5f };
    private readonly FigureLook ghost = new();
    private readonly Vector3 potPlace = new(-3f, 0f, 0f);
    private readonly Vector3 letterPlace = new(0f, 0f, 0f);
    private readonly Vector3 ghostPlace = new(3f, 0f, 0f);

    private EffectPlayer? effects;
    private SpriteSheet? white;
    private Effect? breaking;
    private Effect? burning;
    private Effect? lamplight;
    private EffectScreen? tv;
    private EffectScreen? danger;
    private EffectChange? change;
    private PictureChanger? changer;
    private ScreenSize lastSize = new(1, 1);
    private float seconds;

    public bool IsPotBroken => pot.IsGone;

    public bool IsLetterBurned => letter.IsGone;

    public bool IsChangeOver => changer!.IsOver;

    public bool IsInCave { get; private set; }

    protected override void Load(GameDevices devices)
    {
        white = new SpriteSheet(devices.Graphics.CreateTexture(new Image(18, 18)), pixelsPerUnit: 12f);
        effects = new EffectPlayer(devices.Graphics, ParticleView.Flat);
        breaking = Effect.Read(data, "effects/breaking-clay.json");
        burning = Effect.Read(data, "effects/burning-away.json");
        lamplight = Effect.Read(data, "effects/seen-in-lamplight.json");
        effects.Start(lamplight, ghostPlace).ShowOn(ghost);

        tv = EffectScreen.Read(data, "effects/old-tv.json");
        danger = EffectScreen.Read(data, "effects/danger-at-the-edges.json");
        danger.HideAtOnce();

        change = EffectChange.Read(data, "effects/burning-picture.json");
        changer = new PictureChanger(devices.Graphics);
    }

    protected override void Update(StepTime time, InputState input)
    {
        seconds = (float)time.TotalSeconds;
        ChangeThings(input);

        if (input.WasPressed("danger"))
        {
            danger!.Show();
        }

        if (input.WasPressed("cave"))
        {
            change!.Start(changer!, lastSize, Draw);
            IsInCave = !IsInCave;
        }

        effects!.Step(time.StepSeconds);
        tv!.Step(time.StepSeconds);
        danger!.Step(time.StepSeconds);
        changer!.Step(time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        lastSize = frame.ScreenSize;
        frame.Clear(IsInCave ? new Color(0.1f, 0.1f, 0.16f) : new Color(0.4f, 0.6f, 0.8f));
        frame.UseCamera(camera);
        EffectScreen.Use(frame, tv!, danger!);
        changer!.Use(frame);

        ghost.Lamp = new Lamp(3f) { Position = ghostPlace + new Vector3(MathF.Sin(seconds) * 4f, 0f, 1f) };
        ghost.Draw(frame, CreateThing(ghostPlace, Color.White));
        letter.Draw(frame, CreateThing(letterPlace, new Color(0.9f, 0.85f, 0.7f)));
        pot.Draw(frame, CreateThing(potPlace, new Color(0.7f, 0.35f, 0.2f)));
        effects!.Draw(frame, frame.Blend, layer: 1);
    }

    private void ChangeThings(InputState input)
    {
        if (input.WasPressed("hit") && !pot.IsGone)
        {
            Vector3 hit = potPlace + new Vector3(-0.7f, 0.2f, 0f);
            PlayingEffect pieces = effects!.Start(breaking!, hit);
            pieces.PointAlong(Vector3.UnitX);
            pieces.ShowOn(pot);
        }

        if (input.WasPressed("burn"))
        {
            effects!.Start(burning!, letterPlace).ShowOn(letter);
        }

        if (input.WasPressed("restore"))
        {
            pot.Restore();
            letter.Restore();
        }
    }

    private Sprite CreateThing(Vector3 place, Color color)
    {
        return new Sprite(white!) { Position = place, Tint = color };
    }
}
