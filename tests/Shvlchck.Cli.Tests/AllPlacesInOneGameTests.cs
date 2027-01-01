// 270101_code
// 270101_documentation
using Shvlchck.Cli.New;
using Shvlchck.Cli.Places;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Copies every place of Common Ground into one game, builds it with the real compiler, and runs all tests that came along.</summary>
/// <remarks>This takes about two and a half minutes on a fast computer, and much longer when other tests run at the same time.</remarks>
public sealed class AllPlacesInOneGameTests : IDisposable
{
    private static readonly string Engine = SavedSchema.FindRepository();

    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public async Task AGameWithAllPlacesIsBuiltAndItsTestsPass()
    {
        string game = folder.PathTo("Everything");
        using StringWriter errors = new();
        Assert.Equal(
            ExitCode.Success, new NewCommand(TextWriter.Null, errors).Run(Engine, "Everything", game, null, "music,best-times,pictures"));
        AddCommand add = new(TextWriter.Null, errors);

        foreach (Place place in new CommonGround(Engine).Places)
        {
            Assert.True(add.Add(place.Name, game, canReplace: false) == ExitCode.Success, $"{place.Name}: {errors}");
        }

        await RealDotNet.AssertWorksAsync(game, "Passed!", "test");
    }
}
