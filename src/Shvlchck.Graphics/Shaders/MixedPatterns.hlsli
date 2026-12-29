// The formulas for the patterns of PatternForm.cs, and how two of them are mixed, moved and cut. Everything here gives a height from 0 to 1:
// 0 is nothing, 0.5 is the edge in a style with hard edges, and 1 is the brightest place.
// To add a pattern: write a function that gives its height, add its number here and in PatternForm.cs, call it in FindHeight, and convert the
// shaders. docs/dev/DEVELOPMENT.md has all steps.
// The shader that includes this has the texture Lumps with its sampler LumpsSampler.

static const float FullTurn = 6.28318530718;
static const float HalfTurn = 3.14159265359;

static const int NoPattern = 0; // These are the numbers of PatternForm.cs.
static const int Clouds = 1;
static const int Flames = 2;
static const int Waves = 3;
static const int Swirl = 4;
static const int Sparks = 5;
static const int Frost = 6;
static const int Cracks = 7;
static const int Crystals = 8;
static const int Honeycomb = 9;
static const int Scales = 10;
static const int Net = 11;
static const int Bubbles = 12;
static const int Stars = 13;
static const int Crosses = 14;
static const int Arrows = 15;
static const int Runes = 16;
static const int RuneRing = 17;
static const int Seal = 18;
static const int Rings = 19;
static const int Rays = 20;
static const int Spiral = 21;
static const int Strands = 22;
static const int Pulses = 23;
static const int Drips = 24;
static const int Gleam = 25;
static const int Falls = 26;

static const int MixBoth = 0; // PatternMix.cs
static const int MixEither = 1;
static const int MixWithout = 2;
static const int MixBends = 3;

static const int GrowsInSpots = 0; // PatternGrowth.cs
static const int GrowsOutward = 1;
static const int GrowsUpward = 2;
static const int GrowsInPieces = 3;
static const int GrowsAround = 4;

// What one or two patterns are like. MixedPattern.cs explains the numbers.
struct PatternNumbers
{
    int Form;
    int Second;
    int Mix;
    int Growth;
    float Repeat;
    float SecondRepeat;
    float2 Flow;
    float Spin;
    float Stretch;
    float Wobble;
    float Grown;
    float Seconds;
    float Chance;
    bool HasHardEdges;
    bool HasPixels;
};

// Where to look at a pattern. On a ball, a place is a direction, and on something flat it is that place with a depth of 0. So a pattern that
// is made for a room has no seam anywhere.
struct PatternPlace
{
    float2 Flat; // From -1 to 1, to the right and up. On a ball, it is the way around it in turns, and the height from -1 to 1.
    float3 Solid;
    float3 Looks; // Which way the surface looks there. Something flat looks to the viewer.
    float2 OnFigure; // Where it is on the whole thing, from -1 to 1. A pattern grows over this.
    bool IsOnBall;
    bool IsSolid; // Whether the pattern has a depth: on a ball or a mesh.
    float Lift; // How far the rows of a pattern have moved up on a ball, where nothing can simply be moved.
    float Pixel; // How large a pixel is at this place. No line gets thinner than this.
    float Seconds;
    float Chance;
    bool HasHardEdges;
    bool HasPixels; // Whether it is pixel art.
};

// What a pattern gives.
struct PatternHeight
{
    float Height;
    float Piece; // A number for chance that is the same in all of one piece, or below 0 for a pattern without pieces.
};

float FindChanceOf(int3 place)
{
    uint number = (uint(place.x) * 374761393u) + (uint(place.y) * 668265263u) + (uint(place.z) * 2246822519u);
    number = (number ^ (number >> 13)) * 1274126177u;
    number = (number ^ (number >> 15)) * 2246822519u;
    return float((number ^ (number >> 16)) & 0xFFFFFF) / 16777215.0;
}

float2 TurnPlace(float2 place, float angle)
{
    float sine;
    float cosine;
    sincos(angle, sine, cosine);
    return float2((place.x * cosine) - (place.y * sine), (place.x * sine) + (place.y * cosine));
}

// Gives a line: 1 in its middle, 0.5 where a hard edge is, and a soft light beside it in a style that is soft.
float FindLine(float away, float halfWidth, PatternPlace place, float repeat)
{
    // A line without soft light beside it would look thinner.
    float width = max(halfWidth * (place.HasHardEdges ? 1.5 : 1.0), place.Pixel * repeat * 0.6);
    float line_ = saturate(1.0 - (away / (width * 2.0)));

    if (place.HasHardEdges)
    {
        return line_;
    }

    return saturate((line_ * 1.3) + (0.3 * exp(-away / (width * 3.5))));
}

// Gives soft lumps from 0 to 1. On a ball, three pictures from three sides melt into each other.
float FindLumpsAt(float3 place, PatternPlace at)
{
    static const float Scale = 0.166;

    if (!at.IsSolid)
    {
        return Lumps.SampleLevel(LumpsSampler, (place.xy * Scale) + at.Chance, 0.0).r;
    }

    float3 share = at.Looks * at.Looks;
    share = share * share;
    share /= share.x + share.y + share.z;
    float3 onPicture = (place * Scale) + at.Chance;
    return (Lumps.SampleLevel(LumpsSampler, onPicture.zy, 0.0).r * share.x)
        + (Lumps.SampleLevel(LumpsSampler, onPicture.xz + 0.31, 0.0).r * share.y)
        + (Lumps.SampleLevel(LumpsSampler, onPicture.xy + 0.67, 0.0).r * share.z);
}

float FindManyLumps(float3 place, PatternPlace at)
{
    return (FindLumpsAt(place, at) * 0.62) + (FindLumpsAt((place * 2.17) + 3.7, at) * 0.38);
}

