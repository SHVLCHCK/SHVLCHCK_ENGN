// 261228_code
// 261228_documentation
using System.Text;
using System.Text.Json.Serialization;
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Tests.Data;

/// <summary>Values that are a number, a range or a curve, and groups of several kinds.</summary>
public sealed partial class AmountTests
{
    [Theory]
    [InlineData("2.5", 2.5f, 2.5f, null)]
    [InlineData("[1, 2]", 1f, 2f, null)]
    [InlineData("\"swell\"", 1f, 1f, "swell")]
    [InlineData("[\"swell\", 2.5]", 2.5f, 2.5f, "swell")]
    [InlineData("[\"swell\", 1, 3]", 1f, 3f, "swell")]
    public void EveryWayToWriteAnAmountIsReadAndWrittenAgain(string json, float from, float to, string? curve)
    {
        ShowFile file = Read($$"""{ "formatVersion": 1, "things": [ { "kind": "stone", "size": {{json}} } ] }""");

        Assert.Equal(new Amount(from, to, curve), Assert.IsType<StoneThing>(Assert.Single(file.Things)).Size);
        string written = Encoding.UTF8.GetString(ShowFile.Format.Write(file)).Replace("\n", "").Replace(" ", "");
        Assert.Contains($"\"size\":{json.Replace(" ", "")}", written);
    }

    [Theory]
    [InlineData("11", "Use 10 or less.")]
    [InlineData("\"2\"", null)]
    [InlineData("[3, 2]", "Write the smaller number first.")]
    [InlineData("[3]", "Write a single number without the [ ].")]
    [InlineData("[]", "Write two numbers, the smallest and the largest.")]
    [InlineData("[1, 2, 3]", "Write two numbers, the smallest and the largest.")]
    [InlineData("[\"swell\"]", "Write one or two numbers after the name of the curve.")]
    [InlineData("[1, 12]", "Use 10 or less.")]
    [InlineData("true", "Write a number, without quotes.")]
    public void AWrongAmountSaysHowToWriteIt(string json, string? advice)
    {
        IReadOnlyList<DataProblem> problems = Check($$"""{ "formatVersion": 1, "things": [ { "kind": "stone", "size": {{json}} } ] }""");

        if (advice is null)
        {
            Assert.Empty(problems);
        }
        else
        {
            Assert.EndsWith(advice, Assert.Single(problems).Message);
        }
    }

    [Fact]
    public void AValueThatStaysTheSameHasNoCurve()
    {
        DataProblem problem = Assert.Single(Check("""{ "formatVersion": 1, "things": [ { "kind": "bird", "speed": "swell" } ] }"""));

        Assert.Equal(
            "'things[0].speed' is \"swell\". It must be a number, or a range such as [1, 2]. This value stays the same, so it cannot have a "
                + "curve. Write a number or a range.",
            problem.Message);
    }

    [Theory]
    [InlineData("""{ "size": 1 }""", "'things[0].kind' is missing. It must be one of these names: \"stone\", \"bird\". Add it to the group that starts on this line.")]
    [InlineData("""{ "kind": "brid", "speed": 1 }""", "'things[0].kind' is \"brid\". It must be one of these names: \"stone\", \"bird\". Did you mean \"bird\"?")]
    [InlineData("""{ "kind": "bird", "size": 1, "speed": 1 }""", "There is no value named \"size\" in 'things[0]'. Remove it, or check its spelling.")]
    [InlineData("""{ "kind": "bird" }""", "'things[0].speed' is missing. It must be a number, or a range such as [1, 2]. Add it to the group that starts on this line.")]
    public void TheKindDecidesWhichValuesThereAre(string thing, string message)
    {
        Assert.Equal(message, Assert.Single(Check($$"""{ "formatVersion": 1, "things": [ {{thing}} ] }""")).Message);
    }

    [Fact]
    public void TheKindCanStandAnywhere()
    {
        ShowFile file = Read("""{ "formatVersion": 1, "things": [ { "speed": 3, "kind": "bird" } ] }""");

        Assert.Equal(new Amount(3f), Assert.IsType<BirdThing>(Assert.Single(file.Things)).Speed);
    }

    [Fact]
    public void TheCheckCommandReadsTheSameFromTheSchema()
    {
        DataFileShape shape = SchemaReader.Read(Encoding.UTF8.GetBytes(ShowFile.Format.CreateSchema()));

        KindsShape kinds = Assert.IsType<KindsShape>(Assert.IsType<ListShape>(Assert.Single(shape.Contents.Properties).Shape).Item);
        Assert.Equal("kind", kinds.KindName);
        Assert.Equal(["stone", "bird"], kinds.Kinds.Keys);
        AmountShape size = Assert.IsType<AmountShape>(kinds.Kinds["stone"].Properties[1].Shape);
        Assert.True(size.CanUseCurve);
        Assert.Equal(10, size.Number.Maximum);
        Assert.False(Assert.IsType<AmountShape>(kinds.Kinds["bird"].Properties[1].Shape).CanUseCurve);
    }

    [Fact]
    public void ARangeAlwaysTakesOneRandomNumber()
    {
        RandomNumbers one = new(5);
        RandomNumbers other = new(5);

        Assert.Equal(2f, new Amount(2f).Choose(one));
        Assert.InRange(new Amount(2f, 4f).Choose(other), 2f, 4f);
        Assert.Equal(one.NextFloat(), other.NextFloat());
    }

    private static IReadOnlyList<DataProblem> Check(string json)
    {
        return DataFileChecker.Check(Encoding.UTF8.GetBytes(json), "show.json", ShowFile.Format.Shape, otherFiles: null);
    }

    private static ShowFile Read(string json)
    {
        return ShowFile.Format.Read(Encoding.UTF8.GetBytes(json), "show.json", otherFiles: null, DataErrorCodes.MistakeInFile);
    }

    internal sealed record ShowFile
    {
        public static DataFormat<ShowFile> Format { get; } = new("show", version: 1, "For tests.", ShowJson.Default.ShowFile);

        [DataValue("The things.")]
        public required IReadOnlyList<Thing> Things { get; init; }
    }

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(StoneThing), "stone")]
    [JsonDerivedType(typeof(BirdThing), "bird")]
    internal abstract record Thing;

    internal sealed record StoneThing : Thing
    {
        [DataValue("How large it is.", Minimum = 0, Maximum = 10, CanUseCurve = true)]
        public required Amount Size { get; init; }
    }

    internal sealed record BirdThing : Thing
    {
        [DataValue("How fast it is.")]
        public required Amount Speed { get; init; }
    }

    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, AllowOutOfOrderMetadataProperties = true)]
    [JsonSerializable(typeof(ShowFile))]
    internal sealed partial class ShowJson : JsonSerializerContext;
}
