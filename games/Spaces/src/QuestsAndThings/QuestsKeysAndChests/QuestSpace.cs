// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Finds;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Placeholders;
using Shvlchck.Quests;
using Shvlchck.SavedGames;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.QuestsAndThings.QuestsKeysAndChests;

/// <summary>A quest leads the player to a chest with a key, through a locked door and to a second chest.</summary>
internal sealed class QuestSpace : ISpace
{
    private readonly SpaceTools tools;
    private readonly QuestFile file;
    private readonly TileMap map;
    private readonly LevelCamera camera;
    private readonly Notice message;
    private readonly Sound openSound;
    private readonly Sound lockedSound;

    public QuestSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(QuestFile.FileName, QuestFile.Format);
        FindsFile finds = FindsFile.Load(tools.Data, QuestFile.FindsFileName);
        QuestsFile quests = QuestsFile.Load(tools.Data, QuestFile.QuestsFileName);
        map = TileMap.LoadFromAbove(tools.Data, QuestFile.FileName, file.Map);
        CheckThatQuestsCanBeDone(finds, quests, map.Copy());

        // The memory knows what is open and done. A game that saves gives it a saved game here.
        GameMemory memory = new();
        Carried = new CarriedThings(finds, memory);
        Places = new ChestsAndDoors(Carried, map);
        Quests = new QuestLog(quests, memory);

        Player = new Walker(map, file.Player, map.FindTile("player", QuestFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        message = new Notice((int)(file.SecondsOfMessage * tools.StepsPerSecond));
        openSound = Sound.Load(tools.Data, file.OpenSound);
        lockedSound = Sound.Load(tools.Data, file.LockedSound);
    }

    public Walker Player { get; }

    public CarriedThings Carried { get; }

    public ChestsAndDoors Places { get; }

    public QuestLog Quests { get; }

    /// <summary>What the quest asks for now, and what the player carries.</summary>
    public string TopText
    {
        get
        {
            string quest = Quests.Quests[0].Says;
            string things = ThingWords.Write(Carried.List());
            return things.Length == 0
                ? quest
                : $"{quest}\n{file.Texts.Carries.Replace("{things}", things, StringComparison.Ordinal)}";
        }
    }

    public string HelpText => message.Words ?? (FindClosed() is null ? file.Texts.Help : file.Texts.Open);

    public void Step(InputState input)
    {
        message.Step();
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));

        if (input.WasPressed("use") && Places.FindNear(Player.Feet, file.WithinTiles) is ChestOrDoor near)
        {
            Open(near);
        }

        // Quests follow what is open and carried, so nothing here tells them about a chest or a door.
        _ = Carried.FollowFacts();
        _ = Quests.Step();
        camera.Follow(Player.Feet, input.ScreenSize);
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, map);

        foreach (ChestOrDoor one in Places.All)
        {
            DrawChestOrDoor(frame, one);
        }

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("carries", ThingWords.Write(Carried.List()));
        state.Add("message", message.Words);
        Quests.ReportState(state);
    }

    private void Open(ChestOrDoor near)
    {
        Opening opening = Places.Open(near.Name);

        // What happens now replaces what was said before.
        message.Clear();
        message.Add(opening.Outcome switch
        {
            OpeningOutcome.Locked => near.Lock.LockedSays ?? "",
            OpeningOutcome.AlreadyOpen => file.Texts.Empty,
            _ when near.IsDoor => file.Texts.Opened,
            _ => file.Texts.Found.Replace("{things}", ThingWords.Write(opening.Things), StringComparison.Ordinal),
        });
        tools.Mixer.PlayEffect(opening.Outcome == OpeningOutcome.Opened ? openSound : lockedSound);
    }

    private ChestOrDoor? FindClosed()
    {
        return Places.FindNear(Player.Feet, file.WithinTiles) is ChestOrDoor near && !Places.IsOpen(near.Name) ? near : null;
    }

    /// <summary>A closed chest is a full block, and an open one is a small one. An open door is gone.</summary>
    private void DrawChestOrDoor(Frame frame, ChestOrDoor one)
    {
        BlockPainter blocks = tools.Blocks;
        bool isOpen = Places.IsOpen(one.Name);

        foreach (TileMark tile in one.Tiles)
        {
            if (!one.IsDoor)
            {
                blocks.DrawThing(frame, tile, blocks.Look.Thing, isOpen ? 0.3f : 0.8f);
            }
            else if (!isOpen)
            {
                blocks.DrawThing(frame, tile, blocks.Look.Door);
            }
        }
    }

    /// <summary>
    /// Plays the map in thought at the start. A key behind its own door, or a quest that can never be done, is then an error with its file.
    /// </summary>
    private static void CheckThatQuestsCanBeDone(FindsFile finds, QuestsFile quests, TileMap map)
    {
        FindsWorld world = new([new WalkArea(QuestFile.FileName, map)], new MarkInArea(QuestFile.FileName, "player"))
        {
            Sources = [.. quests.ListFactRules().Select(rule => new FactSource(rule))],
            Goals = [.. quests.Quests.Select(quest => QuestsFile.GetFinishedFact(quest.Id))],
        };
        FindsCheckResult result = FindsCheck.Walk(finds, world);
        result.ThrowIfWrong();
        quests.ThrowIfWrong(result.Facts);
    }
}