// Gives the angle around the middle from 0 to 1, counterclockwise from the right, and how far away it is. On a ball, the middle is its top.
float2 FindAround(PatternPlace place)
{
    if (place.IsOnBall)
    {
        return float2(place.Flat.x, acos(clamp(place.Flat.y, -1.0, 1.0)) / (HalfTurn * 0.5));
    }

    float2 flat_ = place.Flat;
    float angle = dot(flat_, flat_) < 0.0000001 ? 0.0 : atan2(flat_.y, flat_.x);
    return float2(frac((angle / FullTurn) + 1.0), length(flat_));
}

struct Tile
{
    float2 Inside; // From -1 to 1.
    int2 Number;
};

// Cuts the place into tiles. On a ball, every row has a whole number of them, so that the last one fits to the first one.
Tile FindTile(PatternPlace place, float repeat, float widthForHeight, bool movesEverySecondRow)
{
    Tile tile;
    float rows = repeat;
    float2 onGrid;
    float columns = 0.0;

    if (place.IsOnBall)
    {
        float latitude = asin(clamp(place.Flat.y, -1.0, 1.0)) / (HalfTurn * 0.5);
        onGrid.y = (latitude * rows * 1.57) - (place.Lift * rows);
        float middleOfRow = (floor(onGrid.y) + 0.5 + (place.Lift * rows)) / (rows * 1.57);
        float around = cos(clamp(middleOfRow, -1.0, 1.0) * HalfTurn * 0.5) * FullTurn;
        columns = max(round(around * rows / widthForHeight), 1.0);
        onGrid.x = place.Flat.x * columns;
    }
    else
    {
        onGrid = place.Flat * float2(rows / widthForHeight, rows);
    }

    float row = floor(onGrid.y);
    onGrid.x += movesEverySecondRow && frac(row * 0.5) > 0.25 ? 0.5 : 0.0;
    float column = floor(onGrid.x);
    tile.Inside = (frac(onGrid) * 2.0) - 1.0;
    tile.Number = int2(place.IsOnBall ? column - (floor(column / columns) * columns) : column, row);
    return tile;
}

// Gives three numbers for one place, for not much more work than one.
float3 FindChancesOf(int3 place)
{
    uint number = (uint(place.x) * 374761393u) + (uint(place.y) * 668265263u) + (uint(place.z) * 2246822519u);
    number = (number ^ (number >> 13)) * 1274126177u;
    number = (number ^ (number >> 15)) * 2246822519u;
    number = number ^ (number >> 16);
    return float3(number & 1023u, (number >> 10) & 1023u, (number >> 20) & 1023u) / 1023.0;
}

struct Cell
{
    float ToEdge; // How far it is to the next cell.
    float FromMiddle;
    float3 Way; // From the middle of the cell.
    float Piece;
};

// Finds the uneven cell around a place, and how far its edge is.
Cell FindCell(float3 place, bool isFlat)
{
    int3 corner = int3(floor(place));
    float3 inside = place - corner;
    float nearest = 100.0;
    float3 nearestWay = 0.0;
    int3 nearestCorner = 0;
    int deep = isFlat ? 0 : 1;

    for (int z = -deep; z <= deep; z++)
    {
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                int3 other = corner + int3(x, y, z);
                float3 way = float3(x, y, z) + 0.12 + (0.76 * FindChancesOf(other)) - inside;
                way.z = isFlat ? 0.0 : way.z;
                float away = dot(way, way);

                if (away < nearest)
                {
                    nearest = away;
                    nearestWay = way;
                    nearestCorner = other;
                }
            }
        }
    }

    float toEdge = 100.0;

    // Doing the work a second time was faster on our graphics card than keeping the ways in a list.
    for (int nextZ = -deep; nextZ <= deep; nextZ++)
    {
        for (int nextY = -1; nextY <= 1; nextY++)
        {
            for (int nextX = -1; nextX <= 1; nextX++)
            {
                float3 way = float3(nextX, nextY, nextZ) + 0.12 + (0.76 * FindChancesOf(corner + int3(nextX, nextY, nextZ))) - inside;
                way.z = isFlat ? 0.0 : way.z;
                float3 between = way - nearestWay;
                float apart = length(between);

                if (apart > 0.0001)
                {
                    toEdge = min(toEdge, dot((way + nearestWay) * 0.5, between / apart));
                }
            }
        }
    }

    Cell cell;
    cell.ToEdge = toEdge;
    cell.FromMiddle = sqrt(nearest);
    cell.Way = -nearestWay;
    cell.Piece = FindChanceOf(nearestCorner + 911);
    return cell;
}

Cell FindCellAt(PatternPlace place, float repeat)
{
    return FindCell((place.Solid * repeat) + (place.Chance * 31.0), !place.IsSolid);
}

// Folds a direction into one of the 20 equal triangles of a ball. Gives the place on that triangle, whose corners are lattice points, and the
// number of the triangle. Two neighbors see the same at the side that they share.
float2 FindInTriangle(float3 direction, float repeat, out float triangleNumber, out float3 middle)
{
    static const float Golden = 1.61803398875;
    float3 looks = direction;
    float3 signs = float3(looks.x < 0.0 ? -1.0 : 1.0, looks.y < 0.0 ? -1.0 : 1.0, looks.z < 0.0 ? -1.0 : 1.0);
    float3 part = abs(looks);

    // The corners of the triangle in the first eighth of the ball, and of its three neighbors. The nearest three corners belong together.
    float3 corners[6] =
    {
        float3(0.0, 1.0, Golden), float3(0.0, -1.0, Golden), float3(1.0, Golden, 0.0),
        float3(-1.0, Golden, 0.0), float3(Golden, 0.0, 1.0), float3(Golden, 0.0, -1.0),
    };
    float3 first = 0.0;
    float3 second = 0.0;
    float3 third = 0.0;
    float3 best = -10.0;

    for (int index = 0; index < 6; index++)
    {
        float near = dot(part, corners[index]);

        if (near > best.x)
        {
            best = float3(near, best.x, best.y);
            third = second;
            second = first;
            first = corners[index];
        }
        else if (near > best.y)
        {
            best = float3(best.x, near, best.y);
            third = second;
            second = corners[index];
        }
        else if (near > best.z)
        {
            best.z = near;
            third = corners[index];
        }
    }

    // The place where the line from the middle of the ball goes through the triangle, as a mix of its three corners.
    float3 mixed = float3(dot(part, cross(second, third)), dot(part, cross(third, first)), dot(part, cross(first, second)));
    mixed /= mixed.x + mixed.y + mixed.z;
    float2 onLattice = float2(mixed.y, mixed.z) * repeat;
    triangleNumber = 0.0;
    middle = signs;

    // The nearest lattice point says which field this is. All triangles around it find the same place on the ball.
    float2 whole = floor(onLattice);
    float2 rest = onLattice - whole;
    float2 nearest = whole;
    float nearestAway = 100.0;

    for (int step_ = 0; step_ < 4; step_++)
    {
        float2 point_ = whole + float2(step_ & 1, step_ >> 1);
        float2 way = onLattice - point_;
        float away = dot(way, way) + (way.x * way.y);

        if (away < nearestAway)
        {
            nearestAway = away;
            nearest = point_;
        }
    }

    float2 share = nearest / repeat;
    float3 onBall = normalize((first * (1.0 - share.x - share.y)) + (second * share.x) + (third * share.y)) * signs;
    middle = onBall;
    return onLattice - nearest;
}

