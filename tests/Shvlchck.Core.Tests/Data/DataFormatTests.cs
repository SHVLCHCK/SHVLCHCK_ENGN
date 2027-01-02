// 270101_code
// 270101_documentation
using System.Numerics;
using System.Text;
using System.Text.Json.Serialization;
using Shvlchck.Core.Data;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Core.Tests.Data;

public sealed partial class DataFormatTests
{
    private static readonly DataFileIndex OtherFiles = new(["art/wall.png"]);

    [Fact]
    public void EveryKindOfValueIsRead()
    {
        LevelFile level = Read(LevelFile.Good);

        Assert.Equal("First", level.Name);
        Assert.False(level.IsSecret);
        Assert.Equal(7.5f, level.BallSpeed);
        Assert.Equal(3, level.Lives);
        Assert.Equal(Mood.VeryCalm, level.Mood);
        Assert.Equal("art/wall.png", level.Picture);
        Assert.Equal(new Color(43 / 255f, 43 / 255f, 43 / 255f, 128 / 255f), level.Background);
        Assert.Equal([new Brick { Color = "red", Hits = 1 }, new Brick { Color = "blue", Hits = 2 }], level.Bricks);
        Assert.Equal(300, level.Scores["gold"]);
        Assert.Null(level.Hint);
        Assert.Null(level.TimeLimit);
    }

    [Fact]
    public void WhatIsWrittenCanBeReadAgain()
    {
        LevelFile level = Read(LevelFile.Good) with { Hint = "Größe \"3\"", TimeLimit = 60 };

        string json = Encoding.UTF8.GetString(LevelFile.Format.Write(level));
        LevelFile again = Read(json);

        Assert.Contains("\"formatVersion\": 2", json);
        Assert.Contains("Größe", json);
        Assert.Contains("\"#2b2b2b80\"", json);
        Assert.Equal(level.Hint, again.Hint);
        Assert.Equal(level.TimeLimit, again.TimeLimit);
        Assert.Equal(level.Bricks, again.Bricks);
    }

    [Fact]
    public void ValuesThatAreNullAreLeftOut()
    {
        Assert.DoesNotContain("hint", Encoding.UTF8.GetString(LevelFile.Format.Write(Read(LevelFile.Good))));
    }

    [Fact]
    public void AnErrorListsEveryMistakeAfterTheCode()
    {
        string bad = LevelFile.Good.Replace("\"lives\": 3", "\"lives\": 30").Replace("7.5", "true");

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => Read(bad));

