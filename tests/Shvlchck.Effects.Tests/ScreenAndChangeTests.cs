// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Looks of the whole picture and changes from one picture to the next, as a file describes them.</summary>
public sealed class ScreenAndChangeTests
{
    private const float StepSeconds = 1f / 60f;
    private const string Hit = "effects/hits/heavy-hit.json";

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;

    public ScreenAndChangeTests()
    {
        frame = new Frame(graphics);
        Begin();
    }

    public static TheoryData<ScreenForm> ScreenForms => [.. Enum.GetValues<ScreenForm>()];

    public static TheoryData<SceneChangeForm> ChangeForms => [.. Enum.GetValues<SceneChangeForm>()];

    [Theory]
    [MemberData(nameof(ScreenForms))]
    public void EveryLookOfTheScreenChangesThePictureUntilItIsHidden(ScreenForm form)
    {
        EffectScreen screen = ReadScreen(Name(form), ", \"growSeconds\": 0.5");
        screen.Use(frame);
        Assert.NotNull(frame.VisibleLooks);
        Assert.False(frame.VisibleLooks.Value.CoversScreen);

        screen.Hide();
        Step(screen, 0.25f);
        Assert.True(screen.IsVisible);
        Step(screen, 0.3f);
        Begin();
        screen.Use(frame);

        Assert.Null(frame.VisibleLooks);
        Assert.False(screen.IsVisible);
        screen.Show();
        Step(screen, 0.1f);
        Assert.True(screen.IsVisible);
    }

    [Fact]
    public void SeveralLooksAreSeenAtOnceInAnyOrder()
    {
        EffectScreen tv = ReadScreen("tv", ", \"coversTexts\": true");
        EffectScreen rain = ReadScreen("rain", "");
        EffectScreen danger = ReadScreen("danger", "");

        EffectScreen.Use(frame, tv, rain, danger);
        PictureLooksPose first = frame.VisibleLooks!.Value;
        Begin();
        EffectScreen.Use(frame, danger, tv, rain);

        Assert.Equal(first, frame.VisibleLooks);
        Assert.True(first.CoversScreen);

        // What was used together before is alone again.
        Begin();
        danger.Use(frame);
        PictureLooksPose alone = frame.VisibleLooks!.Value;
        Assert.NotEqual(first, alone);
        Assert.False(alone.CoversScreen);
    }

    [Fact]
    public void TheGameDecidesHowMuchIsSeen()
    {
        EffectScreen danger = ReadScreen("danger", "");
        danger.Use(frame);
        PictureLooksPose whole = frame.VisibleLooks!.Value;

        danger.Share = 0.5f;
        Begin();
        danger.Use(frame);
        Assert.NotEqual(whole, frame.VisibleLooks);

        danger.Share = 0f;
        Begin();
        danger.Use(frame);
        Assert.Null(frame.VisibleLooks);
        Assert.Throws<ArgumentOutOfRangeException>(() => danger.Share = 1.5f);
    }

    [Theory]
    [InlineData(ScreenForm.Signal, true)]
    [InlineData(ScreenForm.Fringes, true)]
    [InlineData(ScreenForm.Danger, true)]
    [InlineData(ScreenForm.Film, true)]
    [InlineData(ScreenForm.Tv, false)]
    [InlineData(ScreenForm.Frost, false)]
    public void CalmEffectsAreSofter(ScreenForm form, bool changes)
    {
        EffectScreen screen = ReadScreen(Name(form), "");
        screen.Use(frame);
        PictureLooksPose usual = frame.VisibleLooks!.Value;
        screen.IsCalm = true;
        Begin();
        screen.Use(frame);

        Assert.Equal(changes, usual != frame.VisibleLooks);
    }

    [Fact]
    public void LooksOfTheScreenMakeNoGarbage()
    {
        EffectScreen[] screens = [.. Enum.GetValues<ScreenForm>().Select(form => ReadScreen(Name(form), ""))];
        long least = long.MaxValue;

        for (int round = 0; round < 20; round++)
        {
            Begin();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Array.ForEach(screens, static screen => screen.Step(StepSeconds));
            EffectScreen.Use(frame, screens);
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);
    }

    [Theory]
    [MemberData(nameof(ChangeForms))]
    public void EveryChangeStartsWithTheOldPictureAndEndsWithTheNewOne(SceneChangeForm form)
    {
        using PictureChanger changer = new(graphics);
        EffectChange change = ReadChange($"\"form\": \"{Name(form)}\", \"seconds\": 0.5");
        change.Start(changer, new ScreenSize(320, 180), _ => { }, new Vector2(0.2f, 0.3f), chance: 0.4f);
        changer.Use(frame);

        Assert.Equal(form.ToString(), changer.Look.Form.ToString());
        Assert.Equal(new Vector2(0.2f, 0.3f), changer.Look.Point);
        Assert.Equal(0f, frame.VisibleChange!.Value.Share);

        for (int step = 0; step < 31; step++)
        {
            changer.Step(StepSeconds);
        }

        Begin();
        changer.Use(frame);
        Assert.True(changer.IsOver);
        Assert.Null(frame.VisibleChange);
    }

