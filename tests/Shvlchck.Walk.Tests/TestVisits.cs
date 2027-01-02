// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Walk.Results;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Tests;

/// <summary>Makes visits without a window.</summary>
internal static class TestVisits
{
    public static Stop Garden { get; } = new("spaces/garden", "The garden", "Flowers & bees.", ["Plants"], Manner.Mouse);

    /// <summary>A visit in which a button was pressed, after which the game had some mana.</summary>
    public static Visit Create(string mana = "3", string action = "fireball")
    {
        Visit visit = new(Garden) { Picture = CreatePicture(640, 360, Color.White) };
        visit.Deeds.Add(CreateDeed("go in", "", "5"));
        visit.Deeds.Add(CreateDeed(action, "L", mana));
        return visit;
    }

    private static Deed CreateDeed(string action, string control, string mana)
    {
        StateNotes state = new(new Dictionary<string, string> { ["mana"] = mana });
        return new Deed(action, control, state, CreatePicture(SmallPicture.SketchWidth, 45, Color.White));
    }

    /// <summary>What was good: the same visit, as if it was saved.</summary>
    public static GoodResult CreateGood()
    {
        Visit visit = Create();
        return new GoodResult(SmallPicture.MakeComparable(visit.Picture!, Garden.Name), visit.Deeds);
    }

    public static Image CreatePicture(int width, int height, Color color)
    {
        Image picture = new(width, height);
        Fill(picture, 0, 0, width, height, color);
        return picture;
    }

    public static void Fill(Image picture, int left, int top, int width, int height, Color color)
    {
        for (int y = top; y < top + height; y++)
        {
            for (int x = left; x < left + width; x++)
            {
                picture.SetPixel(x, y, color);
            }
        }
    }
}
