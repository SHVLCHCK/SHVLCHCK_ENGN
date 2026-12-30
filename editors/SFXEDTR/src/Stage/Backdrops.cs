// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Draws what is behind the effects. All views share it, so its pictures are on the graphics card only once.</summary>
internal sealed class Backdrops
{
    private const int WallLayer = -10;
    private const int GroundLayer = -10;
    private const int PathLayer = -9;
    private const int ThingsLayer = -1;

    /// <summary>A wall is larger than any view, so that shaking never shows its end.</summary>
    private const float WallSize = 400f;

    /// <summary>How many pieces of ground lie side by side, so that they fill a view of any width.</summary>
    private const int GroundsPerSide = 9;

    private static readonly Color LashColor = new(0.23f, 0.15f, 0.1f);

    private readonly SpriteSheet plain;
    private readonly SpriteSheet grounds;
    private readonly SpriteSheet things;
    private readonly SpriteSheet house;
    private readonly AnimationPicture figurePicture;
    private readonly AnimationPlayer figure;
    private readonly SolidThings solids;
    private readonly Dictionary<SpaceEntry, Texture> tiles = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<RoadEntry, StreetRoad> roads = new(ReferenceEqualityComparer.Instance);

    /// <summary>The places with water. Each has many corners, so it is made when somebody sees it first.</summary>
    private readonly Dictionary<SpaceWaterEntry, WaterPlace> waterPlaces = new(ReferenceEqualityComparer.Instance);

    /// <summary>The meadows. Each has many blades, so it is made when somebody sees it first.</summary>
    private readonly Dictionary<SpaceMeadowEntry, MeadowPlace> meadows = new(ReferenceEqualityComparer.Instance);
    private PondPlace? pond;
    private RoomPictures? roomPictures;
    private CrowdPicture? crowd;
    private readonly GraphicsDevice graphics;
    private readonly GameData data;
    private readonly Texture white;

    public Backdrops(BackdropsFile file, GameData data, GraphicsDevice graphics, int stepsPerSecond)
    {
        File = file;
        this.graphics = graphics;
        this.data = data;
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = graphics.CreateTexture(whitePixel);
        plain = new SpriteSheet(white, pixelsPerUnit: 1f);
        grounds = LoadSheet("art/grounds.png");
        things = LoadSheet("art/things.png");
        Image housePicture = HousePicture.Paint(file.Props, (int)file.Place.PixelsPerUnit);
        house = new SpriteSheet(graphics.CreateTexture(housePicture, TextureFilter.Pixelated), file.Place.PixelsPerUnit);
        AnimationSheet animations = AnimationSheet.Load(data, "animations/heroine.json", "stand-down");
        figurePicture = new AnimationPicture(animations, graphics);
        figure = new AnimationPlayer(animations, "stand-down", stepsPerSecond);
        solids = new SolidThings(graphics, white);
        Training = new TrainingGround(file.Training, data, graphics);
        Bricks = new BrickWall(file.Bricks, (int)file.Place.PixelsPerUnit, graphics);
        Shop = new ShopPictures(file.Shop, data, graphics, () => Training.Words);

        foreach (SpaceEntry space in (ReadOnlySpan<SpaceEntry>)[file.Floor, file.Workshop, file.LowSun, file.ToyWorld, file.Street, file.Stage, file.Night, file.Yard, file.Ruins, file.Clearing, file.DustyRoom, file.BrickHall, file.ShopRoom,
            file.Workbench, file.WorkbenchLamp, file.WorkbenchNight])
        {
            tiles.Add(space, graphics.CreateTexture(PaintTiles(space), TextureFilter.Pixelated));

            if (space.Road is RoadEntry road)
            {
                roads.Add(road, new StreetRoad(road, space.Size, graphics));
            }
        }

        SpriteSheet LoadSheet(string name)
        {
            return new SpriteSheet(graphics.CreateTexture(Image.Load(data, name), TextureFilter.Pixelated), file.Place.PixelsPerUnit);
        }
    }

    public BackdropsFile File { get; }

    public TrainingGround Training { get; }

    /// <summary>The bricks that a ball breaks.</summary>
    public BrickWall Bricks { get; }

