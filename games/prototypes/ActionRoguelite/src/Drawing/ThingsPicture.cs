// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws what the signs promise: a chest, something lost, a visitor and a rope.</summary>
/// <param name="things">What there is, by the names of the marks.</param>
/// <param name="shelf">The pictures.</param>
/// <param name="graphics">The graphics card.</param>
internal sealed class ThingsPicture(IReadOnlyDictionary<string, ThingEntry> things, PictureShelf shelf, GraphicsDevice graphics)
{
    private const float SpotDarkness = 0.55f;

    private readonly SoftSpot spot = new(graphics);

    private readonly Thing[] all =
    [
        .. things.Select(thing => new Thing(
            thing.Key, thing.Value, shelf.Get(thing.Value.Picture), shelf.Get(thing.Value.PictureAfter ?? thing.Value.Picture))),
    ];

    /// <summary>Draws everything that stands in the room.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="visit">What happens in the room.</param>
    /// <param name="view">The camera and the light.</param>
    /// <param name="camera">The camera at the drawn moment.</param>
    public void Draw(Frame frame, RoomVisit visit, RoomView view, Camera camera)
    {
        foreach (Thing thing in all)
        {
            // Only what the sign promises changes. A rope always stays.
            bool isAfter = visit.HasFoundThing && thing.Mark == visit.Room.File.Kind;

            if (visit.Room.FindPlace(thing.Mark) is Vector2 place && !(isAfter && thing.Entry.IsTaken == true))
            {
                Draw(frame, thing, isAfter ? thing.PictureAfter : thing.Picture, RoomShapes.ToWorld(place), view, camera);
            }
        }
    }

    private void Draw(Frame frame, Thing thing, Texture picture, Vector3 foot, RoomView view, Camera camera)
    {
        float wide = thing.Entry.Height * picture.Width / picture.Height;
        float height = thing.Entry.Height * camera.GetUprightStretch(foot, frame.ScreenSize);
        spot.Draw(frame, foot, new Vector2(thing.Entry.SpotSize[0], thing.Entry.SpotSize[1]), SpotDarkness, view.Away);

        frame.Draw(new Sprite(new SpriteSheet(picture, 1f))
        {
            Position = foot + (Vector3.UnitY * height / 2f),
            Size = new Vector2(wide, height),
            Facing = SpriteFacing.Upright,
            IsLit = true,
        });
    }

    private sealed record Thing(string Mark, ThingEntry Entry, Texture Picture, Texture PictureAfter);
}
