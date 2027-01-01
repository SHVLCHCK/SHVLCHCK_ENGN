// 270101_code
// 270101_documentation
using Shvlchck.Cli;
using Shvlchck.Cli.New;
using Shvlchck.Cli.Places;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Places.Tests;

/// <summary>
/// Copies each place of Common Ground into an empty game, and plays it with only the data and keys that are there then. In a game with all
/// places, one place can hide what another one is missing.
/// </summary>
/// <remarks>This plays the code of Common Ground and builds nothing, so it is fast. AllPlacesInOneGameTests builds the copied code.</remarks>
public sealed class PlacesAloneTests : IDisposable
{
    private static readonly string Engine = SavedSchema.FindRepository();

    private readonly string game = Directory.CreateTempSubdirectory("shvlchck-place-").FullName;

    /// <summary>Gets every place that somebody has built, so a new one is tested without a change here.</summary>
    public static TheoryData<string> AllPlaces => [.. new CommonGround(Engine).Places.Select(place => place.Name)];

    public void Dispose()
    {
        Directory.Delete(game, recursive: true);
    }

    [Theory]
    [MemberData(nameof(AllPlaces))]
    public void APlaceNeedsNothingThatWasNotCopied(string name)
    {
        using StringWriter errors = new();
        Assert.Equal(ExitCode.Success, new NewCommand(TextWriter.Null, errors).Run(Engine, "Alone", game, null));
        Assert.True(new AddCommand(TextWriter.Null, errors).Add(name, game, canReplace: false) == ExitCode.Success, errors.ToString());

        string dataFolder = Path.Combine(game, "src", "data");

        // The code that is played here is that of Common Ground, whose menus have other lines than those of a new game.
        File.Copy(Path.Combine(Engine, CommonGround.GameFolder, "src", "data", "menus.json"), Path.Combine(dataFolder, "menus.json"), overwrite: true);
        using GameData data = GameData.OpenFolder(dataFolder);
        using HeadlessGame<OnePlaceGame> played = StartWithPictures(data, SpaceList.Find(name)!.Create!);
        played.Play("wait 60 steps");
        _ = played.TakeScreenshot();
    }

    private static HeadlessGame<OnePlaceGame> StartWithPictures(GameData data, Func<SpaceTools, ISpace> create)
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows drawing only on the thread that started the program.");

        try
        {
            return HeadlessGame.Start(start => new OnePlaceGame(start, create), canTakeScreenshots: true, data: data);
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
            throw;
        }
    }
}