    [Fact]
    public void AChangeHasTheValuesOfItsFile()
    {
        EffectChange change = ReadChange(
            "\"form\": \"blinds\", \"seconds\": 0.7, \"color\": \"hot\", \"edgeWidth\": 0.6, \"fromDegrees\": 90, \"count\": 9, \"sound\": \"a.wav\"");

        Assert.Equal((0.7f, "a.wav", 9, 0.6f), (change.Seconds, change.SoundName, change.Look.Count, change.Look.EdgeWidth));
        Assert.Equal(1f, change.Look.Side.Y, 0.0001f);
        Assert.Equal(1f, change.Look.Color.Red);
        Assert.Null(change.Look.Between);
    }

    [Theory]
    [InlineData("\"screen\": { \"form\": \"rain\", \"curve\": 0.5 }", "'screen.curve' changes nothing for \"rain\", but only for \"tv\".")]
    [InlineData("\"change\": { \"form\": \"fade\", \"seconds\": 1, \"count\": 5 }", "'change.count' changes nothing for \"fade\"")]
    [InlineData("\"strength\": 0.5, \"change\": { \"form\": \"fade\", \"seconds\": 1 }", "'strength' changes nothing in this effect.")]
    [InlineData("\"speed\": 0.5, \"screen\": { \"form\": \"tv\" }", "'speed' changes nothing in this effect.")]
    [InlineData("\"screen\": { \"form\": \"tv\" }, \"change\": { \"form\": \"fade\", \"seconds\": 1 }", "It needs exactly one of")]
    public void AValueThatChangesNothingIsFound(string family, string message)
    {
        Assert.Contains(message, EffectSamples.FindMistake(WriteFamily(family)), StringComparison.Ordinal);
    }

    /// <summary>These names became families later, and files from before can have parts with them.</summary>
    [Theory]
    [InlineData("screen")]
    [InlineData("change")]
    public void APartOfAnOldFileCanHaveTheNameOfANewFamily(string id)
    {
        string text = EffectSamples.Write(
            EffectSamples.Sparks.Replace("\"sparks\"", $"\"{id}\""),
            $$""" "controls": [ { "name": "A", "about": "A.", "value": 2, "changes": ["{{id}}.count"] } ],""");

        Assert.Empty(EffectChecker.Check(Encoding.UTF8.GetBytes(text), "test.json", otherFiles: null));
        FlyingPart part = (FlyingPart)EffectReader.Read(Encoding.UTF8.GetBytes(text), "test.json", ArtStyleName.Realistic).Parts![0];
        Assert.Equal(20f, part.Count!.Value.From);
    }

    [Fact]
    public void AControlChangesALookOfTheScreen()
    {
        string text = WriteFamily("""
            "controls": [ { "name": "Rows", "about": "A.", "value": 0.5, "changes": ["screen.rows"] } ],
            "screen": { "form": "bigPixels", "rows": 101 }
            """);

        Assert.Empty(EffectChecker.Check(Encoding.UTF8.GetBytes(text), "test.json", otherFiles: null));
        Assert.InRange(EffectReader.Read(Encoding.UTF8.GetBytes(text), "test.json", ArtStyleName.Realistic).Screen!.Rows!.Value, 50, 51);
    }

    [Fact]
    public void AFileOfAnotherFamilySaysWhatItIs()
    {
        GameData library = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

        Assert.Contains("heavy-hit.json", Assert.Throws<ShvlchckException>(() => EffectScreen.Read(library, Hit)).Message);
        Assert.Contains("heavy-hit.json", Assert.Throws<ShvlchckException>(() => EffectChange.Read(library, Hit)).Message);
    }

    private static string Name<T>(T form)
        where T : struct, Enum
    {
        string name = form.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    private static EffectScreen ReadScreen(string form, string more)
    {
        return new EffectScreen(Read($$""" "screen": { "form": "{{form}}"{{more}} } """));
    }

    private static EffectChange ReadChange(string values)
    {
        return new EffectChange(Read($$""" "change": { {{values}} } """));
    }

    private static EffectFile Read(string family)
    {
        byte[] contents = Encoding.UTF8.GetBytes(WriteFamily(family));
        Assert.Empty(EffectChecker.Check(contents, "test.json", otherFiles: null));
        return EffectReader.Read(contents, "test.json", ArtStyleName.Realistic);
    }

    private static string WriteFamily(string family)
    {
        string text = EffectSamples.Write("", "");
        string colors = family.Contains("\"hot\"", StringComparison.Ordinal) ? "\"hot\": \"#ffaa00\"" : "";
        return $$"""
            {{text[..text.IndexOf("\"colors\"", StringComparison.Ordinal)]}}"colors": { {{colors}} },
              {{family}}
            }
            """;
    }

    private static void Step(EffectScreen screen, float seconds)
    {
        for (int step = 0; step < MathF.Round(seconds / StepSeconds); step++)
        {
            screen.Step(StepSeconds);
        }
    }

    private void Begin()
    {
        frame.Begin(blend: 1f, new ScreenSize(640, 360));
    }
}
