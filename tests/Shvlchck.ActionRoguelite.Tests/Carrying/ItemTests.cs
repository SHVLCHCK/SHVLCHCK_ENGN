// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.ActionRoguelite.Tests.Upgrades;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Numbers;
using Shvlchck.Games.ActionRoguelite.Upgrades;

namespace Shvlchck.ActionRoguelite.Tests.Carrying;

/// <summary>Every thing that she can wear does what its sentence says, in the room and not only in the numbers.</summary>
public sealed class ItemTests
{
    private const string NothingWorn = "";
    private static readonly Vector2 Place = TestRoom.OpenPlace;

    /// <summary>The numbers that each thing changes, up (+) or down (-). A sentence that promises more or less than this would be wrong.</summary>
    [Theory]
    [InlineData("candle-helmet", "+sees-walls")]
    [InlineData("cooking-pot", "-speed +more-hearts")]
    [InlineData("beekeeper-hat", "+apron-bees +jar-bees")]
    [InlineData("red-hat", "-swing-time -more-hearts")]
    [InlineData("rolling-boots", "-speed +roll")]
    [InlineData("felt-slippers", "-push +speed")]
    [InlineData("hobnailed-boots", "-roll +shake")]
    [InlineData("badger-boots", "+hole-time -dig-time")]
    [InlineData("clover", "+bricks")]
    [InlineData("cracked-bell", "+burst")]
    [InlineData("honey-spoon", "+honey-time +cake-hearts")]
    [InlineData("horseshoe", "+pull")]
    public void AThingChangesTheseNumbersAndIsTheReasonForThem(string thing, string changes)
    {
        FightFiles files = UpgradeMathTests.Load();
        IReadOnlyDictionary<string, NumberResult> numbers = UpgradeMath.CountNumbers(files.Upgrades, new Dictionary<string, int>(), ListSources(files, thing));

        string[] changed =
        [
            .. files.Upgrades.Numbers.Keys.Where(name => numbers[name].Value != numbers[name].Start)
                .Select(name => (numbers[name].Value > numbers[name].Start ? "+" : "-") + name),
        ];

        Assert.Equal(changes.Split(' ').Order(), changed.Order());
        Assert.All(changed, name => Assert.Contains(numbers[name[1..]].Reasons, reason => reason.Source == thing));
    }

    /// <summary>What she wears counts before upgrades, whatever comes first in the list.</summary>
    [Fact]
    public void ThingsCountBeforeUpgrades()
    {
        FightFiles files = UpgradeMathTests.Load();
        IReadOnlyDictionary<string, NumberResult> numbers = UpgradeMath.CountNumbers(
            files.Upgrades, new Dictionary<string, int> { ["somersault"] = 1 }, ListSources(files, "rolling-boots"));

        Assert.Equal(["rolling-boots", "somersault"], numbers[HeroineNumbers.Roll].Reasons.Select(reason => reason.Source));
        Assert.Equal(1.3f * 1.2f, numbers[HeroineNumbers.Roll].Value, 0.001f);
    }

    [Fact]
    public void EveryThingHasATestOfItsNumbers()
    {
        IEnumerable<string> tested = typeof(ItemTests).GetMethod(nameof(AThingChangesTheseNumbersAndIsTheReasonForThem))!
            .GetCustomAttributes(typeof(InlineDataAttribute), false).Cast<InlineDataAttribute>().Select(data => (string)data.Data[0]!);
        FightFiles files = UpgradeMathTests.Load();
        Assert.Equal(files.Carrying.Items.Where(item => item.Value.Changes is not null).Select(item => item.Key).Order(), tested.Order());
        Assert.Equal(20, files.Carrying.Items.Count);
    }

    [Fact]
    public void WithRollingBootsARollGoesFartherAndWithHobnailedBootsLessFar()
    {
        float barefoot = Roll(NothingWorn);
        Assert.InRange(Roll("rolling-boots") / barefoot, 1.2f, 1.4f);
        Assert.InRange(Roll("hobnailed-boots") / barefoot, 0.8f, 0.92f);

        static float Roll(string boots)
        {
            RoomVisit visit = Wear(boots);
            Vector2 start = visit.Feet;
            visit.Step(new RoomWish(Vector2.UnitX, IsRolling: true));
            visit.WaitUntil(() => visit.Heroine.Move is null);
            return visit.Feet.X - start.X;
        }
    }

    [Fact]
    public void InSlippersSheRunsFasterAndPushesLess()
    {
        Assert.InRange(Run("felt-slippers") / Run(NothingWorn), 1.07f, 1.13f);
        Assert.True(Push("felt-slippers") < Push(NothingWorn) * 0.8f);

        static float Run(string boots)
        {
            RoomVisit visit = Wear(boots);
            Vector2 start = visit.Feet;

            for (int step = 0; step < 60; step++)
            {
                visit.Step(new RoomWish(Vector2.UnitX));
            }

            return visit.Feet.X - start.X;
        }

        static float Push(string boots)
        {
            return UpgradeMathTests.Load() is FightFiles files
                ? Wear(boots).Files.Moves.GetMove(files.Heroine.Tools[0].Swing).OfType<StrikePart>().First().Push!.Tiles
                : 0f;
        }
    }

