// 261230_code
// 261230_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Enemies.Tests;

/// <summary>The file with the enemies, and the enemies and weapons on trial. See Trials/README.md.</summary>
public sealed class EnemiesFileTests : IDisposable
{
    private static readonly string TrialFolder = Path.Combine(AppContext.BaseDirectory, "Trials");
    private readonly TemporaryFolder folder = new();

    public static TheoryData<string> ReadyFiles => [.. ListFiles("ready")];

    public static TheoryData<string> WaitingFiles => [.. ListFiles("waiting")];

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((EnemiesFile.Format.CreateSchema(), "schemas/enemies.schema.json"));
    }

    [Theory]
    [MemberData(nameof(ReadyFiles))]
    public void WhatIsReadyCanBeRead(string fileName)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(TrialFolder, "ready"));
        Read(data, fileName);
    }

    /// <summary>When this fails, the format has learned something. Move the file to the folder "ready" then.</summary>
    [Theory]
    [MemberData(nameof(WaitingFiles))]
    public void WhatWaitsNeedsPartsThatComeLater(string fileName)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(TrialFolder, "waiting"));
        Assert.Throws<ShvlchckException>(() => Read(data, fileName));
    }

    [Fact]
    public void AWrongNameIsFoundWithItsPlace()
    {
        File.WriteAllText(
            folder.PathTo("enemies.json"),
            File.ReadAllText(Path.Combine(TrialFolder, "ready", "crowds.enemies.json")).Replace("\"rat\"", "\"Rat\"", StringComparison.Ordinal));
        using GameData data = GameData.OpenFolder(folder.FullPath);

        string message = Assert.Throws<ShvlchckException>(() => EnemiesFile.Load(data, "enemies.json")).Message;
        Assert.Contains("SHV20001", message, StringComparison.Ordinal);
        Assert.Contains("enemies.json, line 5, column 6: An enemy cannot have the name 'Rat'.", message, StringComparison.Ordinal);
    }

    private static IEnumerable<string> ListFiles(string kind)
    {
        return Directory.GetFiles(Path.Combine(TrialFolder, kind)).Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal);
    }

    private static void Read(GameData data, string fileName)
    {
        if (fileName.EndsWith(".enemies.json", StringComparison.Ordinal))
        {
            Assert.NotEmpty(EnemiesFile.Load(data, fileName).Enemies);
        }
        else
        {
            Assert.NotEmpty(MovesFile.Load(data, fileName).Moves);
        }
    }
}