// Gives how far a place in a field with six sides is from its edge, from 0 at the edge to 0.5 in the middle. The directions go to two neighbors
// that are 60 degrees apart.
float FindToEdgeOfField(float2 fromMiddle)
{
    float x = fromMiddle.x + (fromMiddle.y * 0.5);
    float y = fromMiddle.y * 0.86602540378;
    float widest = max(abs(x), max(abs((x * 0.5) + (y * 0.86602540378)), abs((x * 0.5) - (y * 0.86602540378))));
    return 0.5 - widest;
}

PatternHeight FindHoneycomb(PatternPlace place, float repeat)
{
    float toEdge;
    float3 field;
    float scale = 1.0;

    if (place.IsOnBall)
    {
        float triangle_;
        float2 fromMiddle = FindInTriangle(place.Solid, max(round(repeat * 1.1), 1.0), triangle_, field);
        toEdge = FindToEdgeOfField(fromMiddle);
        field = round(field * 50.0);
    }
    else
    {
        float2 onLattice = place.Flat * repeat;
        onLattice = float2(onLattice.x - (onLattice.y / 1.73205080757), onLattice.y / 0.86602540378);
        float2 whole = floor(onLattice);
        float2 nearest = whole;
        float nearestAway = 100.0;

        for (int index = 0; index < 4; index++)
        {
            float2 point_ = whole + float2(index & 1, index >> 1);
            float2 way = onLattice - point_;
            float away = dot(way, way) + (way.x * way.y);

            if (away < nearestAway)
            {
                nearestAway = away;
                nearest = point_;
            }
        }

        toEdge = FindToEdgeOfField(onLattice - nearest);
        field = float3(nearest, 0.0);
    }

    PatternHeight found;
    found.Piece = FindChanceOf(int3(field) + 7);
    float glimmer = 0.5 + (0.5 * sin((place.Seconds * 1.7) + (found.Piece * 40.0)));
    found.Height = max(FindLine(toEdge, 0.045, place, repeat), 0.42 * glimmer * smoothstep(0.75, 1.0, found.Piece + (glimmer * 0.2)));
    return found;
}

PatternHeight FindCracks(PatternPlace place, float repeat)
{
    PatternPlace ragged = place;
    float bent = FindLumpsAt(place.Solid * repeat * 3.0, place) - 0.5;
    float bentToo = FindLumpsAt((place.Solid * repeat * 3.0) + 5.3, place) - 0.5;
    ragged.Solid += float3(bent, bentToo, -bent) * (0.35 / repeat) * (place.IsSolid ? float3(1.0, 1.0, 1.0) : float3(1.0, 1.0, 0.0));
    Cell cell = FindCellAt(ragged, repeat);
    PatternHeight found;

    // Some cracks are wider than others.
    found.Height = FindLine(cell.ToEdge, 0.02 + (0.035 * FindLumpsAt(place.Solid * repeat, place)), place, repeat);
    found.Piece = cell.Piece;
    return found;
}

PatternHeight FindCrystals(PatternPlace place, float repeat)
{
    Cell cell = FindCellAt(place, repeat);
    float3 looks = normalize(float3(cell.Piece - 0.5, frac(cell.Piece * 17.0) - 0.3, frac(cell.Piece * 5.0) + 0.1));
    float slope = dot(cell.Way, looks);

    // Each piece has a fold, with a bright and a darker side.
    float side = slope > 0.0 ? 0.24 : -0.1;
    float shade = 0.3 + (0.36 * frac(cell.Piece * 9.0)) + side + (slope * 0.25);
    float edge = FindLine(cell.ToEdge, 0.02, place, repeat);
    float glint = smoothstep(0.93, 1.0, sin((place.Seconds * 1.3) + (cell.Piece * 40.0)));
    PatternHeight found;
    found.Height = saturate(max(shade + (glint * 0.4), edge));
    found.Piece = cell.Piece;
    return found;
}

