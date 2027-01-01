// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.Platforming;
using Shvlchck.TileMaps;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The contents of <c>look.json</c>: how the ridge looks.</summary>
internal sealed record RidgeLook
{
    public const string FileName = "look.json";

    public static DataFormat<RidgeLook> Format { get; } = new(
        "ridge-look", version: 1, "How the ridge looks.", RidgeLookJson.Default.RidgeLook);

    [DataValue("The pictures far behind the ridge, from the farthest to the nearest.")]
    public required IReadOnlyList<FarPicture> Background { get; init; }

    [DataValue("The hero.")]
    public required SideHeroLook Hero { get; init; }

    [DataValue("Each kind of enemy, by its name.")]
    public required IReadOnlyDictionary<string, SideFigureLook> Enemies { get; init; }

    [DataValue("Warnings and shots.")]
    public required AttackLook Attacks { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RidgeLook))]
internal sealed partial class RidgeLookJson : JsonSerializerContext;

/// <summary>Draws a fight that is seen from the side, with pictures of the library. It only watches the rules and never changes them.</summary>
internal sealed class RidgePicture : IDisposable
{
    private readonly ScrollingBackground background;
    private readonly SideGround ground;
    private readonly SideHeroPicture hero;
    private readonly SideEnemyPictures enemies;
    private readonly AttackPicture attacks;

    public RidgePicture(GameData data, TileMap map, MovesFile moves, GraphicsDevice graphics, int stepsPerSecond)
    {
        RidgeLook look = data.Read(RidgeLook.FileName, RidgeLook.Format);
        background = FarPicture.LoadAll(data, look.Background, look.Attacks.PixelsPerTile, graphics);
        ground = SideGround.Load(data, "side-ground.json", map, graphics);
        hero = new SideHeroPicture(data, look.Hero, moves, graphics, stepsPerSecond, "throw");
        enemies = new SideEnemyPictures(data, look.Enemies, RidgeLook.FileName, graphics, stepsPerSecond);
        attacks = new AttackPicture(look.Attacks, RidgeLook.FileName);
    }

    /// <summary>Forgets everybody, for a fight that begins again.</summary>
    public void Restart()
    {
        enemies.Clear();
        hero.Restart();
    }

    /// <summary>Follows a step of the rules.</summary>
    public void Step(Fighter fighter, PlatformerCharacter character, EnemyGroup others)
    {
        hero.Step(fighter, character.Velocity, character.WalkedDistance, character.HasLanded);

        foreach (Enemy enemy in others.All)
        {
            enemies.Step(enemy);
        }
    }

    public void Draw(Frame frame, Camera view, Fight fight, Fighter fighter, EnemyGroup others)
    {
        frame.Clear(background.Air);
        background.Draw(frame, view, MapLayers.FarPictures);
        ground.Draw(frame, TilesInView.Find(view, frame.ScreenSize));
        enemies.Draw(frame, others.All, frame.Blend);
        hero.Draw(frame, fighter, frame.Blend);
        attacks.Draw(frame, fight, frame.Blend);
    }

    public void Dispose()
    {
        background.Dispose();
        ground.Dispose();
        hero.Dispose();
        enemies.Dispose();
    }
}
