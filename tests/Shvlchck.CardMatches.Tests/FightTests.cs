// 270102_code
// 270102_documentation
using static Shvlchck.CardMatches.Tests.TestCards;

namespace Shvlchck.CardMatches.Tests;

public sealed class FightTests
{
    private readonly TestMatch game = new();

    [Fact]
    public void WhoeverIsNotBlockedHitsThePlayer()
    {
        int wolf = game.PutOnTable(0, "wolf");
        int bear = game.PutOnTable(0, "bear");
        game.Fight([wolf, bear]);

        Assert.Equal(14, game.LifeOfDefender);
        Assert.True(game.Look(wolf).IsExhausted);
        Assert.False(game.Look(wolf).IsAttacking);
        Assert.Equal(MatchPhase.Turn, game.Match.Phase);
        Assert.Equal(MatchRefusal.AttackedAlready, game.Match.Check(MatchChoice.Attack(bear)));
    }

    [Fact]
    public void AnAttackerAndItsBlockerHurtEachOther()
    {
        int bear = game.PutOnTable(0, "bear");
        int wolf = game.PutOnTable(1, "wolf");
        game.Fight(bear, wolf);

        Assert.True(game.IsInGraveyard(wolf, side: 1));
        Assert.Equal((2, 2), (game.Look(bear).Damage, game.Look(bear).HealthLeft));
        Assert.Equal(20, game.LifeOfDefender);
        game.Do(MatchChoice.EndTurn());
        Assert.Equal(0, game.Look(bear).Damage);
    }

    [Fact]
    public void BlockersTakeTheDamageInTheirOrder()
    {
        int giant = game.PutOnTable(0, "giant");
        int wolf = game.PutOnTable(1, "wolf");
        int bear = game.PutOnTable(1, "bear");
        int wall = game.PutOnTable(1, "wall");
        game.Fight(giant, bear, wolf, wall);

        Assert.True(game.IsInGraveyard(bear, side: 1));
        Assert.True(game.IsInGraveyard(wolf, side: 1));
        Assert.Equal(0, game.Look(wall).Damage);
        Assert.True(game.IsInGraveyard(giant, side: 0));
    }

    [Fact]
    public void TheLastBlockerGetsEverythingThatIsLeft()
    {
        int giant = game.PutOnTable(0, "giant");
        int mouse = game.PutOnTable(1, "mouse");
        int wolf = game.PutOnTable(1, "wolf");
        game.Fight(giant, mouse, wolf);

        Assert.Equal([1, 5], game.GetEvents().Where(happened => happened.Other == giant && happened.Kind == MatchEventKind.CardDamaged).Select(hit => hit.Amount));
        Assert.Equal(20, game.LifeOfDefender);
    }

    [Fact]
    public void OnlyFlyersAndArchersBlockAFlyer()
    {
        int hawk = game.PutOnTable(0, "hawk");
        int wolf = game.PutOnTable(1, "wolf");
        int hunter = game.PutOnTable(1, "hunter");
        int bat = game.PutOnTable(1, "bat");
        game.Do(MatchChoice.Attack(hawk));

        Assert.Equal(MatchRefusal.AttackerFlies, game.Match.Check(MatchChoice.Block(new MatchBlock(wolf, hawk))));
        Assert.Equal(MatchRefusal.None, game.Match.Check(MatchChoice.Block(new MatchBlock(hunter, hawk), new MatchBlock(bat, hawk))));
        List<int> blockers = [];
        game.Match.ListBlockers(hawk, blockers);
        Assert.Equal([hunter, bat], blockers);
    }

    [Fact]
    public void NobodyIsAskedWhenNobodyCanBlock()
    {
        int shadow = game.PutOnTable(0, "shadow");
        _ = game.PutOnTable(1, "bear");
        int exhausted = game.PutOnTable(1, "hawk");
        game.State.Cards[exhausted].Set(CardMarks.IsExhausted, true);
        game.Do(MatchChoice.Attack(shadow, game.PutOnTable(0, "hawk")));

        Assert.Equal(MatchPhase.Turn, game.Match.Phase);
        Assert.Equal(17, game.LifeOfDefender);
    }

