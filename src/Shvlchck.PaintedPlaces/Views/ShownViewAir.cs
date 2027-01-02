// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.PaintedPlaces;

/// <summary>One thing that flies through the air of a painting, such as sparks. Its places are those of the painting before the view moves.</summary>
internal sealed class ShownViewAir
{
    private const int MostAtOnce = 400;
    private const int SeedForPlaces = 1000;

    private readonly ParticleMaker maker;
    private readonly RandomNumbers random;
    private readonly float aspect;

    /// <param name="air">What the file says about it.</param>
    /// <param name="sheet">The picture of each one.</param>
    /// <param name="aspect">How wide the painting is for a height of 1.</param>
    /// <param name="seed">What its random numbers follow from.</param>
    public ShownViewAir(ViewAir air, SpriteSheet sheet, float aspect, int seed)
    {
        Air = air;
        Sheet = sheet;
        this.aspect = aspect;
        maker = new ParticleMaker(new ParticleCloud(MostAtOnce, ParticleView.Flat), seed);
        random = new RandomNumbers(seed + SeedForPlaces);
    }

    public ViewAir Air { get; }

    public SpriteSheet Sheet { get; }

    public ParticleCloud Cloud => maker.Cloud;

    /// <summary>Moves everything, and lets new ones begin.</summary>
    /// <param name="seconds">The length of the step.</param>
    /// <param name="share">Which part of the usual number begins.</param>
    public void Step(float seconds, float share)
    {
        maker.Step(seconds);

        for (int left = maker.CountNew(Air.Look, seconds, share); left > 0 && !Cloud.IsFull; left--)
        {
            float x = float.Lerp(Air.From.Left, Air.From.Right, random.NextFloat());
            float y = float.Lerp(Air.From.Top, Air.From.Bottom, random.NextFloat());
            maker.Add(Air.Look, new Vector3((x - 0.5f) * aspect, 0.5f - y, 0f), new Vector3(Air.Wind ?? 0f, 0f, 0f));
        }
    }

    /// <summary>Draws all of it.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="shift">How far things of this depth are moved now.</param>
    /// <param name="layer">The draw layer.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, Vector3 shift, int layer, float blend)
    {
        for (int index = 0; index < Cloud.Count; index++)
        {
            Sprite sprite = Cloud.CreateSprite(index, Sheet, blend);
            frame.Draw(sprite with { Position = sprite.Position + shift, Layer = layer });
        }
    }
}
