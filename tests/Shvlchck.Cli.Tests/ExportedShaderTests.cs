// 261230_code
// 261230_documentation
using System.Text.Json;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.External;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Asks .NET which shaders the graphics library of a program has inside, without building it.</summary>
/// <remarks>
/// Compiling an exported game takes minutes, so <c>.github/workflows/build.yml</c> looks into a real one after each push.
/// </remarks>
public sealed class ExportedShaderTests
{
    /// <summary>Draws the engine's intro, which most games do not have.</summary>
    private const string VideoShader = "Video.frag";

    private static readonly string Repository = SavedSchema.FindRepository();

    public static TheoryData<string, string> Platforms => new()
    {
        { ExportPlatform.Windows.RuntimeIdentifier, ExportPlatform.Windows.ShaderFormat },
        { ExportPlatform.MacOS.RuntimeIdentifier, ExportPlatform.MacOS.ShaderFormat },
    };

    [Theory]
    [MemberData(nameof(Platforms))]
    public async Task AnExportedGameHasEveryShaderOfItsOwnSystemButNoneForVideos(string runtimeIdentifier, string shaderFormat)
    {
        string[] shaders = await ReadShadersAsync(
            $"-p:RuntimeIdentifier={runtimeIdentifier}", BuildProperty.Set("ShvlchckShaderFormat", shaderFormat));

        Assert.Equal(ExpectedShaders(shaderFormat).Where(name => name != $"Shaders/{VideoShader}.{shaderFormat}"), shaders);
    }

    [Theory]
    [MemberData(nameof(Platforms))]
    public async Task AnExportedGameWithTheIntroHasTheShaderForVideosToo(string runtimeIdentifier, string shaderFormat)
    {
        string[] shaders = await ReadShadersAsync(
            $"-p:RuntimeIdentifier={runtimeIdentifier}",
            BuildProperty.Set("ShvlchckShaderFormat", shaderFormat),
            BuildProperty.Set("ShvlchckIntroVideo", "intro.mp4"));

        Assert.Equal(ExpectedShaders(shaderFormat), shaders);
    }

    [Fact]
    public async Task AGameRunFromTheSourceHasTheShadersOfBothSystems()
    {
        string[] shaders = await ReadShadersAsync();

        Assert.Equal(ExpectedShaders("dxil", "msl").Order(StringComparer.Ordinal), shaders);
    }

    /// <summary>One converted file for each shader in each format.</summary>
    private static IEnumerable<string> ExpectedShaders(params string[] formats)
    {
        return Directory.EnumerateFiles(Path.Combine(Repository, "src", "Shvlchck.Graphics", "Shaders"), "*.hlsl")
            .SelectMany(path => formats.Select(format => $"Shaders/{Path.GetFileNameWithoutExtension(path)}.{format}"))
            .Order(StringComparer.Ordinal);
    }

    private static async Task<string[]> ReadShadersAsync(params string[] properties)
    {
        string project = Path.Combine(Repository, "src", "Shvlchck.Graphics", "Shvlchck.Graphics.csproj");
        string answer = await new ProgramRunner().RunAsync(
            "dotnet", ["msbuild", project, "-getItem:EmbeddedResource", .. properties]);
        using JsonDocument document = JsonDocument.Parse(answer);
        return
        [
            .. document.RootElement.GetProperty("Items").GetProperty("EmbeddedResource").EnumerateArray()
                .Select(item => item.GetProperty("LogicalName").GetString()!)
                .Where(name => name.StartsWith("Shaders/", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal),
        ];
    }
}