    /// <summary>The pictures of the small shop.</summary>
    public ShopPictures Shop { get; }

    /// <summary>Gives the ground of a place with water, and what stands there.</summary>
    public WaterPlace GetWaterPlace(SpaceWaterEntry entry)
    {
        if (!waterPlaces.TryGetValue(entry, out WaterPlace? place))
        {
            place = new WaterPlace(entry, graphics, white);
            waterPlaces.Add(entry, place);
        }

        return place;
    }

    /// <summary>Gives the land of a place with grass, and what stands there.</summary>
    public MeadowPlace GetMeadow(SpaceMeadowEntry entry)
    {
        if (!meadows.TryGetValue(entry, out MeadowPlace? place))
        {
            place = new MeadowPlace(entry, graphics, white);
            meadows.Add(entry, place);
        }

        return place;
    }

    /// <summary>The round things of the house with the rooms. They are painted when somebody sees them first.</summary>
    public RoomPictures RoomPictures => roomPictures ??= new RoomPictures(graphics);

    /// <summary>The people of a flat scene. They are painted when somebody sees them first.</summary>
    public CrowdPicture Crowd => crowd ??= new CrowdPicture(graphics, plain);

    /// <summary>The flat pond. Its pictures are loaded when somebody sees it first.</summary>
    public PondPlace Pond => pond ??= new PondPlace(File.Pond, data, graphics, plain);

    /// <summary>Gives the wet road of a place, or null when it has none.</summary>
    public StreetRoad? FindRoad(SpaceEntry? space)
    {
        return space?.Road is RoadEntry road ? roads[road] : null;
    }

    /// <summary>Reads water of the library, or gives null when its file is not there or has a mistake.</summary>
    public EffectWater? ReadWater(string name)
    {
        return ReadFromLibrary(name, EffectWater.Read);
    }

    /// <summary>The same for water that is seen from the side.</summary>
    public EffectSideWater? ReadSideWater(string name, ArtStyle style)
    {
        return ReadFromLibrary(name, (library, file) => EffectSideWater.Read(library, file, style));
    }

    /// <summary>The same for a wind.</summary>
    public EffectWind? ReadWind(string name)
    {
        return ReadFromLibrary(name, EffectWind.Read);
    }

    /// <summary>The same for grass.</summary>
    public EffectGrass? ReadGrass(string name)
    {
        return ReadFromLibrary(name, EffectGrass.Read);
    }

    private T? ReadFromLibrary<T>(string name, Func<GameData, string, T> read)
        where T : class
    {
        try
        {
            return read(data, name);
        }
        catch (ShvlchckException)
        {
            // The library already says what is wrong with it.
            return null;
        }
    }

    /// <summary>Draws a flat box.</summary>
    public void DrawBox(Frame frame, Vector2 middle, Vector2 size, Color color, int layer)
    {
        frame.Draw(new Sprite(plain) { Position = new Vector3(middle, 0f), Size = size, Tint = color, Layer = layer });
    }

    /// <summary>Draws the wall of the shop with its shelves.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="ground">How high the ground is.</param>
    /// <param name="isLit">Whether the light of the wall is used for the whole picture.</param>
    public void DrawShop(Frame frame, float ground, bool isLit)
    {
        DrawWall(frame, File.Shop.Wall, isLit);
        Color light = isLit ? Color.White : File.Shop.Wall.Light;

        foreach (ShelfEntry shelf in File.Shop.Shelves)
        {
            Color color = new(shelf.Color.Red * light.Red, shelf.Color.Green * light.Green, shelf.Color.Blue * light.Blue);
            DrawBox(frame, new Vector2(shelf.X, ground + shelf.Y), new Vector2(shelf.Width, shelf.Height), color, GroundLayer + 1);
        }
    }

    /// <summary>Lets the figure breathe. Call it once in every step.</summary>
    public void Step()
    {
        figure.Step();
    }

