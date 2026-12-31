// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Graphics;

namespace Shvlchck.FightViews;

/// <summary>Draws a bar for a boss, with one part for each of its stages. Dispose it to free its picture.</summary>
public sealed class BossBar : IDisposable
{
    private const int UsualLayer = -1;

    private readonly BossBarFile look;
    private readonly SpriteSheet square;

    /// <summary>Reads the look and makes the pictures.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file with the look, such as <c>boss-bar.json</c>.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public BossBar(GameData data, string fileName, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(graphics);

        look = data.Read(fileName, BossBarFile.Format);
        Image white = new(1, 1);
        white.SetPixel(0, 0, Color.White);
        square = new SpriteSheet(graphics.CreateTexture(white), pixelsPerUnit: 1f);
    }

    /// <summary>Gets the draw layer on the screen. The menus of the engine are on layer 0 and above.</summary>
    public int Layer { get; init; } = UsualLayer;

    /// <summary>Draws the bar for the boss who is after the player. When no boss is, it draws nothing.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="enemies">The enemies.</param>
    public void Draw(Frame frame, EnemyGroup enemies)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(enemies);

        if (enemies.FollowingBoss is Enemy boss)
        {
            Draw(frame, boss.Fighter);
        }
    }

    /// <summary>Frees the picture.</summary>
    public void Dispose()
    {
        square.Texture.Dispose();
    }

    private void Draw(Frame frame, Fighter boss)
    {
        ScreenSize screen = frame.ScreenSize;
        Vector2 size = new Vector2(look.WidthShare, look.HeightShare) * screen.Height;
        float gap = look.GapShare * screen.Height;
        Vector2 corner = new((screen.Width - size.X) / 2f, (screen.Height * (1f - look.UpShare)) - (size.Y / 2f));
        Fill(frame, corner - new Vector2(gap), size + new Vector2(2f * gap), look.Panel);
        float stageWide = (size.X - (gap * (boss.StageCount - 1))) / boss.StageCount;

        // The first stage is at the right end, so that the bar gets shorter from there.
        for (int stage = 0; stage < boss.StageCount; stage++)
        {
            float left = stage == boss.Stage ? (float)boss.Health / boss.MostHealth : stage < boss.Stage ? 0f : 1f;
            Vector2 place = corner + new Vector2((boss.StageCount - 1 - stage) * (stageWide + gap), 0f);
            Fill(frame, place, new Vector2(stageWide, size.Y), look.Lost);
            Fill(frame, place, new Vector2(stageWide * left, size.Y), look.Left);
        }
    }

    private void Fill(Frame frame, Vector2 corner, Vector2 size, Color color)
    {
        if (size.X > 0f)
        {
            frame.DrawOnScreen(new Sprite(square)
            {
                Position = new Vector3(corner + (size / 2f), 0f),
                Size = size,
                Tint = color,
                Layer = Layer,
            });
        }
    }
}
