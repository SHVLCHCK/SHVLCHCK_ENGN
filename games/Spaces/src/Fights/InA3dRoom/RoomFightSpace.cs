// 270101_code
// 261231_documentation
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Fights.InA3dRoom;

/// <summary>
/// The fight from above in a room in 3D. The rules are as flat as before and know nothing of the third direction, which is only in the picture.
/// </summary>
internal sealed class RoomFightSpace : ISpace, IDisposable
{
    /// <summary>The attacks of the player. Each one is an action in <c>input.json</c> and a move in <c>placeholder_moves.json</c>.</summary>
    private static readonly string[] Attacks = ["sword", "arrow", "fireball", "lightning"];

    private readonly SpaceTools tools;
    private readonly RoomFightFile file;
    private readonly MovesFile moves;
    private readonly EnemiesFile kinds;
    private readonly EnemyHomes homes;
    private readonly ShownRoom room;
    private readonly RoomFightPainter painter;
    private readonly FightSounds sounds;
    private readonly Sound explosionSound;
    private Walker walker;

    public RoomFightSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(RoomFightFile.FileName, RoomFightFile.Format);
        moves = MovesFile.Load(tools.Data, RoomFightFile.MovesFileName);
        kinds = EnemiesFile.Load(tools.Data, RoomFightFile.EnemiesFileName, moves);
        Map = TileMap.LoadFromAbove(tools.Data, RoomFightFile.FileName, file.Map);
        homes = new EnemyHomes(file.Homes, Map, tools.StepsPerSecond);
        BeginFight();

        room = tools.Rooms.CreateRoom(Map, Player.Feet);
        painter = new RoomFightPainter(file, tools.Blocks.Look, room);
        sounds = new FightSounds(tools.Data, file.Sounds, tools.Mixer);
        explosionSound = Sound.Load(tools.Data, file.ExplosionSound);
    }

    public TileMap Map { get; }

    public Fight Fight { get; private set; }

    public Fighter Player { get; private set; }

    public EnemyGroup Enemies { get; private set; }

    public int BeatenCount { get; private set; }

    public string TopText => file.TopText.Fill(("beaten", BeatenCount));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        Vector2 way = input.GetDirection("move-left", "move-right", "move-down", "move-up");
        Listen(input, way);

        // A new fight has to come before its first step begins.
        if (Player.IsGone)
        {
            BeginFight();
        }

        // After a hit everybody stands still for a moment. The wishes above still count.
        if (!Fight.BeginStep())
        {
            return;
        }

        MovePlayer(way);
        homes.Step(Enemies, Player.Feet);
        Enemies.Step(Player);
        Fight.EndStep();
        painter.Step(Fight, Enemies, Map);
        room.Follow(Player.Feet, 1f / tools.StepsPerSecond);
        FollowEvents();
    }

    public void Draw(Frame frame, float blend)
    {
        painter.Draw(frame, Map, Fight, Player, Enemies, Fight.IsFrozen ? 1f : blend);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("health", Player.Health);
        state.Add("beaten", BeatenCount);
        Fight.ReportState(state.AddGroup("fight"));
        Enemies.ReportState(state.AddGroup("enemies"));
    }

    public void Dispose()
    {
        room.Dispose();
    }

    /// <summary>Begins from the start, also after the player was beaten. A new fight has nothing old left in it.</summary>
    [MemberNotNull(nameof(Fight), nameof(Enemies), nameof(Player), nameof(walker))]
    private void BeginFight()
    {
        // The fight asks the map, so that nothing hits through a wall.
        Fight = new Fight(tools.StepsPerSecond, Map.IsLineFree);
        Enemies = new EnemyGroup(Fight, kinds, Map, tools.Random, tools.StepsPerSecond);
        Vector2 feet = Map.FindTile("player", RoomFightFile.FileName).BottomCenter;
        Vector2 body = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        walker = new Walker(Map, file.Player, feet, tools.StepsPerSecond);
        Player = Fight.Add(FightSide.Players, file.Fighter, moves, body, feet, "player");
        homes.FillAll(Enemies);
        BeatenCount = 0;
    }

    /// <summary>The fight remembers a wish for a moment, so that a key that is pressed a little too early still counts.</summary>
    private void Listen(InputState input, Vector2 way)
    {
        if (way != Vector2.Zero)
        {
            Player.TurnTo(way);
        }

        foreach (string attack in Attacks)
        {
            if (input.WasPressed(attack))
            {
                Player.Wish(attack);
            }
        }
    }

    private void MovePlayer(Vector2 way)
    {
        if (Player.IsCarried)
        {
            // A hit pushes the player. The walker still stops at walls.
            walker.Glide(Player.Velocity);
        }
        else
        {
            walker.StepWithoutTurning(way, Player.SpeedShare);
        }

        Player.MoveTo(walker.Feet);
    }

    private void FollowEvents()
    {
        sounds.Play(Fight, Player);

        foreach (FightEvent happened in Fight.Events)
        {
            if (happened.Kind == FightEventKind.Beaten && happened.Fighter != Player)
            {
                BeatenCount++;
            }
            else if (happened.Kind == FightEventKind.CloudLeft)
            {
                tools.Mixer.PlayEffect(explosionSound);
            }
        }
    }
}
