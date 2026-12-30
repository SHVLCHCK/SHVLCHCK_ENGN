// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// A glowing ball flies up to a row of bricks and breaks one after the other. The brick for which an effect was made comes first, and the others
/// break with the effects of the library.
/// </summary>
internal sealed class BrickScene(BrickWall wall, TrainingGround ground) : IEffectScene
{
    private const float SecondsUntilGoodMoment = 0.14f;
    private readonly Brick[] bricks = [.. wall.Entry.Row.Select(entry => new Brick(entry, wall))];
    private readonly Vector2[] corners = new Vector2[(wall.Entry.Row.Count * 2) + 1];
    private EffectPlayer? player;
    private Vector2 middle;
    private float seconds;
    private float previousSeconds;
    private float? hitAt;
    private int chance;
    private int hitCount;
    private bool isPixelArt;
    private int first;

    /// <inheritdoc/>
    public bool IsOver => FindBall(seconds) is null;

    /// <inheritdoc/>
    public bool HasGoodMoment => hitAt is float moment && seconds >= moment + SecondsUntilGoodMoment;

    /// <inheritdoc/>
    public float? Width => wall.Entry.Distance * (bricks.Length - 1);

    /// <summary>The brick that breaks first, which has the effect that somebody works on.</summary>
    public BrickEntry First => bricks[first].Entry;

    /// <summary>How many bricks the ball has hit in this round.</summary>
    public int HitCount => hitCount;

    /// <summary>Whether an effect belongs to a brick.</summary>
    public static bool IsFor(EffectFile file)
    {
        return file.Spot == EffectSpot.Brick;
    }

    /// <inheritdoc/>
    public void SetUp(EffectFile shown, Effect effect, ArtStyle style)
    {
        isPixelArt = style.Name == ArtStyleName.PixelArt;
        PiecesPart? own = shown.Parts?.OfType<PiecesPart>().FirstOrDefault(part => part.Form == PieceForm.Own && !EffectTimes.IsOff(part));
        BreakMaterial material = (BreakMaterial)(own?.Material ?? EffectMaterial.Clay);
        first = Math.Max(0, Array.FindIndex(bricks, brick => brick.Entry.Material == material));

        for (int index = 0; index < bricks.Length; index++)
        {
            bricks[index].Effect = index == first ? effect : ground.FindEffect(bricks[index].Entry.Effect, style);
        }
    }

    /// <inheritdoc/>
    public void Restart(EffectPlayer usedPlayer, int usedChance, Vector2 usedMiddle)
    {
        player = usedPlayer;
        player.WordFont = ground.Words;
        chance = usedChance;
        middle = usedMiddle;
        seconds = 0f;
        previousSeconds = 0f;
        hitAt = null;
        hitCount = 0;
        PlaceCorners();

        foreach (Brick brick in bricks)
        {
            brick.Look.Restore();
        }
    }

    /// <inheritdoc/>
    public void Step(float stepSeconds)
    {
        previousSeconds = seconds;
        seconds += stepSeconds;

        // The ball has gone up once more than down when it hits.
        while (hitCount < bricks.Length && seconds >= FindMoment((hitCount * 2) + 1))
        {
            Hit(FindBrick(hitCount), corners[(hitCount * 2) + 1]);
            hitCount++;
        }
    }

    /// <inheritdoc/>
    public void Draw(Frame frame, Backdrops backdrops, int layer)
    {
        for (int index = 0; index < bricks.Length; index++)
        {
            Brick brick = bricks[index];
            Vector2 place = FindMiddle(index);

            if (frame.IsInSpace)
            {
                brick.Look.Draw(frame, wall.CreateMesh(brick.Entry, place, isPixelArt));
            }
            else
            {
                brick.Look.Draw(frame, wall.CreateSprite(brick.Entry, place, isPixelArt) with { Layer = layer });
            }
        }

        if (FindBall(float.Lerp(previousSeconds, seconds, frame.Blend)) is Vector2 ball)
        {
            DrawBall(frame, ball, layer);
        }
    }

    /// <summary>The ball goes from the ground to a brick, back to the ground between two of them, and so on.</summary>
    private void PlaceCorners()
    {
        float radius = wall.Entry.BallSize / 2f;
        float below = FindMiddle(0).Y - (wall.Entry.Height / 2f) - radius;

        for (int hit = 0; hit < bricks.Length; hit++)
        {
            float x = FindMiddle(FindBrick(hit)).X;
            float before = hit == 0 ? x - (wall.Entry.Distance / 2f) : FindMiddle(FindBrick(hit - 1)).X;
            corners[hit * 2] = new Vector2((x + before) / 2f, middle.Y + radius);
            corners[(hit * 2) + 1] = new Vector2(x, below);
        }

        corners[^1] = new Vector2(corners[^2].X + (wall.Entry.Distance / 2f), middle.Y + radius);
    }

