// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Menus;

namespace Shvlchck.Games.Spaces.Map;

/// <summary>How far something on the map is.</summary>
internal enum MapState
{
    Built,

    /// <summary>Nobody has built it. The map draws it dashed.</summary>
    Missing,

    /// <summary>It is built, but its tests fail.</summary>
    Failing,
}

/// <summary>On which side of the middle something is.</summary>
internal enum MapSide
{
    Middle,
    Left,
    Right,
    Above,
    Below,
}

/// <summary>A box on the map, with a line to its parent.</summary>
/// <param name="Entry">The space or subspace, or null for the middle.</param>
/// <param name="Parent">The box from which its line comes, or null for the middle.</param>
/// <param name="Side">The side of the middle.</param>
/// <param name="Box">Where it is, in the picture of <c>placeholder_map.json</c>.</param>
/// <param name="State">How far it is.</param>
internal sealed record MapPlace(SpaceEntry? Entry, MapPlace? Parent, MapSide Side, MenuBox Box, MapState State)
{
    public bool IsSubspace => Parent?.Entry is not null;

    /// <summary>Where the line from the parent begins and ends. In the middle it begins below the box.</summary>
    public (Vector2 From, Vector2 To) Line
    {
        get
        {
            Vector2 from = Parent is null ? Box.Center : Parent.Entry is null ? Parent.Box.Center : FindOuterEnd(Parent);
            return Side switch
            {
                MapSide.Left => (from, new Vector2(Box.Right, Box.Center.Y)),
                MapSide.Right => (from, new Vector2(Box.Left, Box.Center.Y)),
                _ => (from, Box.Center),
            };
        }
    }

    /// <summary>Names only itself, because a parent would name its own parent, and so on.</summary>
    public override string ToString()
    {
        return Entry?.Name ?? "middle";
    }

    private static Vector2 FindOuterEnd(MapPlace place)
    {
        return new Vector2(place.Side == MapSide.Left ? place.Box.Left : place.Box.Right, place.Box.Center.Y);
    }
}

/// <summary>
/// The map with all spaces: which box is where. It only needs the list of the spaces. Spaces with subspaces stand at the left and at the right,
/// and the others above and below the middle.
/// </summary>
internal sealed class SpaceMap
{
    private readonly MapLook look;
    private readonly IReadOnlySet<string> failing;
    private readonly List<MapPlace> places = [];

    /// <param name="spaces">The list of the spaces.</param>
    /// <param name="look">The sizes.</param>
    /// <param name="failing">The names of the spaces and subspaces whose tests fail.</param>
    public SpaceMap(IReadOnlyList<SpaceEntry> spaces, MapLook look, IReadOnlySet<string> failing)
    {
        this.look = look;
        this.failing = failing;
        Vector2 center = new(look.DesignWidth / 2f, (look.Margin + look.Bottom) / 2f);
        Middle = new MapPlace(null, null, MapSide.Middle, CreateBox(center, look.Middle), MapState.Built);
        places.Add(Middle);

        SpaceEntry[] withSubspaces = [.. spaces.Where(space => space.Subspaces.Count > 0)];
        int leftCount = CountLeft(withSubspaces);
        AddSide(withSubspaces[..leftCount], MapSide.Left);
        AddSide(withSubspaces[leftCount..], MapSide.Right);
        AddAboveAndBelow([.. spaces.Where(space => space.Subspaces.Count == 0)]);
    }

    public MapPlace Middle { get; }

    /// <summary>All boxes. Each one comes after its parent.</summary>
    public IReadOnlyList<MapPlace> Places => places;

    /// <summary>Gives the box at a place of the picture, or null.</summary>
    public MapPlace? FindAt(Vector2 point)
    {
        return places.Find(place => point.X >= place.Box.Left && point.X < place.Box.Right
            && point.Y >= place.Box.Top && point.Y < place.Box.Bottom);
    }

    /// <summary>
    /// Gives the box to which an arrow key leads, or the same one when there is none. Up and down lead along a column. Left and right lead along
    /// the lines.
    /// </summary>
    public MapPlace FindNext(MapPlace from, MapSide direction)
    {
        return (direction is MapSide.Above or MapSide.Below ? FindInColumn(from, direction) : FindAlongLine(from, direction)) ?? from;
    }

