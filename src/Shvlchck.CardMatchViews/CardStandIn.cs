// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.CardMatchViews;

/// <summary>
/// A picture of a card that is seen in place of it while an effect acts on the whole card, so that it can burn, break or appear. The card itself may
/// be gone by then.
/// </summary>
internal sealed class CardStandIn : IDisposable
{
    /// <summary>Enough for a card on a large screen with the usual table. Larger ones only get softer.</summary>
    private const int PictureHeight = 640;

    /// <summary>So much more than the card fits into the picture, for its frame and the light around it.</summary>
    private const float Margin = 1.16f;

    private readonly IMatchTable table;
    private readonly DrawnPicture picture;
    private readonly SpriteSheet sheet;
    private readonly Action<Frame> drawCard;
    private readonly float worldHeight;
    private MatchCard shownCard;
    private bool isDrawn;
    private bool hasChanged;
    private Pose start;
    private Pose now;
    private Pose before;
    private Vector3? end;
    private float growth;
    private float seconds;
    private float age;

    public CardStandIn(GraphicsDevice graphics, IMatchTable table, CardSize size)
    {
        this.table = table;
        worldHeight = size.Height * Margin;
        float shape = ((size.Width / size.Height) + Margin - 1f) / Margin;
        picture = new DrawnPicture(graphics, (int)MathF.Ceiling(PictureHeight * shape), PictureHeight, isSeeThrough: true);
        sheet = new SpriteSheet(picture.Texture, PictureHeight / worldHeight);
        drawCard = DrawCard;
        Look = CreateLook(scale: 1f);
    }

    public FigureLook Look { get; private set; }

    /// <summary>The number of the card, or null when this is free.</summary>
    public int? Card { get; private set; }

    /// <summary>Whether it stays with the card, which is still there, such as for one that appears.</summary>
    public bool Follows { get; private set; }

    public PlayingEffect? Effect { get; set; }

    public Vector3 Position => now.Position;

    /// <param name="card">The card as it is now.</param>
    /// <param name="pose">Where it is.</param>
    /// <param name="follows">Whether the card is still there afterwards.</param>
    public void Begin(in MatchCard card, in Pose pose, bool follows)
    {
        (shownCard, Card, Follows) = (card, card.Number, follows);
        (start, now, before) = (pose, pose, pose);
        (end, growth, seconds, age) = (null, 1f, 0f, 0f);
        (isDrawn, hasChanged) = (false, false);
        Look = CreateLook(pose.Scale);
    }

    /// <summary>Makes what an effect changes, for a card of this size.</summary>
    public FigureLook CreateLook(float scale)
    {
        return new FigureLook { Height = worldHeight * scale, Thickness = worldHeight };
    }

    public void FlyTo(Vector3 place, float flySeconds, float grows)
    {
        (end, seconds, growth) = (place, flySeconds, grows);
    }

    public void Step(float stepSeconds, Pose? followed)
    {
        before = now;
        hasChanged |= Look.IsChanged;
        age += stepSeconds;

        if (followed is Pose pose)
        {
            now = pose;
        }
        else if (end is Vector3 goal)
        {
            float share = Math.Clamp(age / seconds, 0f, 1f);
            share = share * share * (3f - (2f * share));
            now = new Pose(Vector3.Lerp(start.Position, goal, share), Quaternion.Slerp(start.Rotation, Quaternion.Identity, share), start.Scale * float.Lerp(1f, growth, share));
        }
    }

    /// <summary>Whether its effect is over, so that the card itself can be seen again, or nothing.</summary>
    public bool IsOver => Effect?.IsPlaying != true || (Follows && hasChanged && !Look.IsChanged && !Look.IsGone);

    public void Draw(Frame frame, float blend, int layer)
    {
        DrawWith(Look, frame, blend, layer);
    }

    public void DrawWith(FigureLook look, Frame frame, float blend, int layer)
    {
        if (!isDrawn)
        {
            picture.Draw(drawCard);
            isDrawn = true;
        }

        Pose pose = new(Vector3.Lerp(before.Position, now.Position, blend), Quaternion.Slerp(before.Rotation, now.Rotation, blend), float.Lerp(before.Scale, now.Scale, blend));
        FlatCard flat = FlatCard.From(pose);
        float height = worldHeight * pose.Scale;
        look.Draw(frame, new Sprite(sheet)
        {
            Position = Pose.StandUp(pose.Position),
            Size = new Vector2(height * picture.Texture.Width / picture.Texture.Height, height),
            Rotation = flat.Turn,
            Layer = layer,
        });
    }

    /// <summary>Ends the picture. Without it nothing of the card may be seen any more, so what shows pieces of it ends too.</summary>
    public void End()
    {
        if (Effect is { IsPlaying: true } effect)
        {
            effect.End();
        }

        (Card, Effect) = (null, null);
    }

    public void Dispose()
    {
        picture.Dispose();
    }

    private void DrawCard(Frame frame)
    {
        // The light falls on it as it does on the table, but it lies straight, because the picture itself is turned.
        Pose straight = new(start.Position, Quaternion.Identity, 1f);
        frame.UseCamera(new Camera { Target = Pose.StandUp(start.Position), ViewHeight = worldHeight });
        table.DrawCard(frame, shownCard, straight);
    }
}
