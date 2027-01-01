// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Fights.InA3dRoom;
using Shvlchck.TileMaps;

namespace Shvlchck.Spaces.Tests.Fights;

/// <summary>Plays the fight in a room with its real data.</summary>
public sealed class RoomFightTests
{
    private const string Name = "fights/in-a-3d-room";

    [Fact]
    public void TheSwordBeatsARedBlock()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        RoomFightSpace space = game.Get<RoomFightSpace>();

        for (int step = 0; step < 4000 && space.BeatenCount == 0; step++)
        {
            Vector2 closest = FindEnemies(space).MinBy(enemy => Vector2.Distance(enemy.Feet, space.Player.Feet))!.Feet;
            string direction = SpaceGames.FindDirection(space.Player.Feet, closest);
            bool strikes = Vector2.Distance(space.Player.Feet, closest) < 1.6f && step % 2 == 0;
            game.Play(strikes ? $"hold {direction} and sword for 1 step" : $"hold {direction} for 1 step");
        }

        Assert.Equal(1, space.BeatenCount);
        Assert.Contains("Beaten: 1", space.TopText);
    }

    /// <summary>The rules know the pillars of the room, although it is drawn in 3D.</summary>
    [Fact]
    public void APillarStopsThePlayer()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        RoomFightSpace space = game.Get<RoomFightSpace>();
        TileMark pillar = space.Map.FindMarks("pillar").First(mark => mark.Middle.X > space.Player.Feet.X && mark.Middle.Y > space.Player.Feet.Y);

        for (int step = 0; step < 200; step++)
        {
            // First to the height of the pillar, then against it.
            float up = pillar.Middle.Y - 0.3f - space.Player.Feet.Y;
            game.Play(MathF.Abs(up) > 0.15f ? $"hold {(up > 0f ? "move-up" : "move-down")} for 1 step" : "hold move-right for 1 step");
        }

        Assert.True(space.Player.Feet.X < pillar.Column, $"The player is at {space.Player.Feet}.");
    }

    private static Fighter[] FindEnemies(RoomFightSpace space)
    {
        return [.. space.Fight.Fighters.ToArray().Where(fighter => fighter.Side == FightSide.Enemies && !fighter.IsBeaten)];
    }
}
