// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.PaintedPlaces.Tests;

/// <summary>The file with the places, and what is wrong in it.</summary>
public sealed class PaintedPlaceSetTests : IDisposable
{
    private readonly TestPlaces folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((PaintedPlacesFile.Format.CreateSchema(), "schemas/painted-places.schema.json"));
    }

    [Fact]
    public void TheFirstOtherPlaceWhoseFactsAreAllSetShows()
    {
        PaintedPlaceSet places = folder.Load();

        Assert.Equal(["hill-day", "hill-night", "room"], places.Names);
        Assert.Equal("hill-day", places.FindShown("hill-day", new HashSet<string> { "tired" }));
        Assert.Equal("hill-night", places.FindShown("hill-day", new HashSet<string> { "late" }));
        Assert.Equal("room", places.FindShown("hill-day", new HashSet<string> { "late", "tired" }));
        Assert.Equal("room", places.FindShown("room", new HashSet<string> { "late", "tired" }));
        Assert.Contains("hill-day, hill-night, room", Assert.Throws<ArgumentException>(() => places.FindShown("rom", new HashSet<string>())).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"picture\": \"room\", \"light\": \"night\"", "\"picture\": \"rooom\", \"light\": \"night\"", "There is no picture 'rooom'. Add it, or use one of these: hill, room.")]
    [InlineData("\"picture\": \"room\", \"light\": \"night\"", "\"picture\": \"room\", \"light\": \"nigt\"", "There is no light 'nigt'. Add it, or use one of these: day, night.")]
    [InlineData("\"thing\": \"cup\"", "\"thing\": \"moon\"", "The thing 'moon' belongs to the picture 'hill', but this place has 'room'.")]
    [InlineData("\"thing\": \"cup\"", "\"thing\": \"mug\"", "There is no thing 'mug'.")]
    [InlineData("\"thing\": \"moon\"", "\"thing\": \"fire\"", "The thing 'fire' is there twice.")]
    [InlineData("[\"rain\"]", "[\"snow\"]", "There is no air 'snow'. Add it, or use one of these: rain.")]
    [InlineData("\"wind\": 10, \"layer\": 0", "\"wind\": 10, \"layer\": 1", "The air 'rain' is on the layer 1, but the last one of the picture 'room' is 0.")]
    [InlineData("\"picture\": \"hill\", \"layer\": 1", "\"picture\": \"hill\", \"layer\": 3", "The thing 'fire' is on the layer 3, but the last one of the picture 'hill' is 2.")]
    [InlineData("\"picture\": \"hill\", \"layer\": 1", "\"picture\": \"hil\", \"layer\": 1", "There is no picture 'hil'.")]
    [InlineData("{ \"x\": 10, \"y\": 0, \"width\": 10, \"height\": 20 }", "{ \"x\": 15, \"y\": 0, \"width\": 10, \"height\": 20 }", "This part is not inside 'thing.png', which is 20 pixels wide and 20 high.")]
    [InlineData("{ \"x\": 10, \"y\": 0, \"width\": 10, \"height\": 20 }", "{ \"x\": 10, \"y\": 0, \"width\": 5, \"height\": 20 }", "This part has another size than the first one.")]
    [InlineData(", \"secondsPerFrame\": 0.5", "", "Say with 'secondsPerFrame' how long each one shows.")]
    [InlineData("[ { \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 20 }, { \"x\": 10, \"y\": 0, \"width\": 10, \"height\": 20 } ]", "[]", "The thing 'fire' has no frames.")]
    [InlineData("\"place\": \"hill-night\"", "\"place\": \"hill-nigth\"", "There is no place 'hill-nigth'.")]
    [InlineData("\"needs\": [\"late\"]", "\"needs\": []", "Without a fact, this place would always show.")]
    [InlineData("\"from\": { \"left\": -10, \"bottom\": 0, \"width\": 20, \"height\": 0 },", "", "Something flies up, but 'from' does not say where.")]
    [InlineData("[ { \"picture\": \"back.png\", \"speed\": 0.5 } ]", "[]", "The picture 'room' has 0 layers, but it needs from 1 to 20.")]
    public void EachMistakeIsFoundWithItsPlace(string right, string wrong, string message)
    {
        Assert.Contains(right, TestPlaces.Usual, StringComparison.Ordinal);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => folder.Load(TestPlaces.Usual.Replace(right, wrong, StringComparison.Ordinal)));

        Assert.Equal("SHV40001", mistake.Code);
        Assert.Contains(message, mistake.Message, StringComparison.Ordinal);
        Assert.Matches(@"^SHV40001: places\.json, line \d+, column \d+: ", mistake.Message);
    }

    [Fact]
    public void AMissingPictureIsFoundAtTheStart()
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(
            () => folder.Load(TestPlaces.Usual.Replace("front.png", "frnt.png", StringComparison.Ordinal)));

        Assert.Contains("frnt.png", mistake.Message, StringComparison.Ordinal);
    }
}
