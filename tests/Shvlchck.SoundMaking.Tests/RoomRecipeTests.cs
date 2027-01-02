// 270101_code
// 261229_documentation
using System.Text;
using System.Text.Json;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SoundMaking.Tests;

/// <summary>Reads every room and filter in the library of SFXEDTR.</summary>
public sealed class RoomRecipeTests
{
    private static readonly string DataFolder = Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data");

    private readonly GameData data = GameData.OpenFolder(DataFolder);

    public static TheoryData<string> Rooms => FindFiles(file => file.Room is not null);

    public static TheoryData<string> Filters => FindFiles(file => file.Filter is not null);

    [Fact]
    public void EveryKindOfFilterAndMovementHasARecipe()
    {
        Assert.Equal(Enum.GetValues<FilterKind>(), Filters.Select(row => Read(row.Data).Filter!.Kind).Order());
        Assert.Contains(FindFiles(file => file.Movement is not null), row => Read(row.Data).Movement!.Kind == MovementKind.Pass);
        Assert.Equal(5, Rooms.Count);
    }

    [Theory]
    [MemberData(nameof(Rooms))]
    public void EveryRoomEchoesDifferentlyAtBothEndsOfEachControl(string name)
    {
        SoundRoomSettings usual = SoundRooms.Load(data, name);
        float[] echo = Play(new SoundRoom(usual));
        Assert.True(Recording.FindDecibels(echo) > -75f);

        AssertBothEndsDiffer(name, file => Play(new SoundRoom(SoundRooms.Create(file.Room!))));
    }

    [Theory]
    [MemberData(nameof(Filters))]
    public void EveryFilterSoundsDifferentAtBothEndsOfEachControl(string name)
    {
        Assert.NotEqual(new SoundFilter(), SoundFilters.Load(data, name));

        AssertBothEndsDiffer(name, file => Play(filter: FilterMaker.Create(file.Filter!)));
    }

    [Fact]
    public void AWrongFileSaysWhatIsMissing()
    {
        ShvlchckException room = Assert.Throws<ShvlchckException>(() => SoundRooms.Load(data, Filters.First().Data));
        ShvlchckException filter = Assert.Throws<ShvlchckException>(() => SoundFilters.Load(data, Rooms.First().Data));
        ShvlchckException sound = Assert.Throws<ShvlchckException>(() => SoundRecipe.Load(data, Rooms.First().Data));

        Assert.Contains("This effect has no room", room.Message);
        Assert.Contains("This effect has no filter", filter.Message);
        Assert.Contains("This effect has no sound", sound.Message);
    }

    private static void AssertBothEndsDiffer(string name, Func<EffectFile, float[]> play)
    {
        string text = File.ReadAllText(Path.Combine(DataFolder, name));
        IReadOnlyList<EffectControl> controls = EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(text)).Controls!;
        Assert.InRange(controls.Count, 1, 4);

        for (int index = 0; index < controls.Count; index++)
        {
            float[] least = play(SetControl(text, name, index, value: 0f));
            float[] greatest = play(SetControl(text, name, index, controls[index].Most ?? 2f));
            Assert.InRange(Recording.FindPeak(greatest), 0f, 1f);
            Assert.False(least.AsSpan().SequenceEqual(greatest), $"The control '{controls[index].Name}' of {name} changes nothing.");
        }
    }

    /// <summary>Plays a step two meters away.</summary>
    private static float[] Play(SoundRoom? room = null, SoundFilter? filter = null)
    {
        SoundMixer mixer = new();
        mixer.Space.ListenerRoom = room;
        SoundPlace place = new(new System.Numerics.Vector2(0f, 2f), 30f, room) { Filter = filter };
        new SoundMaker(mixer).Play(SoundMakerTests.CreateRecipe(SoundKind.Step), place);
        float[] output = new float[SoundMixer.SamplesPerSecond * SoundMixer.ChannelCount * 2];
        mixer.Mix(output);
        return output;
    }

    private static EffectFile SetControl(string text, string name, int control, float value)
    {
        string changed = JsonTextPatch.Set(text, ["controls", $"[{control}]", "value"], JsonSerializer.Serialize(value), before: "changes");
        byte[] contents = Encoding.UTF8.GetBytes(changed);
        Assert.Empty(EffectChecker.Check(contents, name, otherFiles: null));
        return EffectText.Adjust(contents, EffectText.ReadAsWritten(contents).Style);
    }

    private EffectFile Read(string name)
    {
        return data.Read(name, EffectFile.Format);
    }

    private static TheoryData<string> FindFiles(Func<EffectFile, bool> isWanted)
    {
        return [.. Directory
            .EnumerateFiles(Path.Combine(DataFolder, "effects/sounds"), "*.json")
            .Where(path => isWanted(EffectText.ReadAsWritten(File.ReadAllBytes(path))))
            .Select(path => Path.GetRelativePath(DataFolder, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)];
    }
}
