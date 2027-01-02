// 270101_code
// 261229_documentation
using System.Text;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SoundMaking.Tests;

/// <summary>Listens to every sound in the library of SFXEDTR.</summary>
public sealed class RecipeTests
{
    private const float LoudestSample = 0.9f;

    /// <summary>At both ends of a control, so much is made of a sound that goes on.</summary>
    private const float SecondsAtBothEnds = 1.5f;

    /// <summary>The time from one wave to the next is heard only when the second one comes.</summary>
    private const float SecondsOfWaves = 12f;

    private static readonly string DataFolder = Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data");

    private readonly GameData data = GameData.OpenFolder(DataFolder);

    public static TheoryData<string> Files => [.. Directory
        .EnumerateFiles(Path.Combine(DataFolder, "effects"), "*.json", SearchOption.AllDirectories)
        .Where(path => EffectText.ReadAsWritten(File.ReadAllBytes(path)).Sound is not null)
        .Select(path => Path.GetRelativePath(DataFolder, path).Replace('\\', '/'))
        .Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Files))]
    public void EverySoundIsLoudEnoughAndNeverTooLoud(string name)
    {
        SoundRecipe recipe = SoundRecipe.Load(data, name);
        float[] sound = Recording.Make(recipe.Settings, seconds: 12f);

        Assert.InRange(Recording.FindPeak(sound), 0.02f, LoudestSample);
        Assert.InRange(Recording.FindDecibels(sound), -40f, -11f);
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryControlOfASoundIsHeard(string name)
    {
        string text = File.ReadAllText(Path.Combine(DataFolder, name));
        EffectFile file = EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(text));

        for (int index = 0; index < file.Controls!.Count; index++)
        {
            float most = file.Controls[index].Most ?? 2f;
            float[] least = MakeWithControl(text, name, index, value: 0f);
            float[] greatest = MakeWithControl(text, name, index, most);
            bool changesSound = file.Controls[index].Changes.Any(place => place.StartsWith("sound.", StringComparison.Ordinal));

            Assert.InRange(Recording.FindPeak(least), 0f, LoudestSample);
            Assert.InRange(Recording.FindPeak(greatest), 0f, LoudestSample);
            Assert.Equal(changesSound, !least.AsSpan().SequenceEqual(greatest));
            bool changesWay = file.Controls[index].Changes.Any(place => EffectText.SurroundingsGroups.Contains(place.Split('.')[0]));
            Assert.True(changesSound || changesWay || !file.IsOnlyHeard, $"The control '{file.Controls[index].Name}' of {name} changes nothing.");
        }
    }

    [Fact]
    public void EveryKindHasARecipe()
    {
        IEnumerable<SoundKind> kinds = Files.Select(row => SoundRecipe.Load(data, row.Data).Kind).Distinct().Order();

        Assert.Equal(Enum.GetValues<SoundKind>(), kinds);
    }

    [Fact]
    public void AnEffectWithoutASoundSaysSo()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => SoundRecipe.Load(data, "effects/fire-and-blasts/dust-cloud.json"));

        Assert.Contains("This effect has no sound that is made while it plays", mistake.Message);
    }

    [Fact]
    public void SizeSpeedAndStrengthOfAFileCountOnlyForASoundAlone()
    {
        SoundValues values = new() { Kind = SoundKind.Blast, Strength = 0.4f, Seconds = 2f };
        SoundSettings changed = SoundSettings.Create(values, size: 2f, speed: 4f, strength: 1.5f);

        Assert.Equal((2f, 0.5f, 0.6f), (changed.Size, changed.Seconds, MathF.Round(changed.Strength, 4)));

        EffectFile wind = data.Read("effects/weather-and-sky/gusts.json", EffectFile.Format);
        Assert.False(wind.IsOnlyHeard);
        Assert.Equal(SoundSettings.Create(wind).Size, SoundSettings.Create(wind with { Size = 3f }).Size);
    }

    private static float[] MakeWithControl(string text, string name, int control, float value)
    {
        string changed = JsonTextPatch.Set(text, ["controls", $"[{control}]", "value"], JsonSerializer.Serialize(value), before: "changes");
        byte[] contents = Encoding.UTF8.GetBytes(changed);
        Assert.Empty(EffectChecker.Check(contents, name, otherFiles: null));
        EffectFile file = EffectText.Adjust(contents, EffectText.ReadAsWritten(contents).Style);
        float seconds = file.Sound!.Kind == SoundKind.Waves ? SecondsOfWaves : SecondsAtBothEnds;
        return Recording.Make(SoundSettings.Create(file), variation: 0.7f, seconds: seconds);
    }
}