PatternHeight FindFrost(PatternPlace place, float repeat)
{
    Cell cell = FindCellAt(place, repeat * 0.8);
    float3 right = place.IsSolid ? normalize(cross(float3(0.13, 0.98, 0.17), place.Looks)) : float3(1.0, 0.0, 0.0);
    float3 up = place.IsSolid ? cross(place.Looks, right) : float3(0.0, 1.0, 0.0);
    float2 way = TurnPlace(float2(dot(cell.Way, right), dot(cell.Way, up)), cell.Piece * FullTurn);
    float away = length(way);

    // Six equal arms, and on each of them many short ones.
    float angle = atan2(way.y, way.x) / FullTurn * 6.0;
    float folded = abs(frac(angle + 0.5) - 0.5) / 6.0 * FullTurn;
    float2 onArm = float2(away * cos(folded), away * sin(folded));
    float arm = FindLine(onArm.y, 0.018, place, repeat);
    float alongTwig = onArm.x - (onArm.y * 1.73);
    float twig = abs(frac(alongTwig * 6.5) - 0.5) / 6.5 * 0.5;
    float reach = 0.33 * saturate(0.75 - onArm.x);
    float twigs = onArm.y < reach && alongTwig > 0.0 ? FindLine(twig, 0.012, place, repeat) : 0.0;
    PatternHeight found;
    found.Height = max(arm, twigs * 0.9) * smoothstep(0.0, 0.08, cell.ToEdge + 0.03);
    found.Height = max(found.Height, 0.36 * FindLumpsAt(place.Solid * repeat * 4.0, place));
    found.Piece = cell.Piece;
    return found;
}

PatternHeight FindBubbles(PatternPlace place, float repeat)
{
    Cell cell = FindCellAt(place, repeat);
    float radius = 0.16 + (0.26 * frac(cell.Piece * 7.0));
    float rim = FindLine(abs(cell.FromMiddle - radius), 0.03, place, repeat);
    float inside = cell.FromMiddle < radius ? 0.3 : 0.0;
    float glint = smoothstep(radius * 0.4, radius * 0.1, length(cell.Way - (float3(-0.4, 0.45, 0.1) * radius)));
    PatternHeight found;
    found.Height = max(max(rim * 0.9, inside), glint);
    found.Piece = cell.Piece;
    return found;
}

PatternHeight FindStars(PatternPlace place, float repeat)
{
    Tile tile = FindTile(place, repeat, 1.0, true);
    float chance = FindChanceOf(int3(tile.Number, 3));
    float2 way = tile.Inside - ((float2(FindChanceOf(int3(tile.Number, 5)), FindChanceOf(int3(tile.Number, 9))) - 0.5) * 0.7);
    float light = 0.5 + (0.5 * sin((place.Seconds * (1.2 + (2.0 * chance))) + (chance * 40.0)));
    float size = (0.55 + (0.5 * frac(chance * 11.0))) * (0.35 + (0.65 * light));
    float2 part = abs(way) / max(size, 0.001);

    // Four thin points: the sides of the star are bent inward.
    float inside = 1.0 - (sqrt(part.x) + sqrt(part.y));
    PatternHeight found;
    found.Height = size < 0.05 ? 0.0 : saturate(0.5 + (inside * (place.HasHardEdges ? 2.0 : 1.1))) * step(0.3, chance) * (inside > -0.45 ? 1.0 : 0.0);
    found.Piece = chance;
    return found;
}

PatternHeight FindCrosses(PatternPlace place, float repeat)
{
    Tile tile = FindTile(place, repeat, 1.0, true);
    float chance = FindChanceOf(int3(tile.Number, 21));
    float size = 0.45 + (0.4 * frac(chance * 13.0));
    float2 part = abs(tile.Inside) / size;
    float inside = max(min(1.0 - part.x, 0.32 - part.y), min(0.32 - part.x, 1.0 - part.y));
    PatternHeight found;
    found.Height = saturate(0.5 + (inside * (place.HasHardEdges ? 3.0 : 2.2))) * step(0.35, chance);
    found.Piece = chance;
    return found;
}

PatternHeight FindArrows(PatternPlace place, float repeat)
{
    Tile tile = FindTile(place, repeat, 1.0, false);
    float chance = FindChanceOf(int3(tile.Number.x, 4, 2));
    float2 inside = tile.Inside;
    float bent = inside.y - 0.35 + (abs(inside.x) * 0.95);
    float line_ = abs(bent) - 0.24;
    float side = abs(inside.x) - 0.78;
    PatternHeight found;
    found.Height = saturate(0.5 - (max(line_, side) * (place.HasHardEdges ? 3.0 : 2.4)));
    found.Piece = chance;
    return found;
}

PatternHeight FindScales(PatternPlace place, float repeat)
{
    // Each scale hangs over the row below it, so a place can belong to this row or to the one above.
    float best = 0.0;
    float piece = 0.0;
    Tile tile = FindTile(place, repeat, 1.0, true);
    float2 way = float2(tile.Inside.x, tile.Inside.y - 1.0);
    float round_ = length(float2(way.x, way.y * 0.62));

    if (round_ < 1.0)
    {
        best = max(FindLine(1.0 - round_, 0.09, place, repeat), 0.32 + (0.3 * round_ * round_));
        piece = FindChanceOf(int3(tile.Number, 31));
    }
    else
    {
        // Here one sees the scale below, whose middle is at a corner of this tile.
        float below = length(float2(abs(tile.Inside.x) - 1.0, (tile.Inside.y + 1.0) * 0.62));
        best = 0.32 + (0.3 * below * below);
        piece = FindChanceOf(int3(tile.Number.x, tile.Number.y - 1, 31));
    }

    PatternHeight found;
    found.Height = best + (0.08 * (piece - 0.5));
    found.Piece = piece;
    return found;
}

PatternHeight FindNet(PatternPlace place, float repeat)
{
    PatternHeight found;
    float2 toLine;

    if (place.IsOnBall)
    {
        // As on a globe. The upright lines keep their width toward the top.
        float2 around = FindAround(place);
        float count = max(round(repeat * 3.0), 3.0);
        float aside = abs(frac(around.x * count) - 0.5);
        toLine.x = (0.5 - aside) / count * FullTurn * sqrt(max(1.0 - (place.Flat.y * place.Flat.y), 0.0)) * repeat;
        toLine.y = 0.5 - abs(frac((around.y * repeat) + (place.Lift * repeat)) - 0.5);
    }
    else
    {
        toLine = 0.5 - abs(frac(place.Flat * repeat) - 0.5);
    }

    found.Height = max(FindLine(toLine.x, 0.035, place, repeat), FindLine(toLine.y, 0.035, place, repeat));
    found.Piece = -1.0;
    return found;
}