    [Fact]
    public void WrongBlocksAreRefused()
    {
        int wolf = game.PutOnTable(0, "wolf");
        int shadow = game.PutOnTable(0, "shadow");
        int resting = game.PutOnTable(0, "bear");
        int blocker = game.PutOnTable(1, "bear");
        int tool = game.PutOnTable(1, "lantern");
        int tired = game.PutOnTable(1, "wolf");
        game.State.Cards[tired].Set(CardMarks.IsExhausted, true);
        Assert.Equal(MatchRefusal.NotNow, game.Match.Check(MatchChoice.Block()));
        game.Do(MatchChoice.Attack(wolf, shadow));

        Assert.Equal(MatchRefusal.CannotBeBlocked, CheckBlock(blocker, shadow));
        Assert.Equal(MatchRefusal.DoesNotAttack, CheckBlock(blocker, resting));
        Assert.Equal(MatchRefusal.DoesNotFight, CheckBlock(tool, wolf));
        Assert.Equal(MatchRefusal.IsExhausted, CheckBlock(tired, wolf));
        Assert.Equal(MatchRefusal.NotOnOwnTable, CheckBlock(resting, wolf));
        Assert.Equal(MatchRefusal.NotOnOwnTable, CheckBlock(-1, wolf));
        Assert.Equal(MatchRefusal.ChosenTwice, game.Match.Check(MatchChoice.Block(new MatchBlock(blocker, wolf), new MatchBlock(blocker, wolf))));
        Assert.Equal(MatchRefusal.NotNow, game.Match.Check(MatchChoice.EndTurn()));
        game.Do(MatchChoice.Block());
        Assert.Equal(17, game.LifeOfDefender);
    }

    [Fact]
    public void WrongAttackersAreRefused()
    {
        int wolf = game.PutOnTable(0, "wolf");
        int wall = game.PutOnTable(0, "wall");
        int tool = game.PutOnTable(0, "lantern");
        int frozen = game.PutOnTable(0, "bear");
        int tired = game.PutOnTable(0, "hawk");
        int late = game.PutOnTable(0, "giant");
        int fast = game.PutOnTable(0, "hound");
        int other = game.PutOnTable(1, "wolf");
        game.Match.Table.Freeze(frozen);
        game.State.Cards[tired].Set(CardMarks.IsExhausted, true);
        game.State.Cards[late].EnteredTurn = game.Match.Turn;
        game.State.Cards[fast].EnteredTurn = game.Match.Turn;

        Assert.Equal(MatchRefusal.HasNoAttack, game.Match.Check(MatchChoice.Attack(wall)));
        Assert.Equal(MatchRefusal.DoesNotFight, game.Match.Check(MatchChoice.Attack(tool)));
        Assert.Equal(MatchRefusal.IsFrozen, game.Match.Check(MatchChoice.Attack(frozen)));
        Assert.Equal(MatchRefusal.IsExhausted, game.Match.Check(MatchChoice.Attack(tired)));
        Assert.Equal(MatchRefusal.CameThisTurn, game.Match.Check(MatchChoice.Attack(late)));
        Assert.Equal(MatchRefusal.NotOnOwnTable, game.Match.Check(MatchChoice.Attack(other)));
        Assert.Equal(MatchRefusal.NotOnOwnTable, game.Match.Check(MatchChoice.Attack(9999)));
        Assert.Equal(MatchRefusal.ChosenTwice, game.Match.Check(MatchChoice.Attack(wolf, wolf)));
        List<int> attackers = [];
        game.Match.ListAttackers(attackers);
        Assert.Equal([wolf, fast], attackers);
    }

    [Fact]
    public void AnAttackWithNobodyGivesTheAttackUp()
    {
        int wolf = game.PutOnTable(0, "wolf");
        game.Do(MatchChoice.Attack());

        Assert.Equal(MatchPhase.Turn, game.Match.Phase);
        Assert.Equal(MatchRefusal.AttackedAlready, game.Match.Check(MatchChoice.Attack(wolf)));
    }

