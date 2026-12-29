// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Checks every effect of the library in SFXEDTR.</summary>
public sealed class EffectLibraryTests
{
    private static readonly string DataFolder = Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data");

    private readonly GameData data = GameData.OpenFolder(DataFolder);
    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Lazy<Font> font;

    public static TheoryData<string> Files => [.. Directory
        .EnumerateFiles(Path.Combine(DataFolder, "effects"), "*.json", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(DataFolder, path).Replace('\\', '/'))
        .Order(StringComparer.Ordinal)];

    public EffectLibraryTests()
    {
        font = new Lazy<Font>(() => EffectSamples.LoadFont(graphics));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryEffectPlaysInEveryStyleAndView(string name)
    {
        EffectFile file = data.Read(name, EffectFile.Format);

        if (ReadForFlatView(name, file) || file.IsOnlyHeard)
        {
            // Shvlchck.SoundMaking.Tests plays what is only heard.
            return;
        }

        if (file.Wind is not null)
        {
            Assert.Equal(file.Name, EffectWind.Read(data, name).Name);
        }

        if (file.Grass is not null)
        {
            Assert.Equal(file.Name, EffectGrass.Read(data, name).Name);
        }

        if (file.Weather is not null)
        {
            Assert.Equal(file.Name, EffectWeather.Read(data, name).Name);
        }

        if (file.Marks is not null)
        {
            Assert.Equal(file.Name, EffectMarks.Read(data, name).Name);
        }

        if (file.Parts is null && (file.Wind is not null || file.Grass is not null || file.Weather is not null))
        {
            return;
        }

        if (file.Mood is not null)
        {
            EffectMood.Read(data, name).Apply(new WorldEffects());
            return;
        }

        if (file.Sky is not null)
        {
            Assert.Equal(file.Name, EffectSky.Read(data, name).Name);
            return;
        }

        if (file.BrightLight is not null)
        {
            Assert.Equal(file.Name, EffectBrightLight.Read(data, name).Name);
            return;
        }

        if (file.Blur is not null)
        {
            Assert.Equal(file.Name, EffectBlur.Read(data, name).Name);
            return;
        }

        if (file.Screen is not null)
        {
            AssertChangesPicture(EffectScreen.Read(data, name));
            return;
        }

        if (file.Change is not null)
        {
            AssertEndsOnNewPicture(EffectChange.Read(data, name));
            return;
        }

        if (file.Water is not null)
        {
            Assert.Equal(file.Name, EffectWater.Read(data, name).Name);
            return;
        }

        if (file.Material is not null)
        {
            Assert.Equal(file.Name, EffectSurface.Read(data, name).Name);
            return;
        }

        foreach (ArtStyleName style in Enum.GetValues<ArtStyleName>())
        {
            Effect effect = Effect.Read(data, name, ArtStyle.Get(style));

            foreach (ParticleView view in Enum.GetValues<ParticleView>())
            {
                Play(effect, view);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryControlCanGoToBothEnds(string name)
    {
        string text = File.ReadAllText(Path.Combine(DataFolder, name));
        EffectFile file = data.Read(name, EffectFile.Format);
        Assert.InRange(file.Controls!.Count, 1, 4);

        for (int index = 0; index < file.Controls.Count; index++)
        {
            foreach (float value in (float[])[0f, file.Controls[index].Most ?? 2f])
            {
                string changed = Core.Data.JsonTextPatch.Set(
                    text, ["controls", $"[{index}]", "value"], JsonSerializer.Serialize(value), before: "changes");
                byte[] contents = System.Text.Encoding.UTF8.GetBytes(changed);
                Assert.Empty(EffectChecker.Check(contents, name, otherFiles: null));
                EffectFile adjusted = EffectReader.Read(contents, name, file.Style);

                if (adjusted.Parts is not null)
                {
                    Play(new Effect(adjusted, ArtStyle.Get(file.Style)), ParticleView.Flat);
                }
                else if (adjusted.BrightLight is not null)
                {
                    Assert.NotNull(new EffectBrightLight(adjusted, stepsPerSecond: 60).BrightLight);
                }
                else if (adjusted.Blur is not null)
                {
                    Assert.InRange(new EffectBlur(adjusted).Strength, 0f, 1f);
                }
                else if (adjusted.Screen is not null)
                {
                    AssertChangesPicture(new EffectScreen(adjusted), canBeNothing: true);
                }
                else if (adjusted.Change is not null)
                {
                    AssertEndsOnNewPicture(new EffectChange(adjusted));
                }
                else if (adjusted.Views.Contains(EffectWorld.Flat) && adjusted.Water is not null)
                {
                    Assert.True(new EffectSideWater(adjusted, ArtStyle.Get(file.Style)).AddLine(-5f, 5f, 0f).WaveHeight >= 0f);
                }
                else if (adjusted.Water is not null)
                {
                    Assert.True(new EffectWater(adjusted).Look.ClearDistance > 0f);
                }
            }
        }
    }

    /// <summary>Reads water, weather, slime and jelly in all styles when they are for a flat view.</summary>
    /// <returns>Whether it is one of them.</returns>
    private bool ReadForFlatView(string name, EffectFile file)
    {
        bool isFlatOne = file.Views.Contains(EffectWorld.Flat) && (file.Water is not null || file.Weather is not null || file.Slime is not null || file.Jelly is not null);

        if (!isFlatOne)
        {
            return false;
        }

        foreach (ArtStyle style in Enum.GetValues<ArtStyleName>().Select(ArtStyle.Get))
        {
            string read = file switch
            {
                { Water: not null } => EffectSideWater.Read(data, name, style).Name,
                { Weather: not null } => EffectFlatWeather.Read(data, name, style).Name,
                { Slime: not null } => EffectSlime.Read(data, name, style).Name,
                _ => EffectJelly.Read(data, name, style).Name,
            };
            Assert.Equal(file.Name, read);
        }

        return true;
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void WritingAndReadingGivesTheSameEffect(string name)
    {
        byte[] written = EffectFile.Format.Write(data.Read(name, EffectFile.Format));
        JsonObject original = EffectText.Parse(File.ReadAllBytes(Path.Combine(DataFolder, name)));
        JsonObject again = EffectText.Parse(written);
        original.Remove("$schema");
        again.Remove("$schema");

        Assert.True(JsonNode.DeepEquals(original, again), $"{again}\nis not\n{original}");
    }

    /// <summary>When a type of a file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (EffectFile.Format.CreateSchema(), "schemas/effect.schema.json"),
            (ArtStyle.Format.CreateSchema(), "schemas/art-style.schema.json"));
    }

    /// <summary>Shows a look of the whole picture until it is all there.</summary>
    private void AssertChangesPicture(EffectScreen screen, bool canBeNothing = false)
    {
        const float LongerThanAnyBeginning = 100f;
        Frame frame = new(graphics);
        frame.Begin(blend: 1f, new ScreenSize(320, 180));
        screen.Show();
        screen.Step(LongerThanAnyBeginning);
        screen.Use(frame);

        if (canBeNothing && !screen.IsVisible)
        {
            return;
        }

        Assert.NotNull(frame.VisibleLooks);
        Assert.False(frame.VisibleLooks.Value.CoversScreen); // Texts stay easy to read, unless somebody wants something else.
    }

    /// <summary>Plays a change of the picture to its end.</summary>
    private void AssertEndsOnNewPicture(EffectChange change)
    {
        const float StepSeconds = 1f / 60f;
        using PictureChanger changer = new(graphics);
        change.Start(changer, new ScreenSize(320, 180), frame => frame.Clear(Color.White));
        Assert.False(changer.IsOver);

        for (float seconds = 0f; seconds < change.Seconds + StepSeconds; seconds += StepSeconds)
        {
            changer.Step(StepSeconds);
        }

        Assert.True(changer.IsOver);
    }

    private void Play(Effect effect, ParticleView view)
    {
        const float StepSeconds = 1f / 30f;
        const int Steps = 90;
        EffectPlayer player = new(graphics, view, mostThings: 4000)
        {
            WordFont = effect.File.Parts!.Any(part => part is WordPart) ? font.Value : null,
        };
        FigureLook look = new();
        SpriteSheet figure = new(graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f);
        Frame frame = new(graphics);
        PlayingEffect playing = player.Start(effect, Vector3.Zero, chance: 1);
        playing.ShowOn(look);
        bool wasSeen = false;

        for (int step = 0; step < Steps; step++)
        {
            playing.MoveTo(new Vector3(step * 0.1f, 0f, 0f));
            playing.Swing(new Vector3(step * 0.1f, 0f, 0f), new Vector3(step * 0.1f, 1f, 0f));
            player.Step(StepSeconds);
            frame.Begin(blend: 1f, new ScreenSize(320, 180));
            look.Draw(frame, new Sprite(figure));
            player.Draw(frame, frame.Blend);
            wasSeen |= player.ThingCount > 0 || !player.Wishes.IsEmpty || !frame.DrawList.Paintings.IsEmpty || !frame.DrawList.Silhouettes.IsEmpty || !frame.ScreenDrawList.Sprites.IsEmpty
                || effect.File.Parts!.Any(part => part is LampPart or BendPart or LookPart or BeamPart);
        }

        Assert.True(wasSeen);
        Assert.True(float.IsFinite(player.MeasurePaintedArea()));
        playing.End();

        for (int step = 0; step < 400; step++)
        {
            player.Step(StepSeconds);
        }

        Assert.Equal(0, player.EffectCount);
    }
}
