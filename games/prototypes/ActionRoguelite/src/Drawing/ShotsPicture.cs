// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws what flies through the room, what lies on the ground after it, and the bricks and other things that she can pick up.</summary>
internal sealed class ShotsPicture
{
    /// <summary>A cloud on the ground is seen from above, so its circle looks as wide as the fight counts it.</summary>
    private const float CloudWidth = 2f;

    private const float SpotDarkness = 0.4f;

    /// <summary>Flames flicker this often in a second, each a little differently.</summary>
    private const float FlickersPerSecond = 9f;
    private const float FlickerShare = 0.16f;

    private readonly Dictionary<string, (ShotLook Look, SpriteSheet Sheet)> shots;
    private readonly Dictionary<string, (CloudLook Look, SpriteSheet? Sheet)> clouds;
    private readonly SpriteSheet brick;
    private readonly float brickTiles;
    private readonly Dictionary<string, SpriteSheet> items;
    private readonly float itemTiles;
    private readonly SoftSpot spot;

    /// <param name="look">How shots and clouds look.</param>
    /// <param name="supply">How a brick looks.</param>
    /// <param name="itemTiles">How high things on the ground are, in tiles.</param>
    /// <param name="files">All shots, clouds and things that there are.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when a shot or a cloud has no look.</exception>
    public ShotsPicture(FightLookFile look, SupplyLook supply, float itemTiles, FightFiles files, PictureShelf shelf, GraphicsDevice graphics)
    {
        MovesFile moves = files.Moves;
        IEnumerable<string> names = [.. moves.Shots?.Keys.Except(look.Shots.Keys) ?? [], .. moves.Clouds?.Keys.Except(look.Clouds.Keys) ?? []];

        if (names.FirstOrDefault() is string missing)
        {
            throw DataMistake.In(FightLookFile.FileName, $"'{missing}' of fight/moves.json has no look in 'shots' or 'clouds'.");
        }

        shots = look.Shots.ToDictionary(shot => shot.Key, shot => (shot.Value, Open(shot.Value.Picture)));
        clouds = look.Clouds.ToDictionary(cloud => cloud.Key, cloud => (cloud.Value, cloud.Value.Picture is string picture ? Open(picture) : null));
        brick = Open(supply.Brick);
        brickTiles = supply.BrickTiles;
        items = files.Carrying.Items.ToDictionary(item => item.Key, item => Open(item.Value.Picture));
        this.itemTiles = itemTiles;
        spot = new SoftSpot(graphics);

        SpriteSheet Open(string picture)
        {
            return new SpriteSheet(shelf.Get(picture), 1f);
        }
    }

    /// <summary>Draws what lies on the ground. Call it before the figures.</summary>
    public void DrawGround(in FigureDrawing drawing, RoomVisit visit)
    {
        foreach (Cloud cloud in visit.Fight.Clouds)
        {
            (CloudLook look, SpriteSheet? sheet) = clouds[cloud.Name];
            float strength = cloud.Growth * MathF.Min(cloud.TimeLeft * 4f, 1f);
            float width = cloud.Settings.Tiles * CloudWidth * cloud.Growth;
            Vector3 middle = RoomShapes.ToWorld(cloud.Place);
            spot.Draw(drawing.Frame, middle, new Vector2(width), look.Color with { Alpha = look.Color.Alpha * strength }, drawing.Away);

            if (sheet is not null)
            {
                float flicker = MathF.Sin((visit.Seconds * FlickersPerSecond * MathF.Tau / 2f) + (cloud.Number * 1.7f));
                DrawUpright(drawing, sheet, middle, (look.PictureTiles ?? 1f) * strength * (1f + (flicker * FlickerShare)), isLit: false);
            }
        }
    }

    /// <summary>Draws what flies, and the bricks.</summary>
    public void Draw(in FigureDrawing drawing, RoomVisit visit)
    {
        foreach (Shot shot in visit.Fight.Shots)
        {
            (ShotLook look, SpriteSheet sheet) = shots[shot.Name];
            Vector3 ground = RoomShapes.ToWorld(Vector2.Lerp(shot.PreviousPlace, shot.Place, drawing.Blend));
            spot.Draw(drawing.Frame, ground, new Vector2(shot.Settings.Size), Color.Black with { Alpha = SpotDarkness }, drawing.Away);
            Vector2 way = FindWayOnScreen(drawing, ground, RoomShapes.ToWorld(shot.Direction));

            // On the screen Y points down, but a sprite turns counterclockwise. Something with a top and a bottom only looks to the left or right.
            drawing.Frame.Draw(new Sprite(sheet)
            {
                Position = ground + (Vector3.UnitY * look.TilesUp),
                Size = GetSize(sheet, look.PictureTiles) * new Vector2(!look.Turns && way.X < 0f ? -1f : 1f, 1f),
                Rotation = look.Turns ? MathF.Atan2(-way.Y, way.X) : FindSpin(look, visit.Seconds, way),
                Facing = SpriteFacing.Camera,
                IsLit = look.IsLit,
            });
        }

        foreach (DroppedThing thing in visit.Enemies.Things)
        {
            if (thing.Name == RoomVisit.Brick)
            {
                Vector3 place = RoomShapes.ToWorld(Vector2.Lerp(thing.PreviousPlace, thing.Place, drawing.Blend));
                spot.Draw(drawing.Frame, place, new Vector2(brickTiles, brickTiles * 0.6f), Color.Black with { Alpha = SpotDarkness }, drawing.Away);
                DrawUpright(drawing, brick, place, brickTiles, isLit: true);
            }
        }

        foreach (GroundThing thing in visit.Ground.All)
        {
            Vector3 place = RoomShapes.ToWorld(thing.Place);
            spot.Draw(drawing.Frame, place, new Vector2(itemTiles, itemTiles * 0.6f), Color.Black with { Alpha = SpotDarkness }, drawing.Away);
            DrawUpright(drawing, items[thing.Stack.Thing], place, itemTiles, isLit: true);
        }
    }

    /// <summary>Something that turns over rolls to where it flies.</summary>
    private static float FindSpin(ShotLook look, float seconds, Vector2 way)
    {
        return (look.SpinsPerSecond ?? 0f) * seconds * MathF.Tau * (way.X < 0f ? 1f : -1f);
    }

    private static Vector2 FindWayOnScreen(in FigureDrawing drawing, Vector3 from, Vector3 way)
    {
        ScreenSize screen = drawing.Frame.ScreenSize;
        return drawing.Camera.WorldToScreen(from, screen) is Vector2 start && drawing.Camera.WorldToScreen(from + way, screen) is Vector2 end
            ? end - start
            : Vector2.UnitX;
    }

    private static void DrawUpright(in FigureDrawing drawing, SpriteSheet sheet, Vector3 foot, float tiles, bool isLit)
    {
        Vector2 size = GetSize(sheet, tiles);
        size.Y *= drawing.Camera.GetUprightStretch(foot, drawing.Frame.ScreenSize);
        drawing.Frame.Draw(new Sprite(sheet) { Position = foot + (Vector3.UnitY * size.Y / 2f), Size = size, Facing = SpriteFacing.Upright, IsLit = isLit });
    }

    /// <summary>The longer side of a picture is so many tiles long.</summary>
    private static Vector2 GetSize(SpriteSheet sheet, float tiles)
    {
        Vector2 size = new(sheet.Texture.Width, sheet.Texture.Height);
        return size * (tiles / MathF.Max(size.X, size.Y));
    }
}
