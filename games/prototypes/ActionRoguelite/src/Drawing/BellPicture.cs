// 261231_code
// 261231_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>
/// Draws a bell that hangs on a long rope and swings when it is struck. A ring on the ground shows how near somebody has to be. It closes while the bell
/// cannot daze anybody yet, and glows when it would.
/// </summary>
/// <param name="look">How it looks.</param>
/// <param name="settings">How it works.</param>
/// <param name="shelf">The pictures.</param>
/// <param name="graphics">The graphics card.</param>
internal sealed class BellPicture(StruckBellLook look, StruckBellSettings settings, PictureShelf shelf, GraphicsDevice graphics)
{
    private const float SwingsPerSecond = 1.1f;

    /// <summary>After this many seconds, a swing is only about a third as wide.</summary>
    private const float SecondsToCalm = 1.1f;

    private const int SidesOfRing = 64;
    private const float AboveGround = 0.019f;
    private const float SpotDarkness = 0.5f;

    /// <summary>How much of the ring is filled when it glows.</summary>
    private const float FilledShare = 0.16f;

    /// <summary>How much of the bell is seen while she stands behind it, and from how far away it gets fainter, in tiles to the side and to the back.</summary>
    private const float LeastAlpha = 0.4f;
    private const float FaintAside = 0.9f;
    private const float FaintBehind = 1.9f;

    private readonly SoftSpot spot = new(graphics);
    private readonly SpriteSheet sheet = new(shelf.Get(look.Picture), 1f);
    private readonly List<RibbonEdge> ring = [];

    /// <summary>Draws the ring. Call it before everybody who stands on the ground.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="bell">The bell.</param>
    /// <param name="wouldDaze">Whether a blow on it would daze him now.</param>
    public void DrawGround(Frame frame, StruckBell bell, bool wouldDaze)
    {
        Color color = wouldDaze ? look.RingReady : look.Ring;
        DrawRing(frame, bell, settings.NearTiles - look.RingWidth, bell.ReadyShare, color);

        if (wouldDaze)
        {
            DrawRing(frame, bell, 0f, 1f, color with { Alpha = color.Alpha * FilledShare });
        }
    }

    /// <summary>Draws the bell.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="bell">The bell.</param>
    /// <param name="heroine">Where she stands. The bell must not hide her.</param>
    /// <param name="view">The camera and the light.</param>
    /// <param name="camera">The camera at the drawn moment.</param>
    public void Draw(Frame frame, StruckBell bell, Vector2 heroine, RoomView view, Camera camera)
    {
        Vector3 ground = RoomShapes.ToWorld(bell.Place);
        spot.Draw(frame, ground, new Vector2(settings.TilesWide * 1.5f, settings.TilesWide), SpotDarkness, view.Away);

        float height = look.Height * camera.GetUprightStretch(ground, frame.ScreenSize);
        float angle = FindAngle(bell.SecondsSinceStruck);
        (float sine, float cosine) = MathF.SinCos(angle);
        Vector3 toRight = Vector3.Cross(view.Away, Vector3.UnitY);

        // It hangs from the upper end of its rope, so its middle swings around that.
        Vector3 top = ground + (Vector3.UnitY * (look.TilesUp + height));
        frame.Draw(new Sprite(sheet)
        {
            Position = top + (((toRight * sine) - (Vector3.UnitY * cosine)) * (height / 2f)),
            Size = new Vector2(look.Height * sheet.Texture.Width / sheet.Texture.Height, height),
            Rotation = angle,
            Facing = SpriteFacing.Upright,
            IsLit = true,
            Tint = Color.White with { Alpha = FindAlpha(RoomShapes.ToWorld(heroine) - ground, view.Away, toRight) },
        });
    }

    /// <summary>Gets softly fainter while she walks behind the bell.</summary>
    private static float FindAlpha(Vector3 fromBell, Vector3 away, Vector3 toRight)
    {
        float behind = Vector3.Dot(fromBell, away);
        float aside = MathF.Abs(Vector3.Dot(fromBell, toRight));

        if (behind <= 0f || behind >= FaintBehind || aside >= FaintAside)
        {
            return 1f;
        }

        // At both edges and at both ends, the bell is whole again.
        float hides = MathF.Min(MathF.Min(behind, FaintBehind - behind) / 0.3f, (FaintAside - aside) / 0.3f);
        return float.Lerp(1f, LeastAlpha, MathF.Min(hides, 1f));
    }

    /// <summary>Finds how far it swings to the right, in radians.</summary>
    private float FindAngle(float secondsSinceStruck)
    {
        return float.IsInfinity(secondsSinceStruck)
            ? 0f
            : float.DegreesToRadians(look.SwingDegrees) * MathF.Exp(-secondsSinceStruck / SecondsToCalm) * MathF.Sin(secondsSinceStruck * SwingsPerSecond * MathF.Tau);
    }

    /// <summary>Draws a part of a ring that begins at the back and goes around to the right.</summary>
    private void DrawRing(Frame frame, StruckBell bell, float inner, float share, Color color)
    {
        int sides = (int)MathF.Ceiling(SidesOfRing * share);

        if (sides == 0)
        {
            return;
        }

        ring.Clear();

        for (int side = 0; side <= sides; side++)
        {
            (float sine, float cosine) = MathF.SinCos(MathF.Min((float)side / SidesOfRing, share) * MathF.Tau);
            Vector2 way = new(sine, cosine);
            ring.Add(new RibbonEdge(
                RoomShapes.ToWorld(bell.Place + (way * inner), AboveGround), RoomShapes.ToWorld(bell.Place + (way * settings.NearTiles), AboveGround), color));
        }

        Ribbon ribbon = new()
        {
            HotColor = color,
            Heat = 0f,
            LightCover = 1f,
            Look = new PaintingLook { HasHardEdges = true },
            IsBelowOthers = true,
        };
        frame.Draw(ribbon, CollectionsMarshal.AsSpan(ring));
    }
}