    /// <summary>Gives which brick is hit after so many others.</summary>
    private int FindBrick(int hit)
    {
        return hit == 0 ? first : hit <= first ? hit - 1 : hit;
    }

    private Vector2 FindMiddle(int brick)
    {
        float x = (brick - ((bricks.Length - 1) / 2f)) * wall.Entry.Distance;
        return middle + new Vector2(x, wall.Entry.Above);
    }

    /// <summary>Gives when the ball is at a corner of its way.</summary>
    private float FindMoment(int corner)
    {
        float way = 0f;

        for (int index = 1; index <= corner; index++)
        {
            way += Vector2.Distance(corners[index - 1], corners[index]);
        }

        return way / wall.Entry.BallSpeed;
    }

    /// <summary>Gives where the ball is, or null when its way is over.</summary>
    private Vector2? FindBall(float moment)
    {
        float left = moment * wall.Entry.BallSpeed;

        for (int index = 1; index < corners.Length; index++)
        {
            float length = Vector2.Distance(corners[index - 1], corners[index]);

            if (left < length)
            {
                return Vector2.Lerp(corners[index - 1], corners[index], left / length);
            }

            left -= length;
        }

        return null;
    }

    private void Hit(int index, Vector2 ball)
    {
        Brick brick = bricks[index];
        hitAt ??= seconds;

        if (brick.Effect is not Effect effect)
        {
            return;
        }

        // Seen from above, height goes up the picture as well.
        float height = ball.Y + (wall.Entry.BallSize / 2f) - middle.Y;
        Vector3 place = player!.View == ParticleView.FromAbove
            ? ParticleCloud.GetPlace(new Vector2(ball.X, middle.Y), height)
            : new Vector3(ball.X, middle.Y + height, 0f);
        brick.Look.BreaksInto = player.View == ParticleView.Space ? wall.GetPieces(brick.Entry) : null;
        Remember(brick, FindMiddle(index));
        PlayingEffect playing = player.Start(effect, place, chance + index);
        playing.PointAlong(Vector3.UnitY);
        playing.ShowOn(brick.Look);
    }

    /// <summary>A figure breaks where it was seen last, and nothing was drawn yet when somebody goes to a moment.</summary>
    private void Remember(Brick brick, Vector2 place)
    {
        if (player!.View == ParticleView.Space)
        {
            brick.Look.Remember([wall.CreateMesh(brick.Entry, place, isPixelArt)]);
        }
        else
        {
            brick.Look.Remember([wall.CreateSprite(brick.Entry, place, isPixelArt)]);
        }
    }

    private void DrawBall(Frame frame, Vector2 ball, int layer)
    {
        const float HaloSize = 2.6f;
        const float CoreShare = 0.62f;
        const float Brightness = 1.8f;
        const float LampHeight = 0.35f;
        const float FlatLampShare = 0.35f; // A flat backdrop is lit all over, where a wall in space is farther away.
        const float FlatReachShare = 0.55f;
        BricksEntry entry = wall.Entry;
        Vector3 place = new(ball, 0f);
        Painting glow = new(PaintingPattern.Glow, new Vector2(entry.BallSize * HaloSize))
        {
            Position = place,
            Color = entry.BallColor,
            HotColor = entry.BallColor,
            Heat = 1f,
            Halo = 0.6f,
            Layer = layer + 1,
        };
        frame.Draw(glow);
        frame.Draw(glow with { Size = new Vector2(entry.BallSize), Heat = 1f, LightCover = 1f, HotColor = Color.White, Brightness = Brightness });
        frame.Draw(glow with { Size = new Vector2(entry.BallSize * CoreShare), Color = Color.White, HotColor = Color.White, LightCover = 1f, Brightness = Brightness });

        if (frame.CanShowLamps)
        {
            frame.Draw(new Lamp(frame.IsInSpace ? entry.BallLightReach : entry.BallLightReach * FlatReachShare)
            {
                Position = place + new Vector3(0f, 0f, frame.IsInSpace ? LampHeight : 0f),
                Color = entry.BallColor,
                Strength = frame.IsInSpace ? entry.BallLight : entry.BallLight * FlatLampShare,
            });
        }
    }

    /// <summary>One brick of the row.</summary>
    private sealed class Brick(BrickEntry entry, BrickWall wall)
    {
        public BrickEntry Entry { get; } = entry;

        public FigureLook Look { get; } = new() { Height = wall.Entry.Height };

        public Effect? Effect { get; set; }
    }
}