float FindToStroke(float2 place, float2 from, float2 to)
{
    float2 way = to - from;
    float share = saturate(dot(place - from, way) / dot(way, way));
    return length(place - from - (way * share));
}

// Gives how far it is to the nearest stroke of a sign. Every sign has an upright stroke and two to four others, which its number chooses.
float FindToSign(float2 inside, float chance)
{
    float2 place = inside / float2(0.62, 0.74);
    uint choice = uint(chance * 4095.0);
    float side = (choice & 1) != 0 ? 1.0 : -1.0;
    float upright = (choice & 2) != 0 ? 0.0 : -0.45 * side;
    float away = FindToStroke(place, float2(upright, -0.95), float2(upright, 0.95));
    float2 right = float2(0.8 * side, 1.0);

    // 4 places for a second stroke, 4 for a third one, and sometimes a fourth one.
    uint second = (choice >> 2) & 3;
    away = min(away, second == 0 ? FindToStroke(place, float2(upright, 0.95), float2(right.x, 0.35))
        : second == 1 ? FindToStroke(place, float2(upright, 0.2), float2(right.x, 0.95))
        : second == 2 ? FindToStroke(place, float2(upright - (0.5 * side), 0.55), float2(right.x, 0.95))
        : FindToStroke(place, float2(upright, 0.95), float2(right.x, 0.95)));
    uint third = (choice >> 4) & 3;
    away = min(away, third == 0 ? FindToStroke(place, float2(right.x, 0.35), float2(upright, -0.25))
        : third == 1 ? FindToStroke(place, float2(upright, -0.15), float2(right.x, -0.85))
        : third == 2 ? FindToStroke(place, float2(upright, -0.4), float2(right.x, 0.1))
        : FindToStroke(place, float2(-0.7, -0.35), float2(0.7, -0.05)));

    if (((choice >> 6) & 3) == 0)
    {
        away = min(away, FindToStroke(place, float2(right.x, -0.85), float2(right.x, -0.2)));
    }

    return away * 0.66;
}

PatternHeight FindRunes(PatternPlace place, float repeat)
{
    Tile tile = FindTile(place, repeat, 0.8, false);
    float chance = FindChanceOf(int3(tile.Number, 41));
    PatternHeight found;
    float glimmer = 0.78 + (0.22 * sin((place.Seconds * 1.6) + (chance * 30.0)));
    found.Height = FindLine(FindToSign(tile.Inside, chance), 0.085, place, repeat * 2.0) * glimmer;
    found.Piece = chance;
    return found;
}

PatternHeight FindRuneRing(PatternPlace place, float repeat)
{
    // In pixel art, a sign needs a few pixels, so there are fewer and larger ones on a small ring.
    static const float Outer = 0.95;
    static const float MostWide = 0.75;
    float inner = place.HasPixels ? clamp(Outer - (9.0 * place.Pixel), 0.4, 0.66) : 0.66;
    float2 around = FindAround(place);
    float mostSigns = FullTurn * (inner + Outer) * 0.5 / ((Outer - inner) * MostWide);
    float count = max(round(place.HasPixels ? min(repeat, mostSigns) : repeat), 3.0);
    float number = floor(around.x * count);
    float middle = (inner + Outer) * 0.5;
    float2 inside = float2(
        (0.5 - frac(around.x * count)) * 2.0 * (FullTurn * middle / count) / (Outer - inner),
        (around.y - middle) / (Outer - inner) * 2.0) * float2(1.25, 1.2);
    float chance = FindChanceOf(int3(number, 43, int(place.Chance * 97.0)));
    PatternPlace fine = place;
    float signs = abs(inside.y) < 1.0 && abs(inside.x) < 1.2 ? FindLine(FindToSign(inside, chance), 0.09, fine, 8.0) : 0.0;
    float circles = max(FindLine(abs(around.y - inner), 0.009, place, 1.0), FindLine(abs(around.y - Outer), 0.013, place, 1.0));
    PatternHeight found;
    found.Height = max(signs, circles);
    found.Piece = chance;
    return found;
}

PatternHeight FindSeal(PatternPlace place, float repeat)
{
    static const float Radius = 0.92;
    float2 around = FindAround(place);
    float points_ = clamp(round(repeat), 3.0, 12.0);

    // A star goes on to the point after the next one. Five points jump over one, and seven and more over two.
    float jump = points_ < 5.0 ? 1.0 : points_ < 7.0 ? 2.0 : 3.0;
    float away = 100.0;

    for (int index = 0; index < int(points_); index++)
    {
        float looks = ((index + (jump * 0.5)) / points_ * FullTurn) + (HalfTurn * 0.5);
        float toMiddle = Radius * cos(jump / points_ * HalfTurn);
        away = min(away, abs((around.y * cos((around.x * FullTurn) - looks)) - toMiddle));
    }

    float inside = around.y < Radius ? FindLine(away, 0.014, place, 1.0) : 0.0;
    float circle = FindLine(abs(around.y - Radius), 0.014, place, 1.0);
    float small = FindLine(abs(around.y - (Radius * cos(jump / points_ * HalfTurn) * 0.92)), 0.008, place, 1.0);
    PatternHeight found;
    found.Height = max(max(inside, circle), small * 0.85);
    found.Piece = -1.0;
    return found;
}

PatternHeight FindRings(PatternPlace place, float repeat)
{
    float2 around = FindAround(place);
    float way = frac((around.y * repeat) - (place.Seconds * 0.45) + (place.IsOnBall ? place.Lift * repeat : 0.0));

    // Sharp in front and soft behind.
    PatternHeight found;
    found.Height = smoothstep(0.35, 0.93, way) * (1.0 - smoothstep(0.93, 1.0, way));
    found.Piece = -1.0;
    return found;
}

