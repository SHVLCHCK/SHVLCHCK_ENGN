// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Tests;

/// <summary>Where the walk goes, and in which order.</summary>
public sealed class RouteTests
{
    private static readonly WalkFolders Folders = WalkFolders.Find();
    private static readonly SpacesWalk Spaces = new(Folders.SpacesSource);

    [Fact]
    public void TheWalkGoesIntoEverySpaceThatIsBuiltInTheOrderOfTheList()
    {
        string[] built = [.. SpaceList.Everything.Where(space => space.Create is not null).Select(space => "spaces/" + space.Name)];

        Assert.Equal(["spaces/map", .. built], Spaces.Stops.Select(stop => stop.Name));
    }

    [Fact]
    public void EachDeviceGetsManySpaces()
    {
        Assert.All(Enum.GetValues<Manner>(), manner => Assert.InRange(Spaces.Stops.Count(stop => stop.Manner == manner), 8, 20));
    }

    [Fact]
    public void EachSpaceNamesThePartsOfTheEngineThatItShows()
    {
        Assert.All(Spaces.Stops, stop => Assert.NotEmpty(stop.Parts));
        Assert.Contains("Fights", Spaces.Stops.Single(stop => stop.Name == "spaces/fights/from-above").Parts);
    }

    [Fact]
    public void TheArrowKeysLeadFromTheMiddleToEverySpace()
    {
        using GameData data = GameData.Open(typeof(SpacesGame).Assembly);
        SpaceMap map = new(SpaceList.All, data.Read(MapLook.FileName, MapLook.Format), new HashSet<string>());

        Assert.All(map.Places, place =>
        {
            IReadOnlyList<MapSide>? way = MapWay.Find(map, map.Middle, place);
            Assert.NotNull(way);
            Assert.Same(place, way.Aggregate(map.Middle, map.FindNext));
        });
    }

    [Fact]
    public void StarterEndsWithTheClosedWindow()
    {
        Assert.Equal("starter/close-window", new StarterWalk().Stops[^1].Name);
    }

    /// <summary>Otherwise the folder keeps the pictures of spaces that are gone or have another name.</summary>
    [Fact]
    public void EveryGoodPictureBelongsToAStop()
    {
        string[] names = [.. Spaces.Stops.Concat(new StarterWalk().Stops).Select(stop => stop.Name)];
        IEnumerable<string> files = Directory.EnumerateFiles(Folders.Good, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Folders.Good, file).Replace('\\', '/').Split('.')[0]);

        Assert.Empty(files.Except(names));
    }

    [Theory]
    [InlineData("the-crowd", "TheCrowd")]
    [InlineData("fights/in-a-3d-room", "Fights/InA3dRoom")]
    public void ANameLeadsToTheFolderWithTheCode(string name, string folder)
    {
        Assert.Equal(folder, UsedParts.GetFolder(name));
        Assert.True(Directory.Exists(Path.Combine(Folders.SpacesSource, folder)));
    }
}
