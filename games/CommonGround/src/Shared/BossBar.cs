// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>The contents of <c>boss-bar.json</c>: how the bar looks that shows how much a boss can still take.</summary>
internal sealed record BossBarFile
{
    public const string FileName = "boss-bar.json";

    public static DataFormat<BossBarFile> Format { get; } = new(
        "boss-bar", version: 1, "How the bar looks that shows how much a boss can still take.", FrameJson.Default.BossBarFile);

    [DataValue("How wide it is, as a share of the height of the window.", Minimum = 0.1, Maximum = 1)]
    public required float WidthShare { get; init; }

    [DataValue("How high it is, as a share of the height of the window.", Minimum = 0.005, Maximum = 0.2)]
    public required float HeightShare { get; init; }

    [DataValue("How far its middle is from the lower edge, as a share of the height of the window.", Minimum = 0, Maximum = 1)]
    public required float UpShare { get; init; }

    [DataValue("The space around it and between its parts, as a share of the height of the window.", Minimum = 0, Maximum = 0.1)]
    public required float GapShare { get; init; }

    [DataValue("The color of what is left.")]
    public required Color Left { get; init; }

    [DataValue("The color of what is lost.")]
    public required Color Lost { get; init; }

    [DataValue("The color behind it.")]
    public required Color Panel { get; init; }
}

/// <summary>Draws a bar for a boss, with one part for each of its stages.</summary>
internal sealed class BossBar : IDisposable
{
    private readonly BossBarFile look;
    private readonly SpriteSheet square;

    public BossBar(GameData data, GraphicsDevice graphics)
    {
        look = data.Read(BossBarFile.FileName, BossBarFile.Format);
        Image white = new(1, 1);
        white.SetPixel(0, 0, Color.White);
        square = new SpriteSheet(graphics.CreateTexture(white), pixelsPerUnit: 1f);
    }

    /// <summary>Draws the bar for the first one with several stages who is after the player. When nobody is, it draws nothing.</summary>
    public void Draw(Frame frame, ReadOnlySpan<Enemy> enemies)
    {
        foreach (Enemy enemy in enemies)
        {
            if (enemy.Fighter.StageCount > 1 && enemy.Activity == EnemyActivity.Following)
            {
                Draw(frame, enemy.Fighter);
                return;
            }
        }
    }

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
                Layer = HelpText.TextLayer,
            });
        }
    }
}
