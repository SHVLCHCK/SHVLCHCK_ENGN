// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The simple controls of water, as somebody sees them who has just opened it.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class WaterControlTests : IDisposable
{
    private const string Folder = "effects/water/";
    private const float Most = 2f;

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));

    public void Dispose()
    {
        editor.Dispose();
    }

    /// <summary>The sun glitters only where the water mirrors it, so the first view has to look that way.</summary>
    [Theory]
    [InlineData("mountain-lake")]
    [InlineData("muddy-pond")]
    [InlineData("swimming-pool")]
    [InlineData("puddle")]
    [InlineData("light-under-water")]
    [InlineData("gentle-sea")]
    [InlineData("stormy-sea")]
    [InlineData("quiet-river")]
    [InlineData("rapids")]
    public void EveryControlIsSeenAtOnce(string name)
    {
        ShelfEffect water = editor.Game.Library.Find($"{Folder}{name}.json")!;
        IReadOnlyList<EffectControl> controls = water.File.Controls!;
        Image asMade = ShowWith(water, control: null, value: 1f);

        for (int index = 0; index < controls.Count; index++)
        {
            Image least = ShowWith(water, index, value: 0f);
            Image most = ShowWith(water, index, Most);

            Assert.True(CountChanges(least, most) > 200, $"The control '{controls[index].Name}' of {name} can hardly be seen.");
            Assert.True(CountChanges(least, asMade) + CountChanges(most, asMade) > 200);
        }
    }

    [Fact]
    public void ShortRipplesDoNotPutTheLakeIntoAnotherPlace()
    {
        ShelfEffect lake = editor.Game.Library.Find($"{Folder}mountain-lake.json")!;
        editor.Game.Open(lake);
        editor.Play("wait 2 steps");
        EffectDocument document = editor.Game.EffectPage.Document!;
        int rippleSize = lake.File.Controls!.ToList().FindIndex(control => control.Name == "Ripple size");

        document.History.Change("Ripple size", EffectEdits.SetControl(document.History.Current, rippleSize, 0.1f));
        editor.Play("wait 2 steps");

        Assert.Equal(BackdropKind.Lake, editor.Game.EffectPage.Stage.Backdrop);
        Assert.Equal(BackdropKind.Lake, EffectStage.FindBackdrops(EffectDocument.Read(document.History.Current))[0]);
    }

    private Image ShowWith(ShelfEffect water, int? control, float value)
    {
        editor.Game.Open(water);
        EffectDocument document = editor.Game.EffectPage.Document!;

        if (control is int index)
        {
            document.History.Change("A control", EffectEdits.SetControl(document.History.Current, index, value));
        }

        editor.Play("wait 3 steps");
        editor.Game.EffectPage.Stage.Restart();
        editor.Play("wait 3 steps");
        return editor.TakeScreenshot();
    }

    /// <summary>Counts the pixels of the view that are clearly different.</summary>
    private int CountChanges(Image first, Image second)
    {
        const float Clearly = 0.04f;
        ScreenArea view = editor.Game.EffectPage.ViewArea;
        int count = 0;

        for (int y = (int)view.Top + 2; y < (int)view.Bottom - 2; y++)
        {
            for (int x = (int)view.Left + 2; x < (int)view.Right - 2; x++)
            {
                Color one = first.GetPixel(x, y);
                Color other = second.GetPixel(x, y);
                count += MathF.Abs(one.Red - other.Red) + MathF.Abs(one.Green - other.Green) + MathF.Abs(one.Blue - other.Blue) > Clearly ? 1 : 0;
            }
        }

        return count;
    }
}
