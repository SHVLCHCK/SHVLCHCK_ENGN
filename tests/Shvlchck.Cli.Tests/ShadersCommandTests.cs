// 261229_code
// 261229_documentation
using System.Net;
using System.Text.RegularExpressions;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.External;
using Shvlchck.Cli.Setup;
using Shvlchck.Cli.Shaders;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

public sealed class ShadersCommandTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly FakeDownloads downloads = new(HttpStatusCode.OK, []);
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    public ShadersCommandTests()
    {
        File.WriteAllText(folder.PathTo("Shvlchck.slnx"), "");
        Directory.CreateDirectory(ShaderFolder);
        File.WriteAllText(Path.Combine(ShaderFolder, "Star.vert.hlsl"), "vertex\nshader\n");
        File.WriteAllText(Path.Combine(ShaderFolder, "Star.frag.hlsl"), "fragment shader");
        MarkConverterAsBuilt();
    }

    private string ShaderFolder => ShadersCommand.GetShaderFolder(folder.FullPath);

    private string ConvertedFolder => ShadersCommand.GetConvertedFolder(ShaderFolder);

    public void Dispose()
    {
        folder.Dispose();
        downloads.Dispose();
    }

    [Fact]
    public async Task EveryShaderIsConvertedForBothSystems()
    {
        int exitCode = await RunAsync(ExportPlatform.Windows, ConvertPretendShader);

        Assert.Equal("", errors.ToString());
        Assert.Equal(ExitCode.Success, exitCode);
        Assert.Equal(
            ["Star.frag.dxil", "Star.frag.msl", "Star.vert.dxil", "Star.vert.msl", ShaderRecord.FileName],
            Directory.GetFiles(ConvertedFolder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task TheRecordChangesWithTheSourceButNotWithItsLineEndings()
    {
        await RunAsync(ExportPlatform.Windows, ConvertPretendShader);
        string record = ReadRecord();

        File.WriteAllText(Path.Combine(ShaderFolder, "Star.vert.hlsl"), "vertex\r\nshader\r\n");
        Assert.Equal(record, ShaderRecord.Create(ShaderFolder, ShaderConverterSource.Pinned));

        File.WriteAllText(Path.Combine(ShaderFolder, "Star.vert.hlsl"), "other\nshader\n");
        Assert.NotEqual(record, ShaderRecord.Create(ShaderFolder, ShaderConverterSource.Pinned));
    }

    /// <summary>A shader that includes a file is out of date when only that file changes.</summary>
    [Fact]
    public async Task TheRecordChangesWithAPartThatShadersShare()
    {
        string sharedPart = Path.Combine(ShaderFolder, "Glow.hlsli");
        File.WriteAllText(sharedPart, "glow\n");
        await RunAsync(ExportPlatform.Windows, ConvertPretendShader);
        string record = ReadRecord();
        Assert.False(File.Exists(Path.Combine(ConvertedFolder, "Glow.dxil")));

        File.WriteAllText(sharedPart, "more glow\n");

        Assert.NotEqual(record, ShaderRecord.Create(ShaderFolder, ShaderConverterSource.Pinned));
    }

    [Fact]
    public async Task AMistakeInAShaderIsShownAndLeavesNoRecord()
    {
        int exitCode = await RunAsync(
            ExportPlatform.Windows, (_, _) => throw new ProgramFailedException("Star.frag.hlsl:3: unknown word"));

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("Star.frag.hlsl:3: unknown word", errors.ToString());
        Assert.False(File.Exists(Path.Combine(ConvertedFolder, ShaderRecord.FileName)));
    }

    [Fact]
    public async Task OtherSystemsAreToldToUseWindows()
    {
        int exitCode = await RunAsync(ExportPlatform.MacOS, ConvertPretendShader);

        Assert.Equal(ExitCode.Failed, exitCode);
        Assert.Contains("on Windows only", errors.ToString());
    }

    [Fact]
    public void TheConvertedShadersInTheRepositoryAreUpToDate()
    {
        string shaderFolder = ShadersCommand.GetShaderFolder(SavedSchema.FindRepository());
        string convertedFolder = ShadersCommand.GetConvertedFolder(shaderFolder);
        string record = File.ReadAllText(Path.Combine(convertedFolder, ShaderRecord.FileName)).ReplaceLineEndings("\n");

        Assert.True(
            record == ShaderRecord.Create(shaderFolder, ShaderConverterSource.Pinned),
            "A shader changed after the last conversion. Run: dotnet run --project tools/Shvlchck.Cli -- shaders");

        foreach (string shaderPath in ShaderRecord.FindShaders(shaderFolder))
        {
            string shaderName = Path.GetFileNameWithoutExtension(shaderPath);
            Assert.True(File.Exists(Path.Combine(convertedFolder, shaderName + ".dxil")));
            Assert.True(File.Exists(Path.Combine(convertedFolder, shaderName + ".msl")));
        }
    }

    /// <summary>The converter has given two textures the same place before, and no program on Windows notices that.</summary>
    [Fact]
    public void EveryTextureHasTheSamePlaceOnAMac()
    {
        string shaderFolder = ShadersCommand.GetShaderFolder(SavedSchema.FindRepository());
        string convertedFolder = ShadersCommand.GetConvertedFolder(shaderFolder);

        foreach (string shaderPath in ShaderRecord.FindShaders(shaderFolder))
        {
            ILookup<string, string> places = FindTexturePlaces(shaderPath).ToLookup(place => place.Name, place => place.Number);
            string shaderName = Path.GetFileNameWithoutExtension(shaderPath);
            string converted = File.ReadAllText(Path.Combine(convertedFolder, shaderName + ".msl"));

            Match[] textures = Regex.Matches(converted, @"(\w+) \[\[texture\((\d+)\)\]\]").ToArray();

            Assert.Distinct(textures.Select(texture => texture.Groups[2].Value));
            Assert.All(textures, texture => Assert.Contains(texture.Groups[2].Value, places[texture.Groups[1].Value]));
        }
    }

    /// <summary>
    /// The converter has written the kind of memory in front of a value, as in <c>constant float4*(a, b, c, d)</c>. A Mac refuses the whole
    /// shader then, and no program on Windows reads these files.
    /// </summary>
    [Fact]
    public void NoShaderForAMacHasAPointerWhereAValueBelongs()
    {
        string convertedFolder = ShadersCommand.GetConvertedFolder(ShadersCommand.GetShaderFolder(SavedSchema.FindRepository()));

        IEnumerable<string> mistakes = Directory.GetFiles(convertedFolder, "*.msl")
            .SelectMany(path => FindPointersAsValues(File.ReadAllText(path)).Select(mistake => $"{Path.GetFileName(path)}: {mistake}"));

        Assert.True(
            !mistakes.Any(),
            "A Mac refuses these shaders. Read the row of the matrix once, before any branch, and convert again:\n"
                + string.Join('\n', mistakes));
    }

    [Theory]
    [InlineData("_214 = constant float4*(Scene.WorldToClip[0][3u], Scene.WorldToClip[1][3u]);", 1)]
    [InlineData("_7 = device float3&(_5);", 1)]
    [InlineData("_214 = float4(Scene.WorldToClip[0][3u], Scene.WorldToClip[1][3u]);", 0)]
    [InlineData("vertex main0_out main0(main0_in in [[stage_in]], constant type_Scene& Scene [[buffer(0)]])", 0)]
    [InlineData("return reinterpret_cast<thread const depth2d<T> &>(t);", 0)]
    public void APointerWhereAValueBelongsIsFound(string line, int expectedCount)
    {
        Assert.Equal(expectedCount, FindPointersAsValues(line).Count());
    }

    /// <summary>Finds a kind of memory and a type with <c>*</c> or <c>&amp;</c> that are used like a function.</summary>
    private static IEnumerable<string> FindPointersAsValues(string converted)
    {
        return Regex.Matches(converted, @"\b(constant|device|thread|threadgroup)\s+(const\s+)?\w+\s*[*&]\s*\(").Select(match => match.Value);
    }

    /// <summary>
    /// Reads the places of the textures from a shader and from everything that it includes. A name has two when only a defined word chooses
    /// between them.
    /// </summary>
    private static IEnumerable<(string Name, string Number)> FindTexturePlaces(string shaderPath)
    {
        string source = File.ReadAllText(shaderPath);
        string folder = Path.GetDirectoryName(shaderPath)!;

        return Regex.Matches(source, @"(\w+) : register\(t(\d+)")
            .Select(match => (match.Groups[1].Value, match.Groups[2].Value))
            .Concat(Regex.Matches(source, "#include \"(.+)\"")
                .SelectMany(include => FindTexturePlaces(Path.Combine(folder, include.Groups[1].Value))));
    }

    /// <summary>Writes the file that the real converter would write.</summary>
    private static string ConvertPretendShader(string program, IReadOnlyList<string> arguments)
    {
        Assert.Equal(ShaderConverterBuilder.ProgramFileName, Path.GetFileName(program));
        Assert.Equal("-o", arguments[1]);
        Assert.Equal(["-I", Path.GetDirectoryName(arguments[0])!], arguments.Skip(3));
        File.WriteAllText(arguments[2], "converted");
        return "";
    }

    private Task<int> RunAsync(ExportPlatform platform, Func<string, IReadOnlyList<string>, string> runProgram)
    {
        FakePrograms programs = new(runProgram);
        ShaderConverterBuilder converterBuilder = new(
            new VerifiedDownloader(new HttpClient(downloads)), new CMakeFinder(programs, null), programs, output);
        return new ShadersCommand(converterBuilder, programs, () => platform, output, errors).RunAsync(folder.FullPath);
    }

    /// <summary>Leaves the receipt of a finished build, so that the command does not start a real one.</summary>
    private void MarkConverterAsBuilt()
    {
        string programFolder = ShaderConverterBuilder.GetProgramFolder(folder.FullPath);
        Directory.CreateDirectory(programFolder);
        File.WriteAllText(
            Path.Combine(programFolder, ShaderConverterBuilder.ReceiptFileName),
            string.Join('\n', ShaderConverterSource.Pinned.Parts.Select(part => part.Sha256)));
    }

    private string ReadRecord()
    {
        return File.ReadAllText(Path.Combine(ConvertedFolder, ShaderRecord.FileName));
    }
}
