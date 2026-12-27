using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Walking;

namespace Shvlchck.Games.DeepSett.Fighting;

/// <summary>The numbers that decide how a fight goes.</summary>
/// <param name="Walk">How the hero walks.</param>
/// <param name="Fight">How she fights.</param>
/// <param name="Enemies">How the enemies behave.</param>
internal sealed record RunRules(WalkFeel Walk, FightRules Fight, EnemyRules Enemies)
{
    /// <summary>Gets how far from a campfire she can rest, in tiles.</summary>
    public float RestsWithinTiles { get; init; }

    /// <summary>Gets how far from a villager she can talk, in tiles.</summary>
    public float TalksWithinTiles { get; init; }
}

/// <summary>
/// The hero and the enemies in an area, from the moment when she comes there until she is beaten, and then again. It knows nothing about keys
/// and pictures, and the same random numbers and inputs always give the same run.
/// </summary>
internal sealed class AreaRun
{
    private readonly RunRules rules;
    private readonly RandomNumbers random;
    private readonly StepTimes times;
    private int stepsOfImpactLeft;
    private bool hadEnemies;

    /// <param name="area">The area.</param>
    /// <param name="rules">The numbers.</param>
    /// <param name="random">The random numbers of the game.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    /// <param name="beginning">How she begins, or null for the start of the area with all hits and all enemies.</param>
    public AreaRun(Area area, RunRules rules, RandomNumbers random, int stepsPerSecond, AreaBeginning? beginning = null)
    {
        Area = area;
        this.rules = rules;
        this.random = random;
        times = new StepTimes(stepsPerSecond);
        ReturnsTo = beginning ?? AreaBeginning.AtStartOf(area);
        Begin(ReturnsTo);
    }

    public Area Area { get; }

    /// <summary>Gets or sets how the area starts again after she was beaten. She then has all hits.</summary>
    public AreaBeginning ReturnsTo { get; set; }

    public Hero Hero { get; private set; }

    public EnemyGroup Enemies { get; private set; }

    public SpitGroup Spits { get; private set; }

    /// <summary>Gets what happened. It goes on when the area starts again.</summary>
    public FightEvents Events { get; } = new();

    /// <summary>Gets how many times she was beaten.</summary>
    public int BeatenCount { get; private set; }

    /// <summary>Gets whether everything stood still in the last step, because a blow had landed.</summary>
    public bool StoodStill { get; private set; }

    /// <summary>Gets whether the area started again in the last step.</summary>
    public bool HasStartedAgain { get; private set; }

    /// <summary>Gets whether she rested in the last step.</summary>
    public bool HasRested { get; private set; }

    /// <summary>Gets the villager to whom she began to talk in the last step, or null.</summary>
    public VillagerPlace? TalksTo { get; private set; }

    /// <summary>Gets the villager to whom she can talk now, or null: she is beside one, and nobody is after her.</summary>
    public VillagerPlace? CanTalkTo => HasTime ? Area.FindVillagerNear(Hero.Box, rules.TalksWithinTiles) : null;

    /// <summary>
    /// Gets whether she can rest now: she is beside a campfire, and nobody is after her. The same button is for talking, so a villager
    /// beside her comes first.
    /// </summary>
    public bool CanRest => HasTime && Area.IsCampfireNear(Hero.Box, rules.RestsWithinTiles) && CanTalkTo is null;

    private bool HasTime => Hero.Action == HeroAction.Walk && !Enemies.IsAnyoneAfterHero;

    /// <summary>Gets whether the last enemy is gone, and there was one when she came.</summary>
    public bool AreAllBeaten => hadEnemies && Enemies.All.Count == 0;

    /// <summary>Plays one step.</summary>
    public void Step(in HeroInput input)
    {
        Events.BeginStep();
        HasStartedAgain = false;
        HasRested = false;
        TalksTo = null;
        StoodStill = stepsOfImpactLeft > 0;

        if (StoodStill)
        {
            stepsOfImpactLeft--;
            Hero.Remember(input);
            return;
        }

        if (Hero.IsBeatenForGood)
        {
            StartAgain();
            return;
        }

        Hero.Step(input);
        bool hasBlowLanded = UseBlade();
        Enemies.Step();
        Spits.Step();
        hasBlowLanded |= Enemies.TouchHero();
        hasBlowLanded |= Spits.TouchHero(Hero);

        if (hasBlowLanded)
        {
            stepsOfImpactLeft = times.Count(rules.Fight.SecondsOfImpact);
        }

        if (input.IsUsePressed)
        {
            UseWhatIsNear();
        }
    }

    private void UseWhatIsNear()
    {
        if (CanTalkTo is VillagerPlace villager)
        {
            TalksTo = villager;
            Hero.StopAndLookAt(villager.Tile.Middle);
        }
        else if (CanRest)
        {
            Rest();
        }
    }

    /// <summary>From now on, the area starts again here, and whoever is beaten now stays beaten.</summary>
    private void Rest()
    {
        HasRested = true;
        Hero.Rest();
        ReturnsTo = new AreaBeginning(Hero.Feet, Hero.Walker.Facing) { BeatenHomes = Enemies.ListBeatenHomes() };
    }

    private bool UseBlade()
    {
        if (!Hero.IsBladeHitting)
        {
            return false;
        }

        Spits.SweepAway(Hero.SwingArea);
        return Enemies.TakeBlows(Hero);
    }

    private void StartAgain()
    {
        BeatenCount++;
        HasStartedAgain = true;
        Begin(ReturnsTo with { HitsLeft = null });
        Events.Add(FightEventKind.StartedAgain, Hero.Feet);
    }

    [MemberNotNull(nameof(Hero), nameof(Enemies), nameof(Spits))]
    private void Begin(AreaBeginning beginning)
    {
        stepsOfImpactLeft = 0;
        Hero = new Hero(Area.Map, rules.Walk, rules.Fight, beginning, times, Events);
        Spits = new SpitGroup(rules.Enemies.Toad, Area, times, Events);
        Enemies = new EnemyGroup(rules.Enemies, new EnemySurroundings(Area, Hero, Spits, random, Events, times), beginning.BeatenHomes);
        hadEnemies = Enemies.All.Count > 0;
    }
}
