// Foam on a sea or a river, light that comes through a wave, and the ripples of a river. Water.frag.hlsl includes it.

// How much of the pixel is foam, and how bright its bubbles are.
static float FoamHere;
static float FoamBrightness = 1.0;

// Gives a net of thin lines, as the bubbles of old foam leave it, from 0 between the lines to 1 on them. The more foam there is, the wider
// the lines are, until they cover everything.
float FindNet(float2 place, float foam)
{
    int2 cell = int2(floor(place));
    float nearest = 8.0;
    float second = 8.0;

    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            int2 other = cell + int2(x, y);
            float2 bubble = float2(other) + (FindThreeChancesAt(int3(other, 71)).xy * 0.9) + 0.05;
            float distance = length(bubble - place);
            second = min(second, max(distance, nearest));
            nearest = min(nearest, distance);
        }
    }

    float width = foam * 0.62;
    return 1.0 - smoothstep(width * 0.2, (width * 1.2) + 0.24, second - nearest);
}

// Gives how much of a place is covered. Seen from far away, only the average is left, so that nothing flickers.
float FindCover(float2 place, float foam, float perPixel, float size)
{
    if (foam <= 0.004)
    {
        return 0.0;
    }

    float2 onFoam = place / size;
    float inPixel = perPixel / size;
    float lumps = FindRoughLumps((onFoam * 0.55) + 3.7, 61);
    float patchy = saturate((foam * 1.5) - (lumps * 0.75));
    float2 bent = onFoam + ((float2(FindSoftLumps(onFoam * 1.3, 65), FindSoftLumps((onFoam * 1.3) + 9.0, 66)) - 0.5) * 0.9);
    float net = max(FindNet(bent, patchy), FindNet((bent * 2.6) + 4.0, patchy * 0.7) * 0.7) * smoothstep(0.0, 0.3, patchy);

    // Where there is much foam, the holes between the lines are full of small bubbles.
    float seen = 1.0 - smoothstep(0.1, 0.4, inPixel * 3.0);
    float bubbles = lerp(0.5, FindRoughLumps((bent * 5.0) + 2.0, 91), seen);
    net = max(net * (0.7 + (0.5 * bubbles)), smoothstep(0.35, 1.0, patchy + ((bubbles - 0.5) * 0.7)) * 0.95);
    FoamBrightness = 0.6 + (0.55 * bubbles);
    float even = patchy * 0.7;
    return lerp(net, even, smoothstep(0.15, 0.6, inPixel));
}

float3 AddFoam(float3 color, float3 light, float haze)
{
    float3 foam = lerp(FoamLight * light * (0.8 * FoamBrightness), FindHazeLight(), haze);
    return lerp(color, foam, FoamHere * 0.93);
}

#ifdef HAS_WAVES

// Adds how steep the waves are at a place, which has its X and Z from a calm sea. It is the same as SeaWaves.cs works out.
void AddWaves(inout Surface surface, float2 calm)
{
    float2 perPixelX = ddx(calm);
    float2 perPixelY = ddy(calm);
    float2 rise = 0.0;
    float3 squeezed = 0.0;

    for (int index = 0; index < int(WaveCount); index++)
    {
        float2 direction = Waves[index].xy;
        float2 way = direction * WaveShapes[index].z / 6.2831853;
        float turn = max(abs(dot(direction, perPixelX)), abs(dot(direction, perPixelY)));
        float kept = 1.0 - smoothstep(0.7, 2.4, turn);
        float sine;
        float cosine;
        sincos(dot(direction, calm) + Waves[index].z, sine, cosine);
        rise -= direction * (Waves[index].w * kept * sine);
        squeezed += (WaveShapes[index].x * kept * cosine) * float3(way.x * way.x, way.y * way.y, way.x * way.y);
        float steepness = Waves[index].w * length(direction);
        surface.Lost += 0.5 * steepness * steepness * (1.0 - (kept * kept));
    }

    // Where the water is pushed together, the same rise goes over a shorter way.
    float2 left = 1.0 - squeezed.xy;
    float area = max((left.x * left.y) - (squeezed.z * squeezed.z), 0.05);
    surface.Slope += float2((left.y * rise.x) + (squeezed.z * rise.y), (left.x * rise.y) + (squeezed.z * rise.x)) / area;
}

