// 261230_code
// 261230_documentation
using Shvlchck.Games.CommonGround.Green;
using Shvlchck.Games.CommonGround.Hillside;
using Shvlchck.Games.CommonGround.Lane;
using Shvlchck.Games.CommonGround.Shared;
using Shvlchck.Games.CommonGround.Shared.Drawing;
using Shvlchck.Games.CommonGround.Yard;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The schemas of the data files have to match the C# types that read them.</summary>
public sealed class SchemaTests
{
    [Fact]
    public void TheSchemasOfTheFrameAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (MenusFile.Format.CreateSchema(), "games/CommonGround/src/schemas/menus.schema.json"),
            (HelpTextFile.Format.CreateSchema(), "games/CommonGround/src/schemas/help-text.schema.json"));
    }

    // Only with the green or the hillside.
    [Fact]
    public void TheSchemasForHeartsAndBossesAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (HeartsFile.Format.CreateSchema(), "games/CommonGround/src/schemas/hearts.schema.json"),
            (BossBarFile.Format.CreateSchema(), "games/CommonGround/src/schemas/boss-bar.schema.json"));
    }

    // Only with the green, the yard or the lane.
    [Fact]
    public void TheSchemaOfTheGroundIsCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (GroundFile.Format.CreateSchema(), "games/CommonGround/src/schemas/ground.schema.json"));
    }

    // Only with the green.
    [Fact]
    public void TheSchemasOfTheGreenAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (GreenFile.Format.CreateSchema(), "games/CommonGround/src/schemas/green.schema.json"),
            (LookFile.Format.CreateSchema(), "games/CommonGround/src/schemas/green-look.schema.json"));
    }

    // Only with the hillside.
    [Fact]
    public void TheSchemasOfTheHillsideAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (HillsideFile.Format.CreateSchema(), "games/CommonGround/src/schemas/hillside.schema.json"),
            (SideGroundFile.Format.CreateSchema(), "games/CommonGround/src/schemas/side-ground.schema.json"),
            (HillsideLook.Format.CreateSchema(), "games/CommonGround/src/schemas/hillside-look.schema.json"));
    }

    // Only with the yard.
    [Fact]
    public void TheSchemaOfTheYardIsCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (YardLook.Format.CreateSchema(), "games/CommonGround/src/schemas/yard-look.schema.json"));
    }

    // Only with the lane.
    [Fact]
    public void TheSchemasOfTheLaneAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (LaneFile.Format.CreateSchema(), "games/CommonGround/src/schemas/lane.schema.json"),
            (LaneLook.Format.CreateSchema(), "games/CommonGround/src/schemas/lane-look.schema.json"));
    }
}
