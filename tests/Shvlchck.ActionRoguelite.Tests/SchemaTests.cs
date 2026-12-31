// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Art.Cartoon;
using Shvlchck.Games.ActionRoguelite.Art.Textures;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests;

public sealed class SchemaTests
{
    private const string Game = "games/prototypes/ActionRoguelite/src/schemas";
    private const string Art = "games/prototypes/ActionRoguelite/art/schemas";

    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (CartoonColorsFile.Format.CreateSchema(), $"{Art}/colors.schema.json"),
            (CartoonFigureFile.Format.CreateSchema(), $"{Art}/figure.schema.json"),
            (SurfacesFile.Format.CreateSchema(), $"{Art}/surfaces.schema.json"),
            (BagLookFile.Format.CreateSchema(), $"{Game}/bag-look.schema.json"),
            (FightFile.Format.CreateSchema(), $"{Game}/fight.schema.json"),
            (FightLookFile.Format.CreateSchema(), $"{Game}/fight-look.schema.json"),
            (HallFile.Format.CreateSchema(), $"{Game}/hall.schema.json"),
            (HallLookFile.Format.CreateSchema(), $"{Game}/hall-look.schema.json"),
            (HeroineFile.Format.CreateSchema(), $"{Game}/heroine.schema.json"),
            (InventoryFile.Format.CreateSchema(), $"{Game}/inventory.schema.json"),
            (ItemsFile.Format.CreateSchema(), $"{Game}/items.schema.json"),
            (FigureFile.Format.CreateSchema(), $"{Game}/jointed-figure.schema.json"),
            (LightsFile.Format.CreateSchema(), $"{Game}/lights.schema.json"),
            (LookFile.Format.CreateSchema(), $"{Game}/look.schema.json"),
            (MenusFile.Format.CreateSchema(), $"{Game}/menus.schema.json"),
            (ModelsFile.Format.CreateSchema(), $"{Game}/models.schema.json"),
            (MovementsFile.Format.CreateSchema(), $"{Game}/movements.schema.json"),
            (NightLookFile.Format.CreateSchema(), $"{Game}/night-look.schema.json"),
            (RoomFile.Format.CreateSchema(), $"{Game}/room.schema.json"),
            (RoomLookFile.Format.CreateSchema(), $"{Game}/room-look.schema.json"),
            (StoryFile.Format.CreateSchema(), $"{Game}/story.schema.json"),
            (TunnelsFile.Format.CreateSchema(), $"{Game}/tunnels.schema.json"),
            (UpgradesFile.Format.CreateSchema(), $"{Game}/upgrades.schema.json"),
            (UpgradeLookFile.Format.CreateSchema(), $"{Game}/upgrade-look.schema.json"),
            (ViewsFile.Format.CreateSchema(), $"{Game}/views.schema.json"),
            (VillageFile.Format.CreateSchema(), $"{Game}/village.schema.json"));
    }
}
