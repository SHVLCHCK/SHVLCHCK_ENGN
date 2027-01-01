// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.SavedGames;
using Shvlchck.StoryMaps;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Story.Talking;

/// <summary>The player walks to somebody and talks. What was said before decides what is said later.</summary>
internal sealed class TalkSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly TalkFile file;
    private readonly TileMap map;
    private readonly LevelCamera camera;
    private readonly Font font;
    private readonly ConversationPainter boxPainter;
    private readonly Sound talkSound;

    public TalkSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(TalkFile.FileName, TalkFile.Format);
        map = TileMap.LoadFromAbove(tools.Data, TalkFile.FileName, file.Map);

        // Reading them together finds a line that waits for a fact which nobody ever notes.
        IReadOnlyDictionary<string, ConversationFile> conversations = ConversationFile.LoadAll(tools.Data, file.People.Values, file.Box);
        People = [.. file.People.Select(person => new StoryPerson(person.Key, FindTile(person.Key), conversations[person.Value]))];

        Player = new Walker(map, file.Player, map.FindTile("player", TalkFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        font = Font.Load(tools.Data, file.Box.Font, tools.Graphics);
        boxPainter = new ConversationPainter(file.Box, font, tools.Graphics);
        talkSound = Sound.Load(tools.Data, file.TalkSound);
    }

    public Walker Player { get; }

    public IReadOnlyList<StoryPerson> People { get; }

    /// <summary>What the conversations have noted. A game that saves gives it a saved game here.</summary>
    public GameMemory Memory { get; } = new();

    /// <summary>The box with what is being said, or null.</summary>
    public ConversationBox? Box { get; private set; }

    public string TopText => Box is not null ? ""
        : file.TopText.Fill(("facts", Memory.Facts.Count == 0 ? "-" : string.Join(", ", Memory.Facts)));

    public string HelpText => Box is not null ? "" : FindNear() is null ? file.HelpText : file.TalkText;

    public void Step(InputState input)
    {
        // Nobody walks while somebody speaks.
        if (Box is not null)
        {
            Box.Step(ReadAnswer(input));
            Box = Box.IsOver ? null : Box;
            return;
        }

        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        camera.Follow(Player.Feet, input.ScreenSize);

        if (input.WasPressed("use") && FindNear() is StoryPerson person)
        {
            Player.TurnTo(person.Tile.BottomCenter - Player.Feet);
            Conversation conversation = new(person.Conversation, Memory.HasFact, Memory.AddFact);
            Box = new ConversationBox(conversation, file.Box, font, tools.StepsPerSecond);
            tools.Mixer.PlayEffect(talkSound);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, map);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);

        foreach (StoryPerson person in People)
        {
            blocks.DrawBlock(frame, person.Tile.BottomCenter, size, blocks.Look.Friend, Player.Feet - person.Tile.BottomCenter);
        }

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, Box is null ? blend : 1f);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());

        if (Box is not null)
        {
            boxPainter.Draw(frame, Box);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("facts", string.Join(", ", Memory.Facts));
        Box?.ReportState(state);
    }

    public void Dispose()
    {
        font.Dispose();
    }

    private StoryPerson? FindNear()
    {
        return StoryPerson.FindNear(People, Player.Feet, file.WithinTiles);
    }

    private TileMark FindTile(string name)
    {
        return map.FindMarks(name).FirstOrDefault() ?? throw DataMistake.In(TalkFile.FileName, $"The map has no tile with the mark '{name}'.");
    }

    private static ConversationInput ReadAnswer(InputState input)
    {
        return new ConversationInput(input.WasPressed("use"), input.WasPressed("menu-up"), input.WasPressed("menu-down"))
        {
            IsClickPressed = input.WasPressed("menu-click"),
            HasMouseMoved = input.HasMouseMoved,
            Pointer = input.MousePosition,
            ScreenSize = input.ScreenSize,
        };
    }
}