    private MapPlace? FindInColumn(MapPlace from, MapSide direction)
    {
        // The boxes above and below the middle form a column with it.
        bool isInMiddle = from.Side is MapSide.Middle or MapSide.Above or MapSide.Below;
        IEnumerable<MapPlace> column = places.Where(place => isInMiddle
            ? place.Side is MapSide.Middle or MapSide.Above or MapSide.Below
            : place.Side == from.Side && place.IsSubspace == from.IsSubspace);
        return direction == MapSide.Above
            ? column.Where(place => place.Box.Top < from.Box.Top).MaxBy(place => place.Box.Top)
            : column.Where(place => place.Box.Top > from.Box.Top).MinBy(place => place.Box.Top);
    }

    private MapPlace? FindAlongLine(MapPlace from, MapSide direction)
    {
        if (from.Side == direction)
        {
            return places.Find(place => place.Parent == from);
        }

        if (from.Side is MapSide.Left or MapSide.Right)
        {
            return from.Parent;
        }

        return places.Where(place => place.Side == direction && !place.IsSubspace)
            .MinBy(place => MathF.Abs(place.Box.Center.Y - from.Box.Center.Y));
    }

    /// <summary>Finds how many spaces have to stand at the left, so that both columns of subspaces are about equally long.</summary>
    private static int CountLeft(SpaceEntry[] spaces)
    {
        int all = spaces.Sum(space => space.Subspaces.Count);
        return Enumerable.Range(0, spaces.Length + 1)
            .MinBy(count => Math.Abs(all - (2 * spaces.Take(count).Sum(space => space.Subspaces.Count))));
    }

    /// <summary>Puts the subspaces into a column at the edge, and each space in front of the middle of its own.</summary>
    private void AddSide(SpaceEntry[] spaces, MapSide side)
    {
        int count = spaces.Sum(space => space.Subspaces.Count);

        if (count == 0)
        {
            return;
        }

        float sign = side == MapSide.Left ? -1f : 1f;
        float height = look.Bottom - look.Margin;
        float row = (height - ((spaces.Length - 1) * look.GroupGap)) / count;
        float subspaceX = Middle.Box.Center.X + (sign * ((look.DesignWidth / 2f) - look.Margin - (look.Subspace.Width / 2f)));
        float top = look.Margin;

        foreach (SpaceEntry space in spaces)
        {
            float middle = top + (row * space.Subspaces.Count / 2f);
            float share = (middle - Middle.Box.Center.Y) / (height / 2f);
            float spaceX = Middle.Box.Center.X + (sign * (look.SpaceDistance - (look.Bow * share * share)));
            MapPlace parent = Add(space, Middle, side, new Vector2(spaceX, middle), look.Space);

            for (int index = 0; index < space.Subspaces.Count; index++)
            {
                _ = Add(space.Subspaces[index], parent, side, new Vector2(subspaceX, top + ((index + 0.5f) * row)), look.Subspace);
            }

            top += (row * space.Subspaces.Count) + look.GroupGap;
        }
    }

    /// <summary>The first one stands above the middle, the second one below, and so on.</summary>
    private void AddAboveAndBelow(SpaceEntry[] spaces)
    {
        for (int index = 0; index < spaces.Length; index++)
        {
            bool isAbove = index % 2 == 0;
            float distance = look.DistanceAboveAndBelow + (index / 2 * 2f * look.Alone.Height);
            Vector2 center = Middle.Box.Center + new Vector2(0f, isAbove ? -distance : distance);
            _ = Add(spaces[index], Middle, isAbove ? MapSide.Above : MapSide.Below, center, look.Alone);
        }
    }

    private MapPlace Add(SpaceEntry entry, MapPlace parent, MapSide side, Vector2 center, MapBoxLook boxLook)
    {
        MapPlace place = new(entry, parent, side, CreateBox(center, boxLook), FindState(entry));
        places.Add(place);
        return place;
    }

    /// <summary>A space is red too when one of its subspaces is.</summary>
    private MapState FindState(SpaceEntry entry)
    {
        bool isFailing = entry.Subspaces.Prepend(entry).Any(one => failing.Contains(one.Name));
        return isFailing ? MapState.Failing : entry.Entrance is null ? MapState.Missing : MapState.Built;
    }

    private static MenuBox CreateBox(Vector2 center, MapBoxLook boxLook)
    {
        return new MenuBox(center.X - (boxLook.Width / 2f), center.Y - (boxLook.Height / 2f), boxLook.Width, boxLook.Height);
    }
}