    [Theory]
    [InlineData(false, 20)]
    [InlineData(true, 19)]
    public void OnlyTheRestOfAPiercingAttackerHitsThePlayer(bool pierces, int life)
    {
        int attacker = pierces ? game.PutOnTable(0, "bear", CardKeyword.Pierces) : game.PutOnTable(0, "bear");
        int wolf = game.PutOnTable(1, "wolf");
        int mouse = game.PutOnTable(1, "mouse");
        game.Fight(attacker, wolf, mouse);

        Assert.True(game.IsInGraveyard(wolf, side: 1));
        Assert.True(game.IsInGraveyard(mouse, side: 1));
        Assert.Equal(life, game.LifeOfDefender);
    }

    [Fact]
    public void APiercingAttackerCountsTheArmor()
    {
        int boar = game.PutOnTable(0, "boar");
        int armored = game.PutOnTable(1, "wolf", CardKeyword.Armored);
        game.Fight(boar, armored);

        Assert.True(game.IsInGraveyard(armored, side: 1));
        Assert.Equal(19, game.LifeOfDefender);
    }

    [Fact]
    public void DamageHealsThePlayerOfALeechAlsoWhenItBlocks()
    {
        int attacker = game.PutOnTable(0, "bear", CardKeyword.HealsPlayer);
        int bat = game.PutOnTable(1, "bat");
        game.Fight(attacker, bat);

        Assert.Equal((24, 22), (game.LifeOfAttacker, game.LifeOfDefender));
    }

    [Fact]
    public void AnyDamageOfAPoisonousCardDestroys()
    {
        int snake = game.PutOnTable(0, "snake");
        int giant = game.PutOnTable(1, "giant");
        game.Fight(snake, giant);

        Assert.True(game.IsInGraveyard(giant, side: 1));
        Assert.True(game.IsInGraveyard(snake, side: 0));
    }

    [Fact]
    public void PoisonNeedsToGetThroughTheArmor()
    {
        int snake = game.PutOnTable(0, "snake");
        int turtle = game.PutOnTable(1, "turtle");
        game.Fight(snake, turtle);

        Assert.True(game.IsOnTable(turtle));
        Assert.Equal(0, game.Look(turtle).Damage);
    }

    /// <summary>The armor stops 1 damage, so a blocker with armor needs 2, and each of the others 1.</summary>
    [Fact]
    public void APoisonousAttackerThinksOfTheArmorOfABlocker()
    {
        int attacker = game.PutOnTable(0, "bear", CardKeyword.Deadly);
        int turtle = game.PutOnTable(1, "turtle");
        int giant = game.PutOnTable(1, "giant");
        int wolf = game.PutOnTable(1, "wolf");
        game.Fight(attacker, turtle, giant, wolf);

        Assert.All([turtle, giant, wolf], blocker => Assert.True(game.IsInGraveyard(blocker, side: 1)));
    }

    [Fact]
    public void APoisonousAttackerThatPiercesKeepsWhatTheArmorDoesNotNeed()
    {
        int attacker = game.PutOnTable(0, "bear", CardKeyword.Deadly, CardKeyword.Pierces);
        int turtle = game.PutOnTable(1, "turtle");
        game.Fight(attacker, turtle);

        Assert.True(game.IsInGraveyard(turtle, side: 1));
        Assert.Equal(18, game.LifeOfDefender);
    }

    [Fact]
    public void WhoStrikesFirstIsNotHurtByTheDead()
    {
        int fencer = game.PutOnTable(0, "fencer");
        int boar = game.PutOnTable(1, "boar");
        game.Fight(fencer, boar);

        Assert.True(game.IsInGraveyard(boar, side: 1));
        Assert.Equal(0, game.Look(fencer).Damage);
    }