        Assert.Equal("SHV3001", error.Code);
        Assert.Contains("level.json, line 6: 'ballSpeed' is true.", error.Message);
        Assert.Contains("level.json, line 7: 'lives' is 30.", error.Message);
    }

    [Fact]
    public void TheSavedSchemaOfGameFilesIsCurrent()
    {
        SavedSchema.AssertAreCurrent((GameFile.Format.CreateSchema(), "schemas/game.schema.json"));
    }

    [Fact]
    public void TheSavedSchemaOfInputFilesIsCurrent()
    {
        SavedSchema.AssertAreCurrent((InputFile.Format.CreateSchema(), "schemas/input.schema.json"));
    }

    [Fact]
    public void ASchemaKeepsEveryRule()
    {
        AssertSurvivesSchema(LevelFile.Format);
        AssertSurvivesSchema(GameFile.Format);
        AssertSurvivesSchema(InputFile.Format);
    }

    [Theory]
    [InlineData("\"type\": \"boolean\"", "\"type\": \"boolean\", \"oneOf\": []")]
    [InlineData("\"additionalProperties\": false", "\"additionalProperties\": true")]
    [InlineData("\"type\": \"boolean\"", "\"type\": \"null\"")]
    [InlineData("\"const\": 2", "\"type\": \"integer\"")]
    [InlineData("\"title\"", "title")]
    public void ASchemaThatWasChangedByHandIsRefused(string original, string changed)
    {
        string schema = LevelFile.Format.CreateSchema();
        Assert.Contains(original, schema);

        Assert.Throws<FormatException>(() => SchemaReader.Read(Encoding.UTF8.GetBytes(schema.Replace(original, changed))));
    }

    [Theory]
    [InlineData("sounds/bang.wav", null)]
    [InlineData("effects/bang.json", null)]
    [InlineData("sounds/bang.ogg", "Name a file that ends in .wav or .json.")]
    [InlineData("sounds/other.json", "sounds/other.json")]
    public void AValueCanNameTwoKindsOfFiles(string name, string? expected)
    {
        DataFormat<Named> format = new("a", 1, "A.", BadJson.Default.Named);
        DataFileIndex files = new(["sounds/bang.wav", "effects/bang.json", "sounds/bang.ogg"]);
        byte[] contents = Encoding.UTF8.GetBytes($$"""{ "formatVersion": 1, "sound": "{{name}}" }""");
        AssertSurvivesSchema(format);
        DataProblem? problem = DataFileChecker.Check(contents, "a.json", format.Shape, files).SingleOrDefault();

        Assert.Equal(expected is null, problem is null);
        Assert.Contains(expected ?? "", problem?.Message ?? "");
    }

    [Theory]
    [InlineData("art/wall.png", null)]
    [InlineData("art/wall.jpg", null)]
    [InlineData("art/wall.gif", "the name of a .png or .jpg file in the data folder, such as folder/name.png. Name a file that ends in .png or .jpg.")]
    public void APlaceForAPngPictureTakesAJpgPictureToo(string name, string? expected)
    {
        DataFileIndex files = new(["art/wall.png", "art/wall.jpg", "art/wall.gif"]);
        byte[] contents = Encoding.UTF8.GetBytes(LevelFile.Good.Replace("art/wall.png", name));
        DataProblem? problem = DataFileChecker.Check(contents, "level.json", LevelFile.Format.Shape, files).SingleOrDefault();

        Assert.Equal(expected is null, problem is null);
        Assert.Contains(expected ?? "", problem?.Message ?? "");
    }

    /// <summary>Players keep saved games for years, so a new version has to read the older ones too.</summary>
    [Theory]
    [InlineData(1, "from 2 to 4")]
    [InlineData(2, null)]
    [InlineData(4, null)]
    [InlineData(5, "from 2 to 4")]
    public void AFormatCanReadOlderVersions(int version, string? expected)
    {
        DataFormat<Brick> format = CreateGrowing(brick => brick.Hits > 1 ? 4 : 2);
        byte[] contents = Encoding.UTF8.GetBytes($$"""{ "formatVersion": {{version}}, "color": "red", "hits": 1 }""");

        if (expected is null)
        {
            Assert.Equal("red", format.Read(contents, "a.json", OtherFiles, "SHV3001").Color);
        }
        else
        {
            Assert.Contains(expected, Assert.Throws<ShvlchckException>(() => format.Read(contents, "a.json", OtherFiles, "SHV3001")).Message);
        }
    }

    [Fact]
    public void WhatHasNothingNewIsWrittenInTheOlderVersion()
    {
        DataFormat<Brick> format = CreateGrowing(brick => brick.Hits > 1 ? 4 : 2);

        Assert.Contains("\"formatVersion\": 2", Encoding.UTF8.GetString(format.Write(new Brick { Color = "red", Hits = 1 })));
        Assert.Contains("\"formatVersion\": 4", Encoding.UTF8.GetString(format.Write(new Brick { Color = "red", Hits = 3 })));
        AssertSurvivesSchema(format);
        Assert.Throws<InvalidOperationException>(() => CreateGrowing(_ => 1).Write(new Brick { Color = "red", Hits = 1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DataFormat<Brick>("a", 2, "A.", LevelJson.Default.Brick) { OldestVersion = 3 });
    }

    [Fact]
    public void AnOlderFileGetsTheAdviceOfItsFormat()
    {
        byte[] older = Encoding.UTF8.GetBytes("""{ "formatVersion": 1, "color": "red", "hits": 1 }""");
        DataFormat<Brick> without = new("brick", 2, "A brick.", LevelJson.Default.Brick);
        DataFormat<Brick> with = new("brick", 2, "A brick.", LevelJson.Default.Brick) { AdviceForOlder = "Since version 2, 'paint' is called 'color'." };

        Assert.Contains("It must be 2. The file was made for an older version", Assert.Throws<ShvlchckException>(() => without.Read(older, "brick.json", null, "SHV3001")).Message);
        Assert.EndsWith("It must be 2. Since version 2, 'paint' is called 'color'.", Assert.Throws<ShvlchckException>(() => with.Read(older, "brick.json", null, "SHV3001")).Message);
    }

    /// <summary>The check command knows only the schema.</summary>
    [Fact]
    public void TheSchemaHasTheAdviceForOlderFilesToo()
    {
        const string Advice = "Since version 2, 'paint' is called 'color'.";
        byte[] older = Encoding.UTF8.GetBytes("""{ "formatVersion": 1, "color": "red", "hits": 1 }""");
        DataFormat<Brick> format = new("brick", 2, "A brick.", LevelJson.Default.Brick) { AdviceForOlder = Advice };
        DataFileShape shape = SchemaReader.Read(Encoding.UTF8.GetBytes(format.CreateSchema()));

        DataProblem problem = Assert.Single(DataFileChecker.Check(older, "brick.json", shape, otherFiles: null));

        Assert.EndsWith(Advice, problem.Message);
        AssertSurvivesSchema(format);
        Assert.DoesNotContain("$comment", new DataFormat<Brick>("brick", 2, "A brick.", LevelJson.Default.Brick).CreateSchema());
    }

    private static DataFormat<Brick> CreateGrowing(Func<Brick, int> chooseVersion)
    {
        return new DataFormat<Brick>("brick", 4, "A brick.", LevelJson.Default.Brick) { OldestVersion = 2, ChooseVersion = chooseVersion };
    }

    [Fact]
    public void TypesThatCannotWorkAreExplainedToTheProgrammer()
    {
        AssertRefused("needs a [DataValue", new DataFormat<Undescribed>("a", 1, "A.", BadJson.Default.Undescribed));
        AssertRefused("data files do not support", new DataFormat<Dated>("a", 1, "A.", BadJson.Default.Dated));
        AssertRefused("Placed.place is a System.Numerics.Vector2", new DataFormat<Placed>("a", 1, "A.", BadJson.Default.Placed));
        AssertRefused("contains itself", new DataFormat<Endless>("a", 1, "A.", BadJson.Default.Endless));
        AssertRefused("cannot be set", new DataFormat<Calculated>("a", 1, "A.", BadJson.Default.Calculated));
        AssertRefused("needs both Pattern and PatternMeaning", new DataFormat<Unexplained>("a", 1, "A.", BadJson.Default.Unexplained));
        AssertRefused("has OtherFileExtension, but no FileExtension", new DataFormat<HalfNamed>("a", 1, "A.", BadJson.Default.HalfNamed));
        AssertRefused("DataEnumConverter<DayOfWeek>", new DataFormat<Weekly>("a", 1, "A.", BadJson.Default.Weekly));
        AssertRefused("must start with a lowercase letter", new DataFormat<Weekly>("a", 1, "A.", CapitalJson.Default.Weekly));
    }

    private static void AssertSurvivesSchema<T>(DataFormat<T> format)
        where T : class
    {
        string schema = format.CreateSchema();
        DataFileShape shape = SchemaReader.Read(Encoding.UTF8.GetBytes(schema));

        Assert.Equal(schema, SchemaWriter.Write(shape));
    }

    private static void AssertRefused<T>(string expectedMessage, DataFormat<T> format)
        where T : class
    {
        Assert.Contains(expectedMessage, Assert.Throws<NotSupportedException>(format.CreateSchema).Message);
    }

    private static LevelFile Read(string json)
    {
        return LevelFile.Format.Read(Encoding.UTF8.GetBytes(json), "level.json", OtherFiles, "SHV3001");
    }

    internal sealed record Undescribed(string Name);

    internal sealed record Placed([property: DataValue("A place.")] Vector2 Place);

    internal sealed record Dated([property: DataValue("A day.")] DateTime Day);

    internal sealed record Endless([property: DataValue("The next one.")] Endless Next, [property: DataValue("A number.")] int Number);

    internal sealed record Calculated
    {
        [DataValue("The total.")]
        public int Total => 3;
    }

    internal sealed record Unexplained([property: DataValue("A name.", Pattern = "a")] string Name);

    internal sealed record Named([property: DataValue("A sound.", FileExtension = ".wav", OtherFileExtension = ".json")] string Sound);

    internal sealed record HalfNamed([property: DataValue("A sound.", OtherFileExtension = ".json")] string Sound);

    internal sealed record Weekly([property: DataValue("A day.")] DayOfWeek Day);

    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    [JsonSerializable(typeof(Undescribed))]
    [JsonSerializable(typeof(Dated))]
    [JsonSerializable(typeof(Placed))]
    [JsonSerializable(typeof(Endless))]
    [JsonSerializable(typeof(Calculated))]
    [JsonSerializable(typeof(Unexplained))]
    [JsonSerializable(typeof(Named))]
    [JsonSerializable(typeof(HalfNamed))]
    [JsonSerializable(typeof(Weekly))]
    private sealed partial class BadJson : JsonSerializerContext;

    [JsonSerializable(typeof(Weekly))]
    private sealed partial class CapitalJson : JsonSerializerContext;
}