PatternHeight FindRays(PatternPlace place, float repeat)
{
    float2 around = FindAround(place);
    float count = max(round(repeat), 2.0);
    float onRays = around.x * count;
    float number = floor(onRays);
    float chance = FindChanceOf(int3(number, 51, int(place.Chance * 89.0)));
    float across = abs(frac(onRays) - 0.5) * 2.0;
    float swing = 0.5 + (0.5 * sin((place.Seconds * (0.7 + chance)) + (chance * 30.0)));
    float length_ = (0.62 + (0.3 * chance) + (0.14 * swing)) * (place.IsOnBall ? 1.7 : 1.0);
    float along = around.y / length_;
    float width = 0.72 * saturate(1.0 - (along * 0.75));
    PatternHeight found;
    found.Height = saturate((width - across) * 1.6 / max(width, 0.05)) * saturate((1.0 - along) * 2.5);
    found.Piece = chance;
    return found;
}

PatternHeight FindSpiral(PatternPlace place, float repeat)
{
    float2 around = FindAround(place);
    float arms = max(round(repeat), 1.0);
    float winding = place.IsOnBall ? around.y * 1.2 : log(max(around.y, 0.02)) * 0.42;
    float across = abs(frac((around.x + winding) * arms) - 0.5) * 2.0;
    float lumps = FindLumpsAt(float3(around.y * 5.0, across * 0.6, 0.0) + (place.Solid * 1.5), place);
    PatternHeight found;
    found.Height = saturate((1.0 - across) * 1.25 * (0.55 + (0.6 * lumps)));
    found.Piece = -1.0;
    return found;
}

PatternHeight FindStrands(PatternPlace place, float repeat)
{
    float along = place.IsOnBall ? place.Flat.x * max(round(repeat), 1.0) * 2.0 : place.Flat.x * repeat;
    float height = 0.0;

    for (int index = 0; index < 3; index++)
    {
        float phase = (along * HalfTurn) + (index * FullTurn / 3.0);
        float across = sin(phase) * (0.55 + (0.2 * sin((along * 0.7) + (index * 2.0))));
        float front = 0.72 + (0.28 * cos(phase));
        height = max(height, FindLine(abs(place.Flat.y - across), 0.07 * front, place, 1.0) * front);
    }

    PatternHeight found;
    found.Height = height;
    found.Piece = -1.0;
    return found;
}

PatternHeight FindPulses(PatternPlace place, float repeat)
{
    float along = place.IsOnBall ? place.Flat.x * max(round(repeat), 1.0) : place.Flat.x * repeat * 0.5;
    float way = frac(along - (place.IsOnBall ? 0.0 : abs(place.Flat.y) * -0.12));
    PatternHeight found;
    found.Height = smoothstep(0.1, 0.8, way) * (1.0 - smoothstep(0.84, 1.0, way));
    found.Piece = FindChanceOf(int3(floor(along), 61, 0));
    return found;
}

PatternHeight FindDrips(PatternPlace place, float repeat)
{
    float height = (place.IsOnBall ? asin(clamp(place.Flat.y, -1.0, 1.0)) / (HalfTurn * 0.5) : place.Flat.y);
    float columns = place.IsOnBall ? max(round(repeat * 3.0), 3.0) : repeat * 1.5;
    float onColumns = place.IsOnBall ? place.Flat.x * columns : (place.Flat.x * columns) + (place.Chance * 7.0);
    float number = floor(onColumns);
    float across = (frac(onColumns) - 0.5) * 2.0;
    float chance = FindChanceOf(int3(number, 71, 0));
    float next = FindChanceOf(int3(number + (across < 0.0 ? -1.0 : 1.0), 71, 0));

    // Each one gets longer, falls off, and begins again.
    float turn = frac((place.Seconds * (0.16 + (0.12 * chance))) + (chance * 5.0));
    float length_ = 0.25 + (1.15 * chance * smoothstep(0.0, 0.7, turn));
    float edge = 0.72 - (length_ * (1.0 - (across * across)));
    float between = 0.72 - (0.12 * (chance + next));
    edge = min(edge, between);
    float inside = (height - edge) * 3.0;
    float2 drop = float2(across * 0.34, height - (0.72 - length_ - (1.6 * max(turn - 0.7, 0.0) * 3.0 * turn)));
    float falling = turn > 0.7 ? 1.0 - (length(drop * float2(1.0, columns * 0.32)) * 4.2) : 0.0;
    float glint = saturate(1.0 - (abs(across + 0.35) * 5.0)) * saturate((height - edge) * 5.0);
    PatternHeight found;
    found.Height = saturate(max(min(0.5 + inside, 0.68), saturate(falling)) * (inside > -0.5 || falling > 0.0 ? 1.0 : 0.0) + (glint * 0.35 * step(0.0, inside)));
    found.Piece = chance;
    return found;
}

float FindClouds(PatternPlace place, float repeat)
{
    float lumps = FindManyLumps((place.Solid * repeat) + float3(0.0, place.Seconds * -0.12, 0.0), place);
    return smoothstep(0.34, 0.95, lumps);
}

float FindFlames(PatternPlace place, float repeat)
{
    float height = saturate((place.OnFigure.y * 0.5) + 0.5);
    float3 rising = place.Solid * repeat * float3(1.0, 0.55, 1.0);
    rising.y -= place.Seconds * 1.7;
    float bent = FindLumpsAt(rising * 0.7, place) - 0.5;
    float tongues = FindManyLumps(rising + float3(bent * 1.4, 0.0, bent), place);
    return saturate(((tongues * 1.7) - (height * 0.8)) - 0.22);
}

float FindWaves(PatternPlace place, float repeat)
{
    float3 way = place.Solid * repeat * 2.2;
    float seconds = place.Seconds * 0.9;

    // Each round bends the place by what it found, so the lines meet like light in a pool.
    for (int index = 1; index < 4; index++)
    {
        way += 0.55 / index * sin((way.yzx * index * 1.1) + float3(seconds, seconds * 1.3 + 1.0, seconds * 0.8 + 2.0) + (place.Chance * 9.0));
    }

    float line_ = abs(sin(way.x + way.z) + cos(way.y)) * 0.5;
    return pow(saturate(1.0 - line_), 4.0);
}

