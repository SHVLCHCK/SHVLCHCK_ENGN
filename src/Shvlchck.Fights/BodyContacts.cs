// 261230_code
// 261230_documentation
namespace Shvlchck.Fights;

/// <summary>Finds out who touches whom, and who falls on top of somebody.</summary>
internal sealed class BodyContacts(Fight fight, FightGround ground, List<PendingHit> hits, int stepsPerSecond)
{
    /// <summary>
    /// How far the feet can have been below the top of somebody and still be above, in tiles. Without it, jumping on something that comes up
    /// at the same time would fail.
    /// </summary>
    private const float TilesBelowTop = 0.35f;

    /// <summary>How long somebody whose touch has hurt does not hurt again. Whoever is not safe after a hit would be hurt in each step.</summary>
    private const float SecondsBetweenTouches = 0.5f;

    /// <summary>Whether anybody ever came who can touch or jump. Without, a crowd pays nothing for it.</summary>
    private bool areThereAny;

    public void NoteSettings(FighterSettings settings)
    {
        areThereAny |= settings.Touch is not null || settings.JumpsOn is not null;
    }

    public void Step(List<Fighter> fighters)
    {
        if (!areThereAny)
        {
            return;
        }

        foreach (Fighter fighter in fighters)
        {
            if (fighter.Settings.JumpsOn is JumpOnTop jumpsOn && !fighter.IsBeaten && !fighter.IsGone)
            {
                FindJumpedOn(fighter, jumpsOn);
            }
        }

        // Only now, because whoever jumps on somebody does not touch them.
        foreach (Fighter fighter in fighters)
        {
            if (fighter.Settings.Touch is FightTouch touch && fighter.CanTouch)
            {
                FindTouched(fighter, touch);
            }
        }
    }

    private void FindJumpedOn(Fighter jumper, JumpOnTop jumpsOn)
    {
        jumper.ForgetThoseLeft();

        if (!jumper.ComesDown)
        {
            return;
        }

        foreach (Fighter target in ground.FindNear(jumper.Rectangle))
        {
            if (target.Side != jumper.Side
                && target.Settings.CanBeJumpedOn == true
                && target.Rectangle.Overlaps(jumper.Rectangle)
                && jumper.PreviousFeet.Y >= target.PreviousFeet.Y + target.Body.Y - TilesBelowTop)
            {
                JumpOn(jumper, target, jumpsOn);
            }
        }
    }

    private void JumpOn(Fighter jumper, Fighter target, JumpOnTop jumpsOn)
    {
        jumper.Bounce(jumpsOn.BounceTilesHigh, from: target);
        fight.Note(new FightEvent(FightEventKind.JumpedOn, target, jumper, null, 0, target.Rectangle.FindNearest(jumper.Feet)));

        if (target.CanBeHit)
        {
            hits.Add(new PendingHit(jumper, target, jumpsOn.Blow, Move: null, Thing: null, jumper.Feet, new(0f, -1f)));
        }
        else if (target.IsClosed)
        {
            fight.Note(new FightEvent(FightEventKind.Blocked, target, jumper, null, 0, target.Rectangle.FindNearest(jumper.Feet)));
        }
    }

    private void FindTouched(Fighter toucher, FightTouch touch)
    {
        foreach (Fighter target in ground.FindNear(toucher.Rectangle))
        {
            if (target.Side != toucher.Side
                && target.CanBeHit
                && !target.HasBouncedOff(toucher)
                && target.Rectangle.Overlaps(toucher.Rectangle))
            {
                hits.Add(new PendingHit(
                    toucher,
                    target,
                    touch.Blow,
                    Move: null,
                    Thing: null,
                    toucher.Middle,
                    FightGround.FindDirection(toucher.Middle, target.Middle, otherwise: toucher.Aim)));
                toucher.RestFromTouching((int)MathF.Round(SecondsBetweenTouches * stepsPerSecond));
            }
        }
    }
}
