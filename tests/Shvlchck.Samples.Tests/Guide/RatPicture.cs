// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.FightViews;
using Shvlchck.Graphics;
using Shvlchck.MapViews;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Draws a fight that is seen from above. It only watches the rules and never changes them.</summary>
internal sealed class RatPicture : IDisposable
{
    private readonly RatGame game;
    private readonly MapGround ground;
    private readonly HeroPicture smith;
    private readonly EnemyPictures enemies;
    private readonly FightPicture standing;
    private readonly AttackPicture attacks;
    private readonly HeartsPicture hearts;
    private readonly BossBar bossBar;
    private readonly LevelCamera camera;
    private int shownFight;

    public RatPicture(GameData data, RatGame game, GraphicsDevice graphics, int stepsPerSecond)
    {
        this.game = game;
        RatLook look = data.Read(RatLook.FileName, RatLook.Format);
        ground = MapGround.Load(data, "ground.json", game.Map, graphics);
        smith = new HeroPicture(data, look.Smith, game.Moves, graphics, stepsPerSecond, RatGame.Swing);
        enemies = new EnemyPictures(data, look.Enemies, RatLook.FileName, look.SecondsOfWhite, graphics, stepsPerSecond);
        standing = new FightPicture(ground, smith, enemies);
        attacks = new AttackPicture(look.Attacks, RatLook.FileName);
        hearts = HeartsPicture.Load(data, "hearts.json", graphics);
        bossBar = BossBar.Load(data, "boss-bar.json", graphics);
        camera = look.View.CreateCamera(game.Map.Size, game.Smith.Feet, stepsPerSecond);
        shownFight = game.FightNumber;
    }

    /// <summary>Follows a step of the rules.</summary>
    public void Step(ScreenSize screen)
    {
        if (shownFight != game.FightNumber)
        {
            // A new fight has other fighters, so the pictures forget the old ones.
            shownFight = game.FightNumber;
            enemies.Clear();
            smith.Restart(game.Smith);
            camera.JumpTo(game.Smith.Feet);
        }

        smith.Step(game.Smith);

        foreach (Enemy enemy in game.Enemies.All)
        {
            enemies.Step(enemy);
        }

        camera.Follow(game.Smith.Feet, screen);
    }

    public void Draw(Frame frame, float blend)
    {
        Camera view = camera.GetCamera(blend, frame.ScreenSize);
        frame.UseCamera(view);
        standing.Draw(frame, view, game.Smith, game.Enemies.All, blend);
        attacks.Draw(frame, game.Fight, blend);
        hearts.DrawOnGround(frame, game.Enemies.Things, blend);

        // What is not on the map comes last.
        hearts.Draw(frame, game.Smith.Health, game.Smith.MostHealth);
        bossBar.Draw(frame, game.Enemies);
    }

    public void Dispose()
    {
        ground.Dispose();
        smith.Dispose();
        enemies.Dispose();
        hearts.Dispose();
    }
}