    [Fact]
    public void TwoWhoStrikeFirstHitAtTheSameTime()
    {
        int fencer = game.PutOnTable(0, "fencer");
        int other = game.PutOnTable(1, "fencer");
        game.Fight(fencer, other);

        Assert.True(game.IsInGraveyard(fencer, side: 0));
        Assert.True(game.IsInGraveyard(other, side: 1));
    }

    [Theory]
    [InlineData("juggler", false, 16)]
    [InlineData("juggler", true, 16)]
    [InlineData("fencer", false, 17)]
    public void StrikingTwiceIsInBothRounds(string name, bool alsoFirst, int life)
    {
        int attacker = alsoFirst ? game.PutOnTable(0, name, CardKeyword.StrikesFirst) : game.PutOnTable(0, name);
        game.Fight(attacker);

        Assert.Equal(life, game.LifeOfDefender);
    }

    [Theory]
    [InlineData(false, 20)]
    [InlineData(true, 18)]
    public void WhoeverWasBlockedHitsNoPlayerWhenTheBlockerIsGone(bool pierces, int life)
    {
        int juggler = pierces ? game.PutOnTable(0, "juggler", CardKeyword.Pierces) : game.PutOnTable(0, "juggler");
        int wolf = game.PutOnTable(1, "wolf");
        game.Fight(juggler, wolf);

        Assert.True(game.IsInGraveyard(wolf, side: 1));
        Assert.Equal(0, game.Look(juggler).Damage);
        Assert.Equal(life, game.LifeOfDefender);
    }

    /// <summary>The blocker strikes first, and the card that it hit takes it over. So they are on the same side when the others strike.</summary>
    [Fact]
    public void ABlockerThatChangesSidesLeavesTheFight()
    {
        TestMatch game = new(Creature("thief", When("damaged", Do("takeOver", "allEnemies")), attack: 5, health: 5) + "," + Creature("guard", attack: 1, health: 2));
        int thief = game.PutOnTable(0, "thief");
        int guard = game.PutOnTable(1, "guard", CardKeyword.StrikesFirst);
        game.Fight(thief, guard);

        Assert.Equal(["thief", "guard"], game.GetNames(0));
        Assert.Equal(0, game.Look(guard).Damage);
        Assert.Equal(20, game.LifeOfDefender);
    }

    [Fact]
    public void AStubbornCardSurvivesOnceInEachTurn()
    {
        int troll = game.PutOnTable(1, "troll");
        int giant = game.PutOnTable(0, "giant");
        game.Fight(giant, troll);

        Assert.Equal((0, true), (game.Look(troll).Damage, game.Look(troll).IsExhausted));
        Assert.Contains(game.GetEvents(), happened => happened.Kind == MatchEventKind.Survived && happened.Card == troll);
        game.Match.Table.Destroy(troll);
        Assert.True(game.IsInGraveyard(troll, side: 1));
    }

    [Fact]
    public void AStubbornCardSurvivesPoisonAndCanDoItAgainInTheNextTurn()
    {
        int troll = game.PutOnTable(1, "troll");
        int snake = game.PutOnTable(0, "snake");
        game.Fight(snake, troll);

        Assert.True(game.IsOnTable(troll));
        Assert.Equal(0, game.Look(troll).Damage);
        game.Do(MatchChoice.EndTurn());
        game.Match.Table.Destroy(troll);
        Assert.True(game.IsOnTable(troll));
    }

    [Fact]
    public void NobodySurvivesWithoutHealthOrAsASacrifice()
    {
        int weak = game.PutOnTable(1, "troll");
        int given = game.PutOnTable(1, "troll");
        game.State.Cards[weak].HealthThisTurn = -3;
        game.Match.Table.Destroy(given, isSacrifice: true);
        game.Match.Table.Settle();

        Assert.True(game.IsInGraveyard(weak, side: 1));
        Assert.True(game.IsInGraveyard(given, side: 1));
    }

