// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.TurnedEarth.Tests.Drawing;

public sealed class WayPicturesTests
{
    private static readonly GridPlace Middle = new(5, 5);
    private static readonly GridPlace Right = new(6, 5);
    private static readonly GridPlace Left = new(4, 5);
    private static readonly GridPlace Up = new(5, 6);
    private static readonly GridPlace Down = new(5, 4);

    [Fact]
    public void EachPlaceOfAWayGetsThePictureThatGoesOn()
    {
        Assert.Null(WayPictures.Find(null, Middle, null));
        Assert.Equal("way-start-up", WayPictures.Find(null, Middle, Up));
        Assert.Equal("way-end-left", WayPictures.Find(Left, Middle, null));
        Assert.Equal("way-right-left", WayPictures.Find(Left, Middle, Right));
        Assert.Equal("way-up-down", WayPictures.Find(Up, Middle, Down));
        Assert.Equal("way-down-right", WayPictures.Find(Right, Middle, Down));
        Assert.Equal("way-up-left", WayPictures.Find(Left, Middle, Up));
    }

    [Fact]
    public void ThereIsAPictureForEveryWay()
    {
        GridPlace[] sides = [Right, Left, Up, Down];
        IEnumerable<string?> found = from before in sides
                                     from after in sides
                                     where before != after
                                     select WayPictures.Find(before, Middle, after);

        Assert.All(found, picture => Assert.Contains(picture, WayPictures.All));
    }
}
