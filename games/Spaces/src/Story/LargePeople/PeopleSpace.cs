// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Figures;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Scenes;

namespace Shvlchck.Games.Spaces.Story.LargePeople;

/// <summary>Two people fill the picture and talk. The scene says who comes, who leaves and how they feel, and they move by themselves.</summary>
internal sealed class PeopleSpace : ISpace, IDisposable
{
    /// <summary>After how many letters the mouth of somebody who speaks opens or closes.</summary>
    private const int LettersPerMouth = 4;

    private readonly SpaceTools tools;
    private readonly PeopleFile file;
    private readonly Font font;
    private readonly ConversationPainter boxPainter;
    private readonly FigureGroup figures;
    private readonly Dictionary<string, FigurePicture> pictures;
    private readonly HashSet<string> facts = [];
    private SceneReader? reader;

    public PeopleSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(PeopleFile.FileName, PeopleFile.Format);
        font = Font.Load(tools.Data, file.Box.Font, tools.Graphics);
        boxPainter = new ConversationPainter(file.Box, font, tools.Graphics);
        pictures = file.People.ToDictionary(person => person.Key, person => FigurePicture.Load(tools.Data, person.Value.Figure, tools.Graphics));

        FacesFile faces = tools.Data.Read(PeopleFile.FacesFileName, FacesFile.Format);
        FigureMovementFile movement = tools.Data.Read(PeopleFile.MovementFileName, FigureMovementFile.Format);
        Dictionary<string, FigureMember> members = file.People.ToDictionary(
            person => person.Key,
            person => new FigureMember { Figure = FigureFile.Load(tools.Data, person.Value.Figure), Room = person.Value.Room });
        FigureStage stage = new() { Width = file.Box.DesignWidth, UnitsPerPixel = file.UnitsPerPixel };
        figures = new FigureGroup(members, faces, movement, stage, tools.StepsPerSecond);

        StorySettings settings = new()
        {
            Cast = file.People.ToDictionary(person => person.Key, person => new SceneCastMember(person.Value.Name)),
            Looks = [new SceneLook(file.Box)],
            Faces = [.. faces.Feelings.Keys],
        };
        Story = Scenes.Story.Load(tools.Data, PeopleFile.StoryFileName, settings);
        Begin();
    }

    /// <summary>The scenes. A test tries every way through them.</summary>
    public Scenes.Story Story { get; }

    /// <summary>What plays the scene, or null after its end.</summary>
    public SceneReader? Reader => reader;

    /// <summary>What the scenes have noted. They know it when they begin again.</summary>
    public IReadOnlySet<string> Facts => facts;

    public string TopText => reader is null ? file.AgainText : file.TopText;

    public string HelpText => "";

    public void Step(InputState input)
    {
        if (reader is null)
        {
            if (input.WasPressed("use"))
            {
                Begin();
            }

            return;
        }

        ConversationInput words = new(input.WasPressed("use"), input.WasPressed("menu-up"), input.WasPressed("menu-down"))
        {
            IsClickPressed = input.WasPressed("menu-click"),
            HasMouseMoved = input.HasMouseMoved,
            Pointer = input.MousePosition,
            ScreenSize = input.ScreenSize,
        };
        reader.Step(new SceneInput(words, input.WasPressed("take-back") ? SceneCommand.GoBack : null));

        if (reader.Progress.Ending is null)
        {
            MovePeople(reader);
        }
        else
        {
            facts.UnionWith(reader.Progress.Facts);
            reader = null;
            figures.Jump([]);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        frame.Clear(tools.Blocks.Look.Floor);

        // The people keep their size in relation to the box.
        float scale = file.UnitsPerPixel * frame.ScreenSize.Height / file.Box.DesignHeight;

        foreach (ShownFigure figure in figures.Figures)
        {
            float aside = figures.FindPixel(figure, frame.ScreenSize.Width / scale, blend) * scale;
            Vector2 foot = new((frame.ScreenSize.Width / 2f) + aside, frame.ScreenSize.Height);
            Color color = file.People[figure.Name].Color;
            float light = figure.Brightness.Get(blend);
            Color tint = new(color.Red * light, color.Green * light, color.Blue * light);
            pictures[figure.Name].DrawOnScreen(frame, figure.Movement!, foot, scale, blend, tint);
        }

        if (reader?.IsBoxVisible == true)
        {
            boxPainter.Draw(frame, reader.Box);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("isOver", reader is null);
        state.Add("facts", string.Join(", ", facts));

        if (reader is not null)
        {
            state.Add("stage", reader.Stage.Describe());
            reader.Box.ReportState(state);
        }
    }

    public void Dispose()
    {
        boxPainter.Dispose();
        font.Dispose();

        foreach (FigurePicture picture in pictures.Values)
        {
            picture.Dispose();
        }
    }

    private void Begin()
    {
        SceneReaderSettings settings = new()
        {
            Box = file.Box,
            Font = font,
            SelfReading = file.SelfReading,
            StepsPerSecond = tools.StepsPerSecond,
        };
        reader = new SceneReader(StoryProgress.Begin(Story, [.. facts]), settings, isNew: true);
    }

    /// <summary>Gives the figures what the scene says now. They walk, look, blink and breathe by themselves.</summary>
    private void MovePeople(SceneReader scene)
    {
        Stage stage = scene.Stage;
        FigurePlace[] places =
        [
            .. stage.People.Select(person => new FigurePlace(
                person.Name, file.People[person.Name].Place, stage.FindLook(person.Name), stage.FindFeeling(person.Name))),
        ];

        // Without a voice, the mouth follows the letters.
        float mouth = scene.Box.Text.IsComplete ? 0f : scene.Box.Text.LettersShown / LettersPerMouth % 2;
        FigureSpeech speech = new(scene.Speaker, scene.Progress.Line?.Feeling, mouth);

        if (scene.HasJumped)
        {
            figures.Jump(places, speech);
        }
        else
        {
            figures.Step(places, speech);
        }
    }
}