float FindSwirl(PatternPlace place, float repeat)
{
    float3 turned = place.Solid;
    float2 around = FindAround(place);

    if (place.IsOnBall)
    {
        turned.xz = TurnPlace(turned.xz, place.Flat.y * 2.5);
    }
    else
    {
        turned.xy = TurnPlace(turned.xy, 2.4 / (around.y + 0.35)) * (1.0 + (0.6 * around.y));
    }

    float lumps = FindManyLumps(turned * repeat, place);
    float streaks = FindLumpsAt(float3(around.y * repeat * 2.2, 0.0, 0.0) + (turned * repeat * 0.6), place);
    return smoothstep(0.36, 0.95, (lumps * 0.6) + (streaks * 0.4));
}

float FindSparks(PatternPlace place, float repeat)
{
    // Two wide waves that cross are 0 along lines without an end. The lumps make these lines ragged.
    float3 way = place.Solid * repeat;
    float seconds = place.Seconds;
    float ragged = FindLumpsAt((way * 1.15) + float3(seconds * 0.3, 0.0, 0.0), place) - 0.5;
    float fine = FindLumpsAt((way * 2.6) + float3(0.0, seconds * 0.4, 2.3), place) - 0.5;
    float3 bent = way + (float3(ragged, -ragged, ragged) * 2.4) + (float3(fine, fine, -fine) * 0.35);
    float chance = place.Chance * 20.0;
    float first = sin((bent.x * 1.5) + chance + (seconds * 0.4)) + sin((bent.y * 1.3) - (seconds * 0.3) + (bent.z * 1.4));
    float second = sin((bent.y * 2.3) + (bent.x * 0.7) + chance) - cos((bent.x * 1.9) - (bent.z * 1.7) + (seconds * 0.5));
    float thick = max(0.055, place.Pixel * repeat * 0.75);
    float line_ = max(saturate(1.0 - (abs(first) / (thick * 2.0))), saturate(1.0 - (abs(second) / (thick * 1.3))) * 0.85);
    return place.HasHardEdges ? line_ : saturate(line_ + (0.3 * saturate(1.0 - (abs(first) * 2.6))));
}

// A slanted band of light with a thin one behind it. Between two of them is mostly nothing, so that one passes now and then.
float FindGleam(PatternPlace place, float repeat)
{
    float along = ((place.Solid.x * 0.8) + (place.Solid.y * 0.6)) * repeat * 0.5;
    along = place.IsOnBall ? (place.Flat.x + (place.Flat.y * 0.3)) * max(round(repeat), 1.0) : along;
    float way = frac(along + (place.Chance * 0.3));
    float wide = saturate((0.16 - abs(way - 0.5)) * 12.0);
    float thin = saturate((0.04 - abs(way - 0.76)) * 30.0) * 0.8;
    return max(wide, thin);
}

// Long strands that hang down and swing a little, as falling water has them. Each has thin ones beside it.
float FindFalls(PatternPlace place, float repeat)
{
    float3 way = place.Solid * repeat;
    float bent = FindLumpsAt((way * float3(0.5, 0.25, 0.5)) + float3(0.0, 0.0, place.Seconds * 0.25), place) - 0.5;
    way.x += bent * 0.7;
    float wide = FindLumpsAt(way * float3(1.6, 0.14, 1.6), place);
    float thin = FindLumpsAt((way * float3(4.6, 0.26, 4.6)) + 5.7, place);
    return smoothstep(0.3, 0.78, (wide * 0.6) + (thin * 0.4));
}

// Says whether the number of a pattern counts something around the middle, and not how small the pattern is.
bool IsCount(int form)
{
    return form == RuneRing || form == Seal || form == Rays || form == Spiral;
}

// Gives how many pixels of the art one piece of a pattern needs at least, so that one still sees what it is, or 0 for one that needs none.
float FindPixelsOfPiece(int form)
{
    switch (form)
    {
        case Clouds:
        case Flames:
        case Waves:
        case Swirl:
        case Net:
        case Strands:
        case Falls:
            return 5.0;
        case Crystals:
        case Honeycomb:
        case Scales:
        case Bubbles:
        case Crosses:
        case Arrows:
        case Sparks:
        case Gleam:
            return 7.0;
        case Cracks:
        case Runes:
        case Stars:
            return 9.0;
        case Frost:
            return 13.0;
        default:
            return 0.0;
    }
}

PatternHeight FindHeight(int form, PatternPlace place, float repeat)
{
    float mostPieces = 1.0 / max(place.Pixel * FindPixelsOfPiece(form), 0.0001);
    repeat = place.HasPixels ? min(repeat, mostPieces) : repeat;
    PatternHeight found;
    found.Height = 0.0;
    found.Piece = -1.0;

    [branch]
    switch (form)
    {
        case Clouds:
            found.Height = FindClouds(place, repeat);
            break;
        case Flames:
            found.Height = FindFlames(place, repeat);
            break;
        case Waves:
            found.Height = FindWaves(place, repeat);
            break;
        case Swirl:
            found.Height = FindSwirl(place, repeat);
            break;
        case Sparks:
            found.Height = FindSparks(place, repeat);
            break;
        case Frost:
            found = FindFrost(place, repeat);
            break;
        case Cracks:
            found = FindCracks(place, repeat);
            break;
        case Crystals:
            found = FindCrystals(place, repeat);
            break;
        case Honeycomb:
            found = FindHoneycomb(place, repeat);
            break;
        case Scales:
            found = FindScales(place, repeat);
            break;
        case Net:
            found = FindNet(place, repeat);
            break;
        case Bubbles:
            found = FindBubbles(place, repeat);
            break;
        case Stars:
            found = FindStars(place, repeat);
            break;
        case Crosses:
            found = FindCrosses(place, repeat);
            break;
        case Arrows:
            found = FindArrows(place, repeat);
            break;
        case Runes:
            found = FindRunes(place, repeat);
            break;
        case RuneRing:
            found = FindRuneRing(place, repeat);
            break;
        case Seal:
            found = FindSeal(place, repeat);
            break;
        case Rings:
            found = FindRings(place, repeat);
            break;
        case Rays:
            found = FindRays(place, repeat);
            break;
        case Spiral:
            found = FindSpiral(place, repeat);
            break;
        case Strands:
            found = FindStrands(place, repeat);
            break;
        case Pulses:
            found = FindPulses(place, repeat);
            break;
        case Drips:
            found = FindDrips(place, repeat);
            break;
        case Gleam:
            found.Height = FindGleam(place, repeat);
            break;
        case Falls:
            found.Height = FindFalls(place, repeat);
            break;
        default:
            break;
    }

    return found;
}

