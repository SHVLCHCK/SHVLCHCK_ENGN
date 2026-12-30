// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>Draws the people who stand and talk. Whoever speaks turns to the one who listens.</summary>
internal sealed class PeoplePictures : IDisposable
{
    private const string Stand = "stand";

    private readonly float boxHeight;
    private readonly List<(StoryPerson Person, FigurePicture Picture, FigureMotion Motion)> people = [];

    /// <param name="tools">The engine.</param>
    /// <param name="who">Everybody who stands there.</param>
    /// <param name="looks">How each one looks, by name.</param>
    /// <param name="lookFile">The file of the looks, for the message when one is missing.</param>
    /// <param name="boxHeight">How high the box of the heroine is, in tiles, so that all feet stand on the same line.</param>
    public PeoplePictures(
        CornerTools tools,
        IReadOnlyList<StoryPerson> who,
        IReadOnlyDictionary<string, FigureLook> looks,
        string lookFile,
        float boxHeight)
    {
        this.boxHeight = boxHeight;

        foreach (StoryPerson person in who)
        {
            FigureLook look = looks.TryGetValue(person.Name, out FigureLook? found)
                ? found
                : throw DataMistake.In(lookFile, $"'people' does not say how '{person.Name}' looks. Add it.");
            FigureAnimations animations = new(tools.Data, look.Animations, [Stand]);
            FigureMotion motion = new(animations, Stand, tools.StepsPerSecond);
            motion.Restart(Stand, -Vector2.UnitY);
            people.Add((person, new FigurePicture(animations, look, tools.Graphics), motion));
        }
    }

    public int Count => people.Count;

    /// <summary>Follows a step of the game.</summary>
    /// <param name="speaker">Who is speaking, or null.</param>
    /// <param name="listener">Where the one who listens stands.</param>
    public void Step(StoryPerson? speaker, Vector2 listener)
    {
        foreach ((StoryPerson person, _, FigureMotion motion) in people)
        {
            motion.Step(Stand, speaker == person ? listener - person.Tile.BottomCenter : -Vector2.UnitY, 0f);
        }
    }

    /// <summary>Puts everybody into the order, with the numbers from 0 on.</summary>
    public void AddTo(DrawOrder order)
    {
        for (int number = 0; number < people.Count; number++)
        {
            order.Add(StandingKind.Figure, number, people[number].Person.Tile.Row);
        }
    }

    public void Draw(Frame frame, int number, float blend)
    {
        (StoryPerson person, FigurePicture picture, FigureMotion motion) = people[number];
        picture.Draw(frame, motion, person.Tile.BottomCenter + new Vector2(0f, boxHeight / 2f), blend);
    }

    public void Dispose()
    {
        foreach ((_, FigurePicture picture, _) in people)
        {
            picture.Dispose();
        }
    }
}
