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

public sealed class SchemaTests
{
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (MenusFile.Format.CreateSchema(), "games/CommonGround/src/schemas/menus.schema.json"),
            (HelpTextFile.Format.CreateSchema(), "games/CommonGround/src/schemas/help-text.schema.json"),
            (HeartsFile.Format.CreateSchema(), "games/CommonGround/src/schemas/hearts.schema.json"),
            (BossBarFile.Format.CreateSchema(), "games/CommonGround/src/schemas/boss-bar.schema.json"),
            (GroundFile.Format.CreateSchema(), "games/CommonGround/src/schemas/ground.schema.json"),
            (GreenFile.Format.CreateSchema(), "games/CommonGround/src/schemas/green.schema.json"),
            (LookFile.Format.CreateSchema(), "games/CommonGround/src/schemas/green-look.schema.json"),
            (YardLook.Format.CreateSchema(), "games/CommonGround/src/schemas/yard-look.schema.json"),
            (HillsideFile.Format.CreateSchema(), "games/CommonGround/src/schemas/hillside.schema.json"),
            (SideGroundFile.Format.CreateSchema(), "games/CommonGround/src/schemas/side-ground.schema.json"),
            (HillsideLook.Format.CreateSchema(), "games/CommonGround/src/schemas/hillside-look.schema.json"),
            (LaneFile.Format.CreateSchema(), "games/CommonGround/src/schemas/lane.schema.json"),
            (LaneLook.Format.CreateSchema(), "games/CommonGround/src/schemas/lane-look.schema.json"));
    }
}
