// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Fights.Tests;

/// <summary>Weapons that fire by themselves.</summary>
public sealed class WeaponTests : IDisposable
{
    private static readonly MovesFile Moves = TestShots.Moves(new ShootPart { Seconds = 0.1f, Shot = "spit" }) with
    {
        Moves = new Dictionary<string, IReadOnlyList<MovePart>>
        {
            ["whip"] = [new StrikePart { Seconds = 0.2f, Damage = 1, Area = new StripArea { Tiles = 2f, TilesWide = 1f } }],
            ["garlic"] = [TestFight.Strike(0.1f)],
            ["bolt"] = [new ShootPart { Seconds = 0.1f, Shot = "spit" }],
            ["roll"] = [new DashPart { Seconds = 0.4f, Tiles = 2f }],
        },
    };

    private readonly TemporaryFolder folder = new();
    private readonly Fight fight = TestFight.Create();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((WeaponsFile.Format.CreateSchema(), "schemas/weapons.schema.json"));
    }

    [Fact]
    public void SeveralFireAtTheSameTimeEachAfterItsOwnSeconds()
    {
        Fighter hero = Add(FightSide.Players, 0f);
        Fighter rat = Add(FightSide.Enemies, 1.5f, health: 1000);
        WeaponsFile weapons = Create(("whip", 0.5f, WeaponAim.Ahead), ("garlic", 0.3f, WeaponAim.Nowhere), ("bolt", 1f, WeaponAim.Nearest));
        Weapon whip = fight.AddWeapon(hero, weapons, "whip");
        fight.AddWeapon(hero, weapons, "garlic");
        fight.AddWeapon(hero, weapons, "bolt");
        hero.TurnTo(TestFight.Right);
        hero.Wish("roll");
        Dictionary<string, int> fired = [];

        for (int step = 0; step < 30; step++)
        {
            fight.BeginStep();
            Assert.Equal(step < 4, hero.Move == "roll");
            fight.EndStep();

            foreach (FightEvent happened in fight.Events)
            {
                if (happened.Kind == FightEventKind.WeaponFired)
                {
                    fired[happened.Thing!] = fired.GetValueOrDefault(happened.Thing!) + 1;
                }
            }
        }

        Assert.Equal((6, 10, 3), (fired["whip"], fired["garlic"], fired["bolt"]));
        Assert.Equal(6 + 10 + 3, 1000 - rat.Health);
        Assert.Equal(1000, hero.MostHealth);

        fight.RemoveWeapon(whip);
        Assert.Equal(2, fight.Weapons.Length);
    }

    [Fact]
    public void WhatAimsAtTheNearestWaitsUntilSomebodyIsThere()
    {
        Fighter hero = Add(FightSide.Players, 0f);
        Weapon bolt = fight.AddWeapon(hero, Create(("bolt", 1f, WeaponAim.Nearest)), "bolt");
        fight.Step(5);
        Assert.False(bolt.IsFiring);

        Add(FightSide.Enemies, -3f);
        fight.Step();
        Assert.True(bolt.IsFiring);
        Assert.Equal(new Vector2(-1f, 0f), bolt.Aim);
        Assert.Equal(1, fight.Shots.Length);
    }

    [Fact]
    public void WhoeverIsBeatenFiresNoMoreAndTheWeaponsGoWithThem()
    {
        Fighter hero = Add(FightSide.Players, 0f, health: 1);
        fight.AddWeapon(hero, Create(("garlic", 0.1f, WeaponAim.Nowhere)), "garlic");
        fight.Step();
        Fighter boar = fight.Add(FightSide.Enemies, TestFight.Settings, Moves, TestFight.Body, new Vector2(1f, 0f));
        boar.Wish("garlic");
        fight.Step();
        Assert.True(hero.IsBeaten);

        fight.Step();
        Assert.Equal(0, fight.Count(FightEventKind.WeaponFired));
        fight.Step(5);
        Assert.True(fight.Weapons.IsEmpty);
    }

    [Fact]
    public void MistakesAreNamedWithTheirPlaces()
    {
        File.WriteAllText(folder.PathTo("weapons.json"), """
            {
              "formatVersion": 1,
              "weapons": {
                "Whip": { "move": "whip", "secondsBetweenAttacks": 1, "aims": "nearest" },
                "wand": { "move": "wand", "secondsBetweenAttacks": 1, "aims": "nearest" },
                "boots": { "move": "roll", "secondsBetweenAttacks": 1, "aims": "nowhere" }
              }
            }
            """);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        string message = Assert.Throws<ShvlchckException>(() => WeaponsFile.Load(data, "weapons.json", Moves)).Message;

        Assert.Contains("SHV19002", message, StringComparison.Ordinal);
        Assert.Contains("weapons.json, line 4, column 6: A weapon cannot have the name 'Whip'.", message, StringComparison.Ordinal);
        Assert.Contains("weapons.json, line 5, column 23: There is no move 'wand'. The moves are 'whip',", message, StringComparison.Ordinal);
        Assert.Contains("line 6, column 24: The move 'roll' has the part 'dash', which only a fighter can do.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void FiringMakesNoGarbage()
    {
        Fighter hero = Add(FightSide.Players, 0f);
        Add(FightSide.Enemies, 1.5f, health: 1000000);
        WeaponsFile weapons = Create(("whip", 0.5f, WeaponAim.Ahead), ("garlic", 0.3f, WeaponAim.Nowhere), ("bolt", 0.2f, WeaponAim.Nearest));

        foreach (string name in weapons.Weapons.Keys)
        {
            fight.AddWeapon(hero, weapons, name);
        }

        fight.Step(100);
        GarbageCheck.AssertMakesNone(() => fight.Step(100));
    }

    private static WeaponsFile Create(params (string Move, float SecondsBetweenAttacks, WeaponAim Aims)[] weapons)
    {
        return new WeaponsFile
        {
            Moves = Moves,
            Weapons = weapons.ToDictionary(
                weapon => weapon.Move,
                weapon => new WeaponSettings { Move = weapon.Move, SecondsBetweenAttacks = weapon.SecondsBetweenAttacks, Aims = weapon.Aims }),
        };
    }

    private Fighter Add(FightSide side, float x, int health = 1000)
    {
        FighterSettings settings = TestFight.Settings with { Health = health, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false } };
        return fight.Add(side, settings, Moves, TestFight.Body, new Vector2(x, 0f));
    }
}