// Moves a place the other way than the pattern goes: it flows, turns, gets larger and smaller, and swings.
PatternPlace Move(PatternPlace place, PatternNumbers numbers, float share)
{
    float seconds = numbers.Seconds * share;
    float2 way = numbers.Flow * seconds;
    float turned = numbers.Spin * seconds;
    float size = 1.0 + (numbers.Stretch * 0.35 * sin(numbers.Seconds * 1.9));
    float3 swing = numbers.Wobble * 0.16 * sin((place.Solid.yzx * float3(4.0, 4.6, 5.1)) + (numbers.Seconds * float3(1.7, 1.3, 1.1)));

    if (place.IsOnBall)
    {
        float around = (turned + way.x) / FullTurn;
        place.Solid = normalize(place.Solid + (swing * 0.6));
        place.Flat.x = frac((atan2(-place.Solid.z, place.Solid.x) / FullTurn) - around + 2.0);
        place.Flat.y = place.Solid.y;
        place.Solid.xz = TurnPlace(place.Solid.xz, around * FullTurn);
        place.Lift = way.y;
        return place;
    }

    place.Flat = (TurnPlace(place.Flat, -turned) / size) - way + swing.xy;
    place.Solid = place.IsSolid ? (place.Solid / size) - float3(way, 0.0) + swing : float3(place.Flat, 0.0);
    return place;
}

// Patterns made for a room go up through a ball by moving the room. The others move their rows.
PatternPlace Lift(PatternPlace place, int form)
{
    bool isMadeForRoom = form <= Crystals || form == Bubbles || form == Falls;
    place.Solid.y -= place.IsOnBall && isMadeForRoom ? place.Lift : 0.0;
    return place;
}

// Gives in which order this place comes when the pattern grows, from 0 for first to 1 for last.
float FindOrder(PatternPlace place, PatternNumbers numbers, float piece)
{
    float2 around = FindAround(place);

    switch (numbers.Growth)
    {
        case GrowsOutward:
            return saturate(place.IsOnBall ? around.y * 0.5 : length(place.OnFigure));
        case GrowsUpward:
            return saturate((place.OnFigure.y * 0.5) + 0.5 + (0.08 * (FindLumpsAt(place.Solid * 4.0, place) - 0.5)));
        case GrowsInPieces:
            return piece >= 0.0 ? piece : FindCellAt(place, 4.0).Piece;
        case GrowsAround:
            return frac(1.25 - around.x);
        default:
            return saturate((FindManyLumps(place.Solid * 3.0, place) - 0.36) * 2.1);
    }
}

// Gives the height of the mixed pattern, and how much of it is there. What has just come or is about to go shines.
struct MixedHeight
{
    float Height;
    float Share; // 0 where nothing has grown yet.
    float Rim; // 1 at the border of what has grown.
};

MixedHeight FindMixedHeight(PatternPlace still, PatternNumbers numbers)
{
    static const float ShareOfSecond = -0.6;
    static const float WidthOfRim = 0.1;
    PatternPlace place = Move(still, numbers, 1.0);
    PatternHeight second;
    second.Height = 0.0;
    second.Piece = -1.0;

    [branch]
    if (numbers.Second != NoPattern)
    {
        PatternPlace other = Move(still, numbers, ShareOfSecond);
        second = FindHeight(numbers.Second, Lift(other, numbers.Second), numbers.SecondRepeat);
    }

    PatternPlace lifted = Lift(place, numbers.Form);

    if (numbers.Second != NoPattern && numbers.Mix == MixBends)
    {
        float bend = (second.Height - 0.5) * 0.3;
        lifted.Flat += place.IsOnBall ? float2(0.0, 0.0) : float2(bend, bend * 0.7);
        lifted.Solid += place.IsSolid ? float3(bend, bend * 0.7, -bend) * 0.7 : float3(bend, bend * 0.7, 0.0);
    }

    PatternHeight first = FindHeight(numbers.Form, lifted, numbers.Repeat);
    MixedHeight mixed;
    mixed.Height = first.Height;

    if (numbers.Second != NoPattern)
    {
        mixed.Height = numbers.Mix == MixBoth ? saturate(first.Height * second.Height * 1.7)
            : numbers.Mix == MixEither ? max(first.Height, second.Height)
            : numbers.Mix == MixWithout ? first.Height * (1.0 - second.Height)
            : first.Height;
    }

    mixed.Share = 1.0;
    mixed.Rim = 0.0;

    [branch]
    if (numbers.Grown < 1.0)
    {
        float order = FindOrder(still, numbers, first.Piece);
        float inside = (numbers.Grown * (1.0 + WidthOfRim)) - order;
        mixed.Share = numbers.HasHardEdges ? step(0.0001, inside) : smoothstep(0.0, 0.03, inside);
        mixed.Rim = numbers.Growth == GrowsInPieces ? 0.0 : mixed.Share * saturate(1.0 - (inside / WidthOfRim));
    }

    return mixed;
}
