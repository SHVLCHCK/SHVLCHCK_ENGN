// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;
using Shvlchck.Inventory;
using Shvlchck.InventoryViews;
using Shvlchck.MapRooms;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Gives the engine's page with the bag what the game says about its things, and writes above things on the ground.</summary>
/// <param name="look">The texts.</param>
/// <param name="colors">The colors and sizes of texts.</param>
/// <param name="painter">What draws the page.</param>
/// <param name="font">The font.</param>
/// <param name="shapes">Draws boxes.</param>
internal sealed class BagPainter(BagLookFile look, InventoryColors colors, InventoryPainter painter, Font font, PlainShapes shapes)
{
    private readonly BagHints hints = new(look);

    /// <summary>Texts of the page that shows now. Making them anew in each frame would be a waste.</summary>
    private (BagPage? Page, SquarePlace? Told, int ChangeCount, int Health) shownFor;
    private InventoryHint? hint;
    private string notes = "";

    /// <summary>Draws the page.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="bag">The page.</param>
    /// <param name="pointer">Where the mouse is, in pixels, or null.</param>
    /// <param name="textScale">How large the player wants texts.</param>
    /// <param name="nameKeys">Puts the names of keys and buttons into a text.</param>
    /// <param name="isGamepadInUse">Whether the player uses a gamepad, which has other names for its buttons.</param>
    public void Draw(Frame frame, BagPage bag, Vector2? pointer, float textScale, Func<string, string> nameKeys, bool isGamepadInUse)
    {
        Prepare(bag);
        painter.Draw(frame, bag.Page, hint, notes, pointer, textScale, nameKeys, isGamepadInUse);
    }

    /// <summary>Writes a word above each thing on the ground for which the bag has no room.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="visit">The room.</param>
    /// <param name="camera">The camera.</param>
    /// <param name="lineHeight">How high the word is, in pixels.</param>
    public void DrawWordsOnGround(Frame frame, RoomVisit visit, Camera camera, float lineHeight)
    {
        foreach (GroundThing thing in visit.Ground.All)
        {
            if (thing.IsRefused && camera.WorldToScreen(RoomShapes.ToWorld(thing.Place, look.TilesOnGround), frame.ScreenSize) is Vector2 place)
            {
                Text text = new(font, look.Texts.NoRoom)
                {
                    LineHeight = lineHeight,
                    Position = new Vector3(place.X, place.Y - (lineHeight * 1.3f), 0f),
                    Alignment = TextAlignment.Center,
                    Color = colors.Heading.Color,
                };
                Vector2 size = text.Measure();
                shapes.DrawBox(frame, new Vector2(place.X, place.Y - (lineHeight * 0.8f)), size + new Vector2(lineHeight * 0.6f, lineHeight * 0.2f), colors.Closed);
                frame.DrawOnScreen(text);
            }
        }
    }

    private void Prepare(BagPage bag)
    {
        IBagHolder holder = bag.Holder;
        ThingGrids grids = holder.Belongings.Grids;
        var now = (bag, bag.Page.Told, grids.ChangeCount, holder.Health);

        if (shownFor == now)
        {
            return;
        }

        shownFor = now;
        ThingStack stack = bag.Page.Told is SquarePlace place ? grids[place] : default;
        hint = stack.IsEmpty ? null : hints.Tell(holder, stack.Thing, stack.Count, bag.Page.Told!.Value.Grid == Belongings.Worn);
        notes = look.Texts.Notes
            .Replace("{hearts}", Write(holder.Health), StringComparison.Ordinal)
            .Replace("{most}", Write(holder.MostHealth), StringComparison.Ordinal)
            .Replace("{bricks}", Write(holder.Bricks), StringComparison.Ordinal)
            .Replace("{kept}", Write(holder.KeptBricks), StringComparison.Ordinal);
    }

    private static string Write(int number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }
}