    [Fact]
    public void AShieldStopsTheFirstDamageOfATurn()
    {
        int monk = game.PutOnTable(1, "monk");
        int bear = game.PutOnTable(0, "bear");
        Assert.Equal(0, game.Match.Table.DealDamage(bear, monk, 2));
        Assert.True(game.Look(monk).HasUsedShield);
        Assert.Equal(2, game.Match.Table.DealDamage(bear, monk, 2));
        game.Do(MatchChoice.EndTurn());
        Assert.Equal(0, game.Match.Table.DealDamage(bear, monk, 2));
    }

    [Fact]
    public void ArmorThatStopsEverythingSavesTheShield()
    {
        int monk = game.PutOnTable(1, "monk", CardKeyword.Armored);
        int bear = game.PutOnTable(0, "bear");

        Assert.Equal(0, game.Match.Table.DealDamage(bear, monk, 1));
        Assert.False(game.Look(monk).HasUsedShield);
        Assert.Equal(0, game.Match.Table.DealDamage(bear, monk, 3));
        Assert.True(game.Look(monk).HasUsedShield);
        Assert.Equal(1, game.Match.Table.DealDamage(bear, monk, 2));
    }

    [Fact]
    public void AReactionCanBePlayedBeforeTheBlocks()
    {
        int wolf = game.PutOnTable(0, "wolf");
        int blocker = game.PutOnTable(1, "wall");
        game.PutShards(1, "mouse", 2);
        int[] fogs = [game.PutInHand(1, "fog"), game.PutInHand(1, "fog")];
        int trick = game.PutInHand(1, "feast");
        game.Do(MatchChoice.Attack(wolf));

        Assert.Equal((MatchPhase.Reaction, 1), (game.Match.Phase, game.Match.Chooser));
        Assert.Equal(MatchRefusal.OnlyInOwnTurn, game.Match.Check(MatchChoice.Play(trick)));
        Assert.Equal(MatchRefusal.NotNow, game.Match.Check(MatchChoice.PutShard(trick)));
        game.Do(MatchChoice.Play(fogs[0]));
        Assert.Equal(MatchPhase.Reaction, game.Match.Phase);
        game.Do(MatchChoice.StopReacting());
        Assert.Equal(MatchPhase.Block, game.Match.Phase);
        Assert.Equal(MatchRefusal.NotNow, game.Match.Check(MatchChoice.Play(fogs[1])));
        game.Do(MatchChoice.Block(new MatchBlock(blocker, wolf)));
        Assert.Equal(20, game.LifeOfDefender);
    }

    [Fact]
    public void NobodyIsAskedForAReactionThatCannotBePaid()
    {
        int wolf = game.PutOnTable(0, "wolf");
        _ = game.PutInHand(1, "fog");
        game.PutShards(1, "giant", 1);
        game.Do(MatchChoice.Attack(wolf));

        Assert.Equal(MatchPhase.Turn, game.Match.Phase);
    }

    [Fact]
    public void AReactionIsNotForTheOwnTurn()
    {
        int fog = game.PutInHand(0, "fog");
        game.PutShards(0, "mouse", 2);
        Assert.Equal(MatchRefusal.OnlyWhenAttacked, game.Match.Check(MatchChoice.Play(fog)));
    }

    /// <summary>The first hit ends the match, so a later one that would have healed the other player comes too late.</summary>
    [Fact]
    public void TheMatchEndsWithTheHitThatTakesTheLastLife()
    {
        int wolf = game.PutOnTable(0, "wolf");
        int bear = game.PutOnTable(0, "bear");
        game.State.Sides[1].Life = 2;
        game.Fight([wolf, bear]);

        Assert.Equal((MatchEnd.NoLife, 0), (game.Match.End, game.Match.Winner));
        Assert.Equal(0, game.LifeOfDefender);
        Assert.Equal(MatchRefusal.MatchIsOver, game.Match.Check(MatchChoice.EndTurn()));
        Assert.Empty(game.Match.ListChoices());
        Assert.Equal(MatchEventKind.MatchEnded, game.GetEvents()[^1].Kind);
    }

    private MatchRefusal CheckBlock(int blocker, int attacker)
    {
        return game.Match.Check(MatchChoice.Block(new MatchBlock(blocker, attacker)));
    }
}