    /// <summary>Draws a plain wall.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="wall">The wall.</param>
    /// <param name="isLit">
    /// Whether the light of the wall is used for the whole picture. Without lamps it is not, because dust would be black in the dark. Then
    /// only the wall is as dark as that light makes it.
    /// </param>
    public void DrawWall(Frame frame, WallEntry wall, bool isLit)
    {
        Color light = isLit ? Color.White : wall.Light;
        Color color = new(wall.Wall.Red * light.Red, wall.Wall.Green * light.Green, wall.Wall.Blue * light.Blue);
        frame.Draw(new Sprite(plain) { Size = new Vector2(WallSize), Tint = color, Layer = WallLayer });
    }

    /// <summary>Draws the garden.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="hasFigure">Whether the figure stands there.</param>
    public void DrawPlace(Frame frame, bool hasFigure)
    {
        PlaceEntry place = File.Place;
        DrawGround(frame, ToRegion(place.Ground), GroundLayer, GroundsPerSide);
        DrawGround(frame, ToRegion(place.Path), PathLayer, lines: 1);

        foreach (ThingEntry thing in place.Things)
        {
            PixelRegion region = ToRegion(thing.Area);
            float height = region.Height / place.PixelsPerUnit;
            frame.Draw(new Sprite(things)
            {
                Region = region,
                Position = new Vector3(thing.X, thing.Y + (height / 2f), 0f),
                Layer = ThingsLayer,
            });
        }

        if (hasFigure)
        {
            frame.Draw(figurePicture.CreateSprite(figure.Cell, new Vector2(place.Figure.X, place.Figure.Y)) with { Layer = ThingsLayer });
        }
    }

    /// <summary>Draws the post that a figure hits.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="training">How large it is.</param>
    /// <param name="material">What it is made of.</param>
    /// <param name="foot">Where it stands.</param>
    /// <param name="layer">The layer in a flat world.</param>
    public void DrawPost(Frame frame, TrainingEntry training, PostMaterialEntry material, Vector2 foot, int layer)
    {
        const float TopHeight = 0.12f;
        const float TopIsWider = 1.12f;
        float width = training.PostWidth;
        float height = training.PostHeight - TopHeight;

        if (frame.IsInSpace)
        {
            solids.Draw(frame, new SolidEntry { X = foot.X, Z = 0f, Width = width, Height = height, Color = material.Color });
            solids.Draw(frame, new SolidEntry { X = foot.X, Z = 0f, Bottom = height, Width = width * TopIsWider, Height = TopHeight, Color = material.TopColor });
            return;
        }

        frame.Draw(new Sprite(plain)
        {
            Position = new Vector3(foot.X, foot.Y + (height / 2f), 0f),
            Size = new Vector2(width, height),
            Tint = material.Color,
            Layer = layer,
        });
        frame.Draw(new Sprite(plain)
        {
            Position = new Vector3(foot.X, foot.Y + height + (TopHeight / 2f), 0f),
            Size = new Vector2(width * TopIsWider, TopHeight),
            Tint = material.TopColor,
            Layer = layer,
        });
    }

    public void DrawSolid(Frame frame, SolidEntry thing)
    {
        solids.Draw(frame, thing);
    }

    /// <summary>Draws the lash of a whip as a row of small squares.</summary>
    public void DrawLash(Frame frame, ReadOnlySpan<Vector2> places, int layer)
    {
        const float Thickness = 0.05f;

        foreach (Vector2 place in places)
        {
            frame.Draw(new Sprite(plain)
            {
                Position = new Vector3(place, 0f),
                Size = new Vector2(Thickness),
                Tint = LashColor,
                Layer = layer,
                Facing = frame.IsInSpace ? SpriteFacing.Upright : default,
            });
        }
    }

    /// <summary>Draws what an effect stands on or in front of, in a flat world.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="spot">Where the effect belongs.</param>
    /// <param name="ground">Where the ground below the effect is.</param>
    public void DrawFlatProps(Frame frame, EffectSpot spot, Vector2 ground)
    {
        SolidEntry post = File.Props.Post;

        if (spot == EffectSpot.Post)
        {
            frame.Draw(new Sprite(plain)
            {
                Position = new Vector3(ground.X, ground.Y + (post.Height / 2f), 0f),
                Size = new Vector2(post.Width, post.Height),
                Tint = post.Color,
                Layer = ThingsLayer,
            });
        }
        else if (spot is EffectSpot.House or EffectSpot.Chimney)
        {
            float height = house.Texture.Height / File.Place.PixelsPerUnit;
            frame.Draw(new Sprite(house) { Position = new Vector3(ground.X, ground.Y + (height / 2f), 0f), Layer = ThingsLayer });
        }
    }