    [Fact]
    public void WithTheRedHatASwingIsOverSooner()
    {
        Assert.InRange(Swing("red-hat") / (float)Swing(NothingWorn), 0.75f, 0.9f);

        static int Swing(string hat)
        {
            RoomVisit visit = Wear(hat);
            visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: true));
            return visit.WaitUntil(() => visit.Heroine.Move is null);
        }
    }

    [Fact]
    public void WithBadgerBootsSheDigsTwiceAsFast()
    {
        Assert.InRange(Dig("badger-boots") / (float)Dig(NothingWorn), 0.45f, 0.56f);

        static int Dig(string boots)
        {
            RoomVisit visit = Wear(boots);
            visit.Step(new RoomWish(Vector2.UnitX, IsDigging: true));
            return visit.WaitUntil(() => visit.Heroine.Move is null);
        }
    }

    [Fact]
    public void ABeeLivesInTheHatAndJarsHoldMoreBees()
    {
        RoomVisit visit = Wear("beekeeper-hat");
        visit.Enemies.Add("big-clod", Place + new Vector2(2.4f, 0f));
        visit.WaitUntil(() => visit.Fight.Shots.Length > 0, mostSteps: 200);
        Assert.Equal((1, UpgradeMath.Bee), (visit.Fight.Shots.Length, visit.Fight.Shots[0].Name));

        RoomVisit other = Wear("beekeeper-hat");
        other.Step(new RoomWish(Vector2.UnitX, IsThrowing: true));
        other.WaitUntil(() => other.Fight.Shots.Length > 0);
        Assert.Equal(7, other.Fight.Shots.Length);
    }

    /// <summary>The bell hurts everybody near, but whoever bursts because of it does not burst again, or one swing could empty the room.</summary>
    [Theory]
    [InlineData(NothingWorn, false)]
    [InlineData("cracked-bell", true)]
    public void WithTheBellWhoeverSheBeatsHurtsHisNeighbor(string charm, bool isHurt)
    {
        RoomVisit visit = Wear(charm);
        Enemy near = visit.Enemies.Add("clod", Place + new Vector2(1.1f, 0f));
        Enemy behind = visit.Enemies.Add("big-clod", Place + new Vector2(2.6f, 0.2f));
        int before = behind.Fighter.Health;

        visit.Step(new RoomWish(Vector2.UnitX, IsSwinging: true));
        visit.WaitUntil(() => visit.Heroine.Move is null);

        Assert.True(near.Fighter.IsBeaten);
        Assert.Equal(isHurt, behind.Fighter.Health < before);
    }

    [Theory]
    [InlineData(NothingWorn, 3)]
    [InlineData("honey-spoon", 4)]
    public void ACakeHealsAsMuchAsThePageSays(string charm, int health)
    {
        RoomVisit visit = Wear(charm, health: 1);
        Assert.Equal(1, visit.Heroine.Health);
        visit.Step(new RoomWish(default, IsEating: true));
        Assert.Equal((health, 1, CarryingNewsKind.Ate), (visit.Heroine.Health, visit.Belongings.Cakes, visit.News.Kind));
    }

    /// <summary>The page reads its numbers out of the same moves as the fight, so this is about signs, words and comparing.</summary>
    [Theory]
    [InlineData("pickaxe", "Instead of: Shovel", "+ Damage of a hit 1 to 3|Hits in a swing 1|+ Reach 1.7 to 1.75 tiles|- Width 180 to 80 degrees|- Time for a swing 0.34 to 0.52 s")]
    [InlineData("red-hat", "She wears nothing there yet", "+ Time for a swing 100% to 82%|- Hearts 5 to 4")]
    [InlineData("candle-helmet", "She wears nothing there yet", "+ Shows soft walls no to yes")]
    [InlineData("honey-cake", null, "Hearts back: 2")]
    [InlineData("brick", null, "")]
    public void AHintSaysWhatGetsBetterAndWhatGetsWorse(string thing, string? compared, string lines)
    {
        using GameData data = TestRoom.OpenGame();
        BagHint hint = new BagHints(BagLookFile.Load(data)).Tell(TestNight.Create(data), thing, 1, isWorn: false);
        Assert.Equal((compared, lines), (hint.Compared, string.Join('|', hint.Lines.Select(line => line.Text))));
        Assert.All(hint.Lines, line => Assert.Equal(line.Sign, line.Text[0] switch { '+' => 1, '-' => -1, _ => 0 }));
    }

    [Fact]
    public void TheHintOfAWornThingComparesWithNothingThere()
    {
        using GameData data = TestRoom.OpenGame();
        NightRun run = TestNight.Create(data);
        ThingGrids grids = run.Belongings.Grids;
        grids.Send(grids.Find(Belongings.Bag, "rolling-boots")!.Value, Belongings.Worn);
        BagHints hints = new(BagLookFile.Load(data));

        Assert.Equal(["- Speed 100% to 92%", "+ Roll 100% to 130%"], hints.Tell(run, "rolling-boots", 1, isWorn: true).Lines.Select(line => line.Text));
        grids.Add(Belongings.Bag, new ThingStack("felt-slippers"));
        Assert.Equal(
            ["- Throws back 100% to 70%", "+ Speed 92% to 110%", "- Roll 130% to 100%"],
            hints.Tell(run, "felt-slippers", 1, isWorn: false).Lines.Select(line => line.Text));
    }

    private static IReadOnlyList<NumberSource> ListSources(FightFiles files, string thing)
    {
        Belongings belongings = new(files.Carrying);
        belongings.Grids.Add(Belongings.Worn, new ThingStack(thing));
        return belongings.ListSources();
    }

    /// <summary>Begins a visit without enemies in which she wears one more thing.</summary>
    private static RoomVisit Wear(string thing, int? health = null)
    {
        RoomVisit visit = TestRoom.BeginAlone(health: health);
        visit.WalkTo(Place);

        if (thing != NothingWorn)
        {
            visit.Belongings.Grids.Add(Belongings.Worn, new ThingStack(thing));
            visit.Change(UpgradeMath.Apply(visit.Files, new Dictionary<string, int>(), visit.Belongings.ListSources()));
        }

        return visit;
    }
}
