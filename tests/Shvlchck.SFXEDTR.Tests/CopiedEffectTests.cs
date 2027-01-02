// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Copies a recipe into a new game, as the <c>effects</c> command does, and lets that game draw it.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class CopiedEffectTests : IDisposable
{
    private const string EffectName = "heavy-hit";

    private readonly TemporaryGames games = new();

    public void Dispose()
    {
        games.Dispose();
    }

    [Fact]
    public void ACopiedRecipeIsDrawnByANewGame()
    {
        string library = Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data");
        string name = $"effects/hits/{EffectName}.json";
        ShelfEffect recipe = EffectShelf.Create(name, File.ReadAllBytes(Path.Combine(library, name)));
        GameEffects game = GameEffects.Open(games.AddGame("First"));

        Assert.Empty(game.Copy(recipe, file => File.ReadAllBytes(Path.Combine(library, file)), canReplace: false));

        using GameData data = GameData.OpenFolder(game.DataFolder);
        using HeadlessGame<CopiedEffectGame> running = HeadlessGame.Start(
            start => new CopiedEffectGame(start, $"effects/{EffectName}.json"), canTakeScreenshots: true, data: data);
        running.Play("wait 3 steps");

        Assert.True(running.Game.ThingCount > 20);
        Image picture = running.TakeScreenshot();
        HashSet<Color> colors = [];

        for (int x = 0; x < picture.Width; x += 4)
        {
            for (int y = 0; y < picture.Height; y += 4)
            {
                colors.Add(picture.GetPixel(x, y));
            }
        }

        Assert.True(colors.Count > 10);
    }

    /// <summary>A new game that does nothing but draw the effect that was copied into it.</summary>
    private sealed class CopiedEffectGame(GameStart start, string effectName) : Game
    {
        private readonly GameData data = start.Data;
        private readonly Camera camera = new() { ViewHeight = 10f };
        private readonly WorldEffects world = new();

        private EffectPlayer? effects;

        public int ThingCount => effects!.ThingCount;

        protected override void Load(GameDevices devices)
        {
            effects = new EffectPlayer(devices.Graphics, ParticleView.Flat);
            effects.Start(Effect.Load(data, effectName), Vector3.Zero);
        }

        protected override void Update(StepTime time, InputState input)
        {
            effects!.Step(time.StepSeconds);
        }

        protected override void Draw(Frame frame)
        {
            frame.UseCamera(camera);
            frame.Clear(new Color(0.2f, 0.25f, 0.3f));
            frame.UseEffects(world);
            effects!.Draw(frame, frame.Blend, layer: 1);
        }
    }
}
