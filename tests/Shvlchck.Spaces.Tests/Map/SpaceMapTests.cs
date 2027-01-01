// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Menus;

namespace Shvlchck.Spaces.Tests.Map;

/// <summary>Where everything is on the map, and what the player selects on it.</summary>
public sealed class SpaceMapTests
{
    private static readonly MapLook Look =
        GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data")).Read(MapLook.FileName, MapLook.Format);

    [Fact]
    public void TheMapShowsEverythingInTheListAndNothingElse()
    {
        SpaceMap map = CreateMap();

        Assert.Equal(15, SpaceList.All.Count);
        Assert.Equal(
            SpaceList.Everything.Select(space => space.Name).Order(),
            map.Places.Where(place => place.Entry is not null).Select(place => place.Entry!.Name).Order());
    }

    /// <summary>Space for one more subspace in each column is left too, so that the next ones appear without a change of the numbers.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void NothingOverlapsOrLeavesThePicture(int more)
    {
        SpaceEntry[] list = [.. SpaceList.All.Select((space, index) => index < more
            ? space with { Subspaces = [.. space.Subspaces, new SpaceEntry($"{space.Name}/new", "New", "New.")] }
            : space)];
        IReadOnlyList<MapPlace> places = new SpaceMap(list, Look, new HashSet<string>()).Places;

        for (int index = 0; index < places.Count; index++)
        {
            MenuBox box = places[index].Box;
            Assert.True(box is { Left: >= 0f, Top: >= 0f } && box.Right <= Look.DesignWidth && box.Bottom <= Look.Bottom + 0.01f, $"{places[index]}");
            Assert.All(places.Skip(index + 1), other => Assert.False(Overlap(box, other.Box), $"{places[index]} covers {other}."));
        }
    }

    [Fact]
    public void NoLineCrossesABoxOfSomethingElse()
    {
        IReadOnlyList<MapPlace> places = CreateMap().Places;

        foreach (MapPlace place in places.Where(place => place.Parent is not null))
        {
            (Vector2 from, Vector2 to) = place.Line;

            for (int step = 0; step <= 200; step++)
            {
                Vector2 point = Vector2.Lerp(from, to, step / 200f);
                Assert.DoesNotContain(
                    places,
                    other => other != place && other != place.Parent
                        && point.X > other.Box.Left && point.X < other.Box.Right && point.Y > other.Box.Top && point.Y < other.Box.Bottom);
            }
        }
    }

    [Fact]
    public void EveryTextFitsIntoItsBox()
    {
        Shvlchck.Graphics.Font font = Shvlchck.Graphics.Font.Load(
            GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data")), Look.Font, graphics: null);

        foreach (MapPlace place in CreateMap().Places)
        {
            MapBoxLook box = place switch
            {
                { Entry: null } => Look.Middle,
                { IsSubspace: true } => Look.Subspace,
                { Side: MapSide.Above or MapSide.Below } => Look.Alone,
                _ => Look.Space,
            };
            float width = font.MeasureWidth(place.Entry?.Title ?? Look.Texts.Middle, box.LineHeight);
            Assert.True(width < box.Width - (box.Height / 2f), $"'{place.Entry?.Title}' is {width} wide.");
        }
    }

    [Fact]
    public void WhatHasNoFunctionInTheListIsMissing()
    {
        SpaceMap map = CreateMap();

        Assert.Equal(MapState.Built, Find(map, "fights/from-above").State);
        Assert.Equal(MapState.Built, Find(map, "fights").State);
        Assert.Equal(MapState.Missing, Find(map, "fights/in-turns-without-a-map").State);
        Assert.Equal(MapState.Missing, Find(map, "moving/climb-and-swim").State);
    }

    /// <summary>The list itself has no such space any more, so this one is made up.</summary>
    [Fact]
    public void ASpaceWithoutAnyBuiltSubspaceIsMissingToo()
    {
        SpaceEntry space = new("new", "New", "New.") { Subspaces = [new SpaceEntry("new/one", "One", "One.")] };
        SpaceMap map = new([.. SpaceList.All, space], Look, new HashSet<string>());

        Assert.Equal(MapState.Missing, Find(map, "new").State);
        Assert.Equal(MapState.Missing, Find(map, "new/one").State);
    }

    [Fact]
    public void ASubspaceWhoseTestsFailMakesItsSpaceRedToo()
    {
        SpaceMap map = CreateMap("fights/from-above");

        Assert.Equal(MapState.Failing, Find(map, "fights/from-above").State);
        Assert.Equal(MapState.Failing, Find(map, "fights").State);
        Assert.Equal(MapState.Built, Find(map, "moving").State);
    }

    [Fact]
    public void TheArrowKeysLeadToEverythingAndBackToTheMiddle()
    {
        SpaceMap map = CreateMap();
        HashSet<MapPlace> found = [map.Middle];
        Queue<MapPlace> open = new(found);

        while (open.TryDequeue(out MapPlace? place))
        {
            foreach (MapSide direction in (MapSide[])[MapSide.Above, MapSide.Below, MapSide.Left, MapSide.Right])
            {
                if (map.FindNext(place, direction) is MapPlace next && found.Add(next))
                {
                    open.Enqueue(next);
                }
            }
        }

        Assert.Equal(map.Places.Count, found.Count);
        Assert.Equal(map.Middle, map.FindNext(map.FindNext(Find(map, "fights/on-a-grid"), MapSide.Right), MapSide.Right));
        Assert.Equal(map.Middle, map.FindNext(map.FindNext(Find(map, "racing/driving"), MapSide.Left), MapSide.Left));
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(2560, 1440)]
    [InlineData(1000, 1000)]
    public void AClickChoosesWhatIsBelowTheMouse(int width, int height)
    {
        SpaceMap map = CreateMap();
        MapMenu menu = new(map, Look);
        ScreenSize screen = new(width, height);
        DesignFit fit = DesignFit.Create(Look.DesignWidth, Look.DesignHeight, screen);

        foreach (MapPlace place in map.Places)
        {
            MenuInput click = new() { Pointer = fit.ToScreen(place.Box.Center), ScreenSize = screen, IsClickPressed = true };
            Assert.Equal(place, menu.Step(click).Chosen);
            Assert.Equal(place, menu.Selected);
        }

        MenuInput beside = new() { Pointer = Vector2.Zero, ScreenSize = screen, IsClickPressed = true };
        Assert.Null(menu.Step(beside).Chosen);
    }

    [Fact]
    public void AMouseThatLiesStillLeavesTheSelectionToTheKeys()
    {
        SpaceMap map = CreateMap();
        MapMenu menu = new(map, Look);
        MenuInput still = new() { Pointer = Find(map, "moving").Box.Center, ScreenSize = new ScreenSize(1280, 720) };

        Assert.True(menu.Step(still with { HasMouseMoved = true }).HasMoved);
        Assert.Equal("moving", menu.Selected.Entry!.Name);
        _ = menu.Step(still with { IsDownPressed = true });
        _ = menu.Step(still);

        Assert.Equal("fights", menu.Selected.Entry!.Name);
    }

    private static SpaceMap CreateMap(params string[] failing)
    {
        return new SpaceMap(SpaceList.All, Look, failing.ToHashSet());
    }

    private static MapPlace Find(SpaceMap map, string name)
    {
        return map.Places.Single(place => place.Entry?.Name == name);
    }

    private static bool Overlap(MenuBox one, MenuBox other)
    {
        return one.Left < other.Right && other.Left < one.Right && one.Top < other.Bottom && other.Top < one.Bottom;
    }
}
