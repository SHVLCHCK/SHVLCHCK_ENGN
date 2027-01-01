// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>A movement with frames. What ends begins again after a moment, so that somebody can look at it for as long as they want.</summary>
/// <param name="graphics">The graphics card.</param>
/// <param name="frames">The frames.</param>
/// <param name="isPixelArt">Whether its dots stay sharp.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
internal sealed class MovingPicture(GraphicsDevice graphics, MovementFrames frames, bool isPixelArt, int stepsPerSecond) : ShownPicture
{
    /// <summary>So long the last frame stays when the movement has an end.</summary>
    private const float SecondsAfterEnd = 0.5f;

    private SheetTexture texture = new(graphics, frames.Strip, isPixelArt);

    /// <summary>How many steps the movement is old, or null while it stands still.</summary>
    private long? steps;

    public override Vector2 Size { get; } = new(frames.Still.Width, frames.Still.Height);

    public override float Ground => frames.Ground;

    public override float? PixelsPerTile => frames.PixelsPerTile;

    public override bool IsPixelArt => isPixelArt;

    public override bool Moves { get; } = frames.Frames.Distinct().Count() > 1;

    /// <summary>The part of the strip that shows now.</summary>
    public PixelRegion Frame => steps is long played ? frames.Frames[FindFrame(played)] : frames.Still;

    public override void ChangeImage(GraphicsDevice graphics, Image image)
    {
        texture.Dispose();
        texture = new SheetTexture(graphics, image, isPixelArt);
    }

    public override Sprite GetSprite(float scale)
    {
        return new Sprite(texture.Get(scale)) { Region = Frame };
    }

    public override void GoOnFrom(ShownPicture before)
    {
        steps = before is MovingPicture moving ? moving.steps : null;
    }

    public override void Step()
    {
        steps = steps is long played ? played + 1 : 0;
    }

    public override void GoToStill()
    {
        steps = null;
    }

    public override void Dispose()
    {
        texture.Dispose();
    }

    private int FindFrame(long played)
    {
        int count = frames.Frames.Count;
        float round = frames.Repeats ? count : count + (SecondsAfterEnd * frames.FramesPerSecond);
        double position = (double)played * frames.FramesPerSecond / stepsPerSecond % round;
        return Math.Min(count - 1, (int)position);
    }
}