void FindFoamOfWaves(float2 calm, float foam)
{
    float perPixel = max(length(ddx(calm)), length(ddy(calm)));
    float size = clamp(LongestWave * 0.02, 0.08, 1.2);
    FoamHere = FindCover(calm + (float2(0.31, 0.17) * FoamTime * size), foam, perPixel, size);
}

// The sun behind a wave shines through its crest, where there is little water.
float3 FindLightThroughCrest(float3 position, float3 view, float3 normal, float3 light)
{
    if (HasLight == 0.0 || HighestWave <= 0.0)
    {
        return 0.0;
    }

    float high = saturate(0.35 + (0.9 * (position.y - SeaHeight) / HighestWave));
    float2 toSun = normalize(TowardLight.xz + 0.0001);
    float2 ahead = normalize(view.xz + 0.0001);
    float against = 0.25 + (0.75 * pow(saturate((dot(toSun, ahead) * 0.5) + 0.5), 3.0));
    float steep = saturate(1.35 - normal.y - (0.5 * dot(normal, -view)));
    return CrestLight * light * (high * high * against * steep * 1.6);
}

// Far away, the air between takes over, so that the sea has no line where its mesh ends.
float3 FadeIntoHorizon(float3 color, float3 view, float wayToViewer)
{
    float far = 1.0 - exp2(-max(wayToViewer - 150.0, 0.0) / 900.0);
    return lerp(color, FindSky(float3(view.x, 0.0, view.z)), far * 0.96);
}

#endif

#ifdef HAS_FLOW

struct FlowPart
{
    float2 Way; // How far the water went since the ripples of this part began.
    float2 Aside; // Other ripples each time, so that nobody sees them begin again.
    float Share;
};

// The ripples run along with the water, which pulls them out of shape. So they begin again and again. There are two parts, and each begins
// while only the other is seen. Every place has its own moment for that, or all of the river would pulse.
FlowPart FindFlowPart(float2 place, float2 flow, int part)
{
    float cycles = FlowCycles + (FindSoftLumps(place * 0.35, 81) * 1.7) + (part * 0.5);
    float begun = fmod(floor(cycles), 1024.0);
    float share = frac(cycles);

    FlowPart result;
    result.Way = flow * (FlowSpeed * (share - 0.5) * FlowCycleSeconds);
    result.Aside = FindThreeChancesAt(int3(int(begun), part, 83)).xy * 97.0;
    result.Share = 1.0 - abs((share * 2.0) - 1.0);
    return result;
}

Surface FindFlowingRipples(float2 place, float2 flow, float2 perPixelX, float2 perPixelY)
{
    FlowPart first = FindFlowPart(place, flow, 0);
    FlowPart second = FindFlowPart(place, flow, 1);
    Surface one = FindRipples(place - first.Way + first.Aside, perPixelX, perPixelY);
    Surface other = FindRipples(place - second.Way + second.Aside, perPixelX, perPixelY);

    // Two different ripples on top of each other are flatter than one, so this keeps them as steep.
    float scale = 1.0 / sqrt((first.Share * first.Share) + (second.Share * second.Share));

    // Fast water is rough, and slow water smooth.
    float rough = lerp(0.35, 1.5, saturate(length(flow) * FlowSpeed / 2.5));
    Surface surface;
    surface.Slope = ((one.Slope * first.Share) + (other.Slope * second.Share)) * (scale * rough);
    surface.Lost = ((one.Lost * first.Share) + (other.Lost * second.Share)) * (rough * rough);
    return surface;
}

void FindFoamOfRiver(float2 place, float2 flow, float foam, float2 perPixelX, float2 perPixelY)
{
    FlowPart first = FindFlowPart(place, flow, 0);
    FlowPart second = FindFlowPart(place, flow, 1);
    float perPixel = max(length(perPixelX), length(perPixelY));
    float amount = saturate(foam * FoamAmount);
    static const float Size = 0.17;

    // Foam is pulled along with the water, so its pattern is longer that way.
    float one = FindCover(place - first.Way + first.Aside, amount, perPixel, Size);
    float other = FindCover(place - second.Way + second.Aside, amount, perPixel, Size);
    FoamHere = (one * first.Share) + (other * second.Share);
}

#endif
