// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

public sealed class GameEffectsTests : IDisposable
{
    private const string Sound = """, { "id": "bang", "kind": "sound", "file": "sounds/bang.wav" }""";

    private static readonly byte[] SoundBytes = [1, 2, 3];

    private readonly TemporaryGames games = new();
    private readonly ShelfEffect effect =
        EffectShelf.Create("effects/hits/test.json", Encoding.UTF8.GetBytes(EffectSamples.Write(EffectSamples.Sparks + Sound)));

    public void Dispose()
    {
        games.Dispose();
    }

    [Theory]
    [InlineData("")]
    [InlineData("src")]
    [InlineData("src/data")]
    public void AGameIsFoundFromAnyOfItsFolders(string way)
    {
        GameEffects game = GameEffects.Open(Path.Combine(games.AddGame("First"), way));

        Assert.Equal("First", game.Title);
        Assert.True(game.HasLibrary);
        Assert.False(GameEffects.Open(games.AddGame("Second", hasLibrary: false)).HasLibrary);
    }

    [Fact]
    public void AFolderWithoutAGameSaysWhatToChoose()
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => GameEffects.Open(games.Folder));

        Assert.Contains("Choose the folder of a game", exception.Message);
        Assert.Null(GameEffects.TryOpen(Path.Combine(games.Folder, "not-there")));
    }

    [Fact]
    public void ACopyBringsItsSoundsAndPlaysInTheGame()
    {
        GameEffects game = GameEffects.Open(games.AddGame("First"));
        Assert.Equal(EffectCopy.None, game.Compare(effect, ReadSound));

        Assert.Empty(game.Copy(effect, ReadSound, canReplace: false));

        Assert.Equal(EffectCopy.Same, game.Compare(effect, ReadSound));
        Assert.Equal(SoundBytes, File.ReadAllBytes(Path.Combine(game.DataFolder, "sounds/bang.wav")));
        Assert.Equal("Test", Effect.Read(GameData.OpenFolder(game.DataFolder), "effects/test.json").Name);
    }

    [Fact]
    public void ACopyOutsideTheEngineFindsTheSchemaOfItsGame()
    {
        GameEffects game = GameEffects.Open(games.AddGameOutside("Far"));

        game.Copy(effect, ReadSound, canReplace: false);

        string text = File.ReadAllText(game.GetPath(effect));
        Assert.Contains("\"../../../engine/schemas/effect.schema.json\"", text);
        Assert.True(game.HasLibrary);
    }

    [Fact]
    public void NothingIsReplacedWithoutAsking()
    {
        GameEffects game = GameEffects.Open(games.AddGame("First"));
        game.Copy(effect, ReadSound, canReplace: false);
        string path = game.GetPath(effect);
        string changed = File.ReadAllText(path).Replace("#ffaa00", "#0000ff");
        File.WriteAllText(path, changed);
        Assert.Equal(EffectCopy.Different, game.Compare(effect, ReadSound));

        Assert.Equal([path], game.Copy(effect, ReadSound, canReplace: false));
        Assert.Equal(changed, File.ReadAllText(path));

        Assert.Empty(game.Copy(effect, ReadSound, canReplace: true));
        Assert.Equal(EffectCopy.Same, game.Compare(effect, ReadSound));
    }

    [Fact]
    public void ABrokenCopyDiffers()
    {
        GameEffects game = GameEffects.Open(games.AddGame("First"));
        game.Copy(effect, ReadSound, canReplace: false);
        File.WriteAllText(game.GetPath(effect), "{ broken");

        Assert.Equal(EffectCopy.Different, game.Compare(effect, ReadSound));
    }

    private static byte[] ReadSound(string name)
    {
        return SoundBytes;
    }
}
