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
using Shvlchck.Platforming;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.Fights.FromTheSide;

/// <summary>The player runs, jumps and fights with the same four attacks as from above. The picture shows everything from the side.</summary>
internal sealed class FightFromTheSideSpace : ISpace
{
    /// <summary>The attacks of the player. Each one is an action in <c>input.json</c> and a move in <c>placeholder_moves.json</c>.</summary>
    private static readonly string[] Attacks = ["sword", "arrow", "fireball", "lightning"];

    private readonly SpaceTools tools;
    private readonly FightFromTheSideFile file;
    private readonly PlatformerSettings feel;
    private readonly MovesFile moves;
    private readonly EnemiesFile kinds;
    private readonly EnemyHomes homes;
    private readonly LevelCamera camera;
    private readonly FightPainter painter;
    private readonly FightSounds sounds;
    private readonly Sound jumpSound;
    private readonly Sound explosionSound;

    public FightFromTheSideSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(FightFromTheSideFile.FileName, FightFromTheSideFile.Format);
        feel = PlatformerSettings.Load(tools.Data, FightFromTheSideFile.FeelFileName, tools.StepsPerSecond);
        moves = MovesFile.Load(tools.Data, FightFromTheSideFile.MovesFileName);
        kinds = EnemiesFile.Load(tools.Data, FightFromTheSideFile.EnemiesFileName, moves);
        Map = TileMap.Load(tools.Data, FightFromTheSideFile.FileName, file.Map);
        homes = new EnemyHomes(file.Homes, Map, tools.StepsPerSecond);
        BeginFight();

        camera = file.View.CreateCamera(Map.Size, Player.Feet, tools.StepsPerSecond);
        painter = new FightPainter(tools.Blocks, file.ShotLineTiles, tools.ShowsBoxes);
        sounds = new FightSounds(tools.Data, file.Sounds, tools.Mixer);
        jumpSound = Sound.Load(tools.Data, file.JumpSound);
        explosionSound = Sound.Load(tools.Data, file.ExplosionSound);
    }

    public TileMap Map { get; }

    public Fight Fight { get; private set; }

    /// <summary>What the fight knows about the player.</summary>
    public Fighter Player { get; private set; }

    /// <summary>The body of the player, which runs, jumps and falls.</summary>
    public PlatformerCharacter Character { get; private set; }

    public EnemyGroup Enemies { get; private set; }

    public int BeatenCount { get; private set; }

    public string TopText => file.TopText.Fill(("beaten", BeatenCount));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        PlatformerInput movement = new(
            input.GetStrength("move-right") - input.GetStrength("move-left"),
            input.WasPressed("jump"),
            input.IsDown("jump"),
            input.GetStrength("move-down"));
        Listen(input, movement);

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

        MovePlayer(movement);
        homes.Step(Enemies, Player.Feet);
        Enemies.Step(Player);
        Fight.EndStep();
        camera.Follow(Player.Feet, input.ScreenSize, Character.IsOnGround);
        FollowEvents();
    }

    public void Draw(Frame frame, float blend)
    {
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        painter.Draw(frame, Map, Fight, Player, Enemies, Fight.IsFrozen ? 1f : blend);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("isOnGround", Character.IsOnGround);
        state.Add("health", Player.Health);
        state.Add("beaten", BeatenCount);
        Fight.ReportState(state.AddGroup("fight"));
        Enemies.ReportState(state.AddGroup("enemies"));
    }

    /// <summary>Begins from the start, also after the player was beaten. A new fight has nothing old left in it.</summary>
    [MemberNotNull(nameof(Fight), nameof(Enemies), nameof(Player), nameof(Character))]
    private void BeginFight()
    {
        // Seen from the side, everybody stands on the ground, and a push goes only to the left or right.
        Fight = new Fight(tools.StepsPerSecond, Map.IsLineFree, isSeenFromTheSide: true);
        Enemies = new EnemyGroup(Fight, kinds, Map, tools.Random, tools.StepsPerSecond);
        Vector2 feet = Map.FindTile("player", FightFromTheSideFile.FileName).BottomCenter;
        Character = new PlatformerCharacter(Map, feel, feet, tools.StepsPerSecond);
        Player = Fight.Add(
            FightSide.Players, file.Fighter, moves, new Vector2(feel.Box.TilesWide, feel.Box.TilesHigh), feet, "player");
        Player.TurnTo(Vector2.UnitX);
        homes.FillAll(Enemies);
        BeatenCount = 0;
    }

    private void Listen(InputState input, in PlatformerInput movement)
    {
        if (movement.Direction != 0f)
        {
            Player.TurnTo(new Vector2(MathF.Sign(movement.Direction), 0f));
        }

        foreach (string attack in Attacks)
        {
            // From above, the key for jumping strikes with the sword. Here it only jumps.
            if (input.WasPressed(attack) && !(attack == "sword" && input.WasPressed("jump")))
            {
                Player.Wish(attack);
            }
        }
    }

    private void MovePlayer(in PlatformerInput movement)
    {
        if (Player.IsCarried)
        {
            // A hit pushes the player, who still falls and stops at walls.
            Character.Glide(Player.Velocity);
        }
        else
        {
            Character.Step(Player.IsDazed || Player.IsBeaten ? default : movement, Player.SpeedShare);
        }

        // The fight has to know whether somebody is in the air, because enemies can only reach what is near them.
        Player.MoveTo(Character.Feet, Character.IsOnGround);
    }

    private void FollowEvents()
    {
        sounds.Play(Fight, Player);

        if (Character.HasJumped)
        {
            tools.Mixer.PlayEffect(jumpSound);
        }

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