    /// <summary>Draws the same in a world with depth.</summary>
    public void DrawSolidProps(Frame frame, EffectSpot spot)
    {
        if (spot == EffectSpot.Post)
        {
            solids.Draw(frame, File.Props.Post);
        }
        else if (spot is EffectSpot.House or EffectSpot.Chimney)
        {
            solids.Draw(frame, File.Props.House);
            solids.Draw(frame, File.Props.Chimney);
        }
    }

    /// <summary>Draws a floor with everything on it.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="space">The place.</param>
    /// <param name="hasLamps">Whether the lamps of the place are on.</param>
    public void DrawSpace(Frame frame, SpaceEntry space, bool hasLamps, bool hasWeather = false)
    {
        if (space.Road is RoadEntry road)
        {
            roads[road].Draw(frame, hasWeather);
        }
        else if (space.Water is null && space.Meadow is null && !(space.Material?.IsOnFloor ?? false))
        {
            solids.DrawFloor(frame, tiles[space], space.Size);
        }

        foreach (SolidEntry thing in space.Things)
        {
            solids.Draw(frame, thing);
        }

        foreach (SolidEntry thing in hasWeather ? space.Shelter ?? [] : [])
        {
            solids.Draw(frame, thing);
        }

        if (space.Figure is FloorSpotEntry spot)
        {
            Sprite sprite = figurePicture.CreateSprite(figure.Cell, new Vector2(spot.X, spot.Height ?? 0f));
            Vector3 place = sprite.Position with { Z = spot.Z };
            frame.Draw(sprite with { Position = place, Facing = SpriteFacing.Upright, IsLit = true });
        }

        if (hasLamps && space.Lamps is IReadOnlyList<SpaceLampEntry> lamps)
        {
            foreach (SpaceLampEntry lamp in lamps)
            {
                frame.Draw(CreateLamp(lamp));
            }
        }
    }

    private static Lamp CreateLamp(SpaceLampEntry lamp)
    {
        Vector3 place = ToVector(lamp.Place);
        Vector3 target = lamp.Target is FloorSpotEntry spot ? ToVector(spot) : place - Vector3.UnitY;
        return new Lamp(lamp.Reach)
        {
            Position = place,
            Direction = target - place,
            Color = lamp.Color,
            Strength = lamp.Strength,
            ConeDegrees = lamp.ConeDegrees,
            ConeSoftness = lamp.ConeSoftness,
        };
    }

    private static Vector3 ToVector(FloorSpotEntry spot)
    {
        return new Vector3(spot.X, spot.Height ?? 0f, spot.Z);
    }

    private void DrawGround(Frame frame, PixelRegion region, int layer, int lines)
    {
        Vector2 size = new Vector2(region.Width, region.Height) / File.Place.PixelsPerUnit;
        int piecesInLine = lines == 1 ? GroundsPerSide * 2 : GroundsPerSide;

        for (int line = 0; line < lines; line++)
        {
            for (int piece = 0; piece < piecesInLine; piece++)
            {
                Vector2 middle = new((piece - ((piecesInLine - 1) / 2f)) * size.X, (line - ((lines - 1) / 2f)) * size.Y);
                frame.Draw(new Sprite(grounds) { Region = region, Position = new Vector3(middle, 0f), Layer = layer });
            }
        }
    }

    private static PixelRegion ToRegion(IReadOnlyList<int> area)
    {
        return area.Count == 4
            ? new PixelRegion(area[0], area[1], area[2], area[3])
            : throw new ShvlchckException("SHV3001", $"{BackdropsFile.FileName}: An area needs four numbers: left, top, width and height.");
    }

    private static Image PaintTiles(SpaceEntry floor)
    {
        Image image = new(floor.TilesPerSide, floor.TilesPerSide);

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                image.SetPixel(x, y, (x + y) % 2 == 0 ? floor.LightTile : floor.DarkTile);
            }
        }

        return image;
    }
}
