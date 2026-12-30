// 261230_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>Writes a fight into the state of a game, for somebody who cannot see the picture.</summary>
internal static class FightReport
{
    public static void Write(Fight fight, GameState state)
    {
        state.Add("isFrozen", fight.IsFrozen);
        state.AddList("fighters", fight.Fighters.ToArray(), (group, fighter) => WriteFighter(group, fighter, fight.IsSeenFromTheSide));
        state.AddList("shots", fight.Shots.ToArray(), WriteShot);
        state.AddList("clouds", fight.Clouds.ToArray(), WriteCloud);
    }

    private static void WriteFighter(GameState state, Fighter fighter, bool isSeenFromTheSide)
    {
        state.Add("number", fighter.Number);
        state.Add("name", fighter.Name);
        state.Add("side", fighter.Side);
        state.Add("feet", fighter.Feet);
        state.Add("aim", fighter.Aim);
        state.Add("health", fighter.Health);
        state.Add("doing", Describe(fighter));
        state.Add("move", fighter.Move);
        state.Add("partProgress", fighter.PartProgress);
        state.Add("isSafe", fighter.IsSafe);

        if (isSeenFromTheSide)
        {
            state.Add("isOnGround", fighter.IsOnGround);
        }
    }

    private static string Describe(Fighter fighter)
    {
        return fighter switch
        {
            { IsBeaten: true } => "beaten",
            { IsDazed: true } => "dazed",
            { Part: WindUpPart } => "windUp",
            { Part: WarnPart } => "warn",
            { Part: StrikePart } => "strike",
            { Part: DashPart } => "dash",
            { Part: JumpPart } => "jump",
            { Part: ShootPart } => "shoot",
            { Part: LeavePart } => "leave",
            { Part: RestPart } => "rest",
            _ => "free",
        };
    }

    private static void WriteShot(GameState state, Shot shot)
    {
        state.Add("name", shot.Name);
        state.Add("owner", shot.Owner.Number);
        state.Add("place", shot.Place);
        state.Add("direction", shot.Direction);
    }

    private static void WriteCloud(GameState state, Cloud cloud)
    {
        state.Add("name", cloud.Name);
        state.Add("owner", cloud.Owner.Number);
        state.Add("place", cloud.Place);
        state.Add("growth", cloud.Growth);
        state.Add("timeLeft", cloud.TimeLeft);
    }
}
