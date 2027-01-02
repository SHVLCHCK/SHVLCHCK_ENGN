// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews;

/// <summary>Somebody who stands on the map.</summary>
/// <param name="Name">The name, by which the looks are found.</param>
/// <param name="Tile">The tile on which the person stands.</param>
public sealed record MapPerson(string Name, TileMark Tile);

/// <summary>Draws the people who stand on a map and talk. Whoever speaks turns to the one who listens. Dispose it to free the pictures.</summary>
public sealed class MapPeople : IDisposable
{
    private const string Stand = "stand";

    private readonly float feetAboveTile;
    private readonly List<(MapPerson Person, MapFigurePicture Picture, MapFigureMotion Motion)> people = [];

    /// <summary>Loads the pictures of everybody.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="who">Everybody who stands there. Their numbers in the order are their places in this list.</param>
    /// <param name="looks">How each one looks, by name. Each needs an animation with the name <c>stand</c>.</param>
    /// <param name="lookFile">The file of the looks, for the message when one is missing.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
    /// <param name="feetAboveTile">
    /// How far the feet are above the lower edge of the tile, in tiles. With half the height of the hero's box, all feet stand on the same line.
    /// </param>
    /// <exception cref="ShvlchckException">Thrown when somebody has no look, or a picture is missing.</exception>
    public MapPeople(
        GameData data,
        IReadOnlyList<MapPerson> who,
        IReadOnlyDictionary<string, MapFigureLook> looks,
        string lookFile,
        GraphicsDevice graphics,
        int stepsPerSecond,
        float feetAboveTile = 0f)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(who);
        ArgumentNullException.ThrowIfNull(looks);
        ArgumentNullException.ThrowIfNull(graphics);

        this.feetAboveTile = feetAboveTile;

        foreach (MapPerson person in who)
        {
            MapFigureLook look = looks.TryGetValue(person.Name, out MapFigureLook? found)
                ? found
                : throw MapViewErrorCodes.CreateError(lookFile, $"It does not say how '{person.Name}' looks. Add the name to the people.");
            MapFigureAnimations animations = MapFigureAnimations.Load(data, look.Animations, [Stand]);
            MapFigureMotion motion = new(animations, Stand, stepsPerSecond);
            motion.Restart(Stand, -Vector2.UnitY);
            people.Add((person, new MapFigurePicture(animations, look, graphics), motion));
        }
    }

    /// <summary>Gets how many there are.</summary>
    public int Count => people.Count;

    /// <summary>Follows a step of the game.</summary>
    /// <param name="speaker">The name of whoever is speaking, or null.</param>
    /// <param name="listener">Where the one who listens stands.</param>
    public void Step(string? speaker, Vector2 listener)
    {
        foreach ((MapPerson person, _, MapFigureMotion motion) in people)
        {
            motion.Step(Stand, speaker == person.Name ? listener - person.Tile.BottomCenter : -Vector2.UnitY, 0f);
        }
    }

    /// <summary>Puts everybody into the order, with the numbers from 0 on.</summary>
    /// <param name="order">The order.</param>
    public void AddTo(MapOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);

        for (int number = 0; number < people.Count; number++)
        {
            order.AddFigure(number, people[number].Person.Tile.Row);
        }
    }

    /// <summary>Draws one of them.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="number">The number from the order.</param>
    /// <param name="blend">How far the time is between two steps, which is <see cref="Frame.Blend"/>.</param>
    public void Draw(Frame frame, int number, float blend)
    {
        (MapPerson person, MapFigurePicture picture, MapFigureMotion motion) = people[number];
        picture.Draw(frame, motion, person.Tile.BottomCenter + new Vector2(0f, feetAboveTile), blend);
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        foreach ((_, MapFigurePicture picture, _) in people)
        {
            picture.Dispose();
        }
    }
}
