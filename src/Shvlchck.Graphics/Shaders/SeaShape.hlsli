// The shape of a sea. SeaWaves.cs works out the same in C#, so that things can float on it.

struct SeaPlace
{
    float3 Position;
    float Foam;
};

// Gives how close the water is to folding over at a moment. 0 is a calm sea, and 1 is a sharp edge.
float FindFolding(float2 calm, float secondsAgo)
{
    float3 squeezed = 0.0; // How much the water is pushed together: along X, along Z, and across.

    for (int index = 0; index < int(WaveCount); index++)
    {
        float2 direction = Waves[index].xy;
        float2 way = direction * WaveShapes[index].z / 6.2831853;
        float folded = WaveShapes[index].x * cos(dot(direction, calm) + Waves[index].z + (WaveShapes[index].y * secondsAgo));
        squeezed += folded * float3(way.x * way.x, way.y * way.y, way.x * way.y);
    }

    return 1.0 - (((1.0 - squeezed.x) * (1.0 - squeezed.y)) - (squeezed.z * squeezed.z));
}

// Foam begins where a wave gets steep, and then stays on that water and fades. Nothing is remembered. The waves of the last seconds are
// worked out again instead, so a picture is the same whenever it is drawn.
float FindFoam(float2 calm)
{
    static const int Moments = 9;
    static const float FadesPerMoment = 0.86;

    // Less foam begins only at steeper places.
    float begins = 0.27 / (0.27 + (0.6 * min(FoamAmount, 3.0)));
    float most = 0.0;
    float left = 1.0;

    for (int moment = 0; moment < Moments; moment++)
    {
        float folding = FindFolding(calm, moment * FoamMoment);
        most = max(most, smoothstep(begins, begins + 0.25, folding) * left);
        left *= FadesPerMoment;
    }

    return FoamAmount > 0.0 ? most * saturate(FoamAmount * 2.0) : 0.0;
}

// Gives how much of a wave the mesh can show when its corners are so far apart.
float FindShown(int index, float spacing)
{
    return 1.0 - smoothstep(0.12, 0.3, spacing / WaveShapes[index].z);
}

SeaPlace FindSeaPlace(float2 calm, float spacing)
{
    SeaPlace place;
    place.Position = float3(calm.x, SeaHeight, calm.y);

    for (int index = 0; index < int(WaveCount); index++)
    {
        float2 direction = Waves[index].xy;
        float radiansPerUnit = 6.2831853 / WaveShapes[index].z;
        float shown = FindShown(index, spacing);
        float sine;
        float cosine;
        sincos(dot(direction, calm) + Waves[index].z, sine, cosine);
        place.Position.y += Waves[index].w * shown * cosine;
        place.Position.xz -= direction * (WaveShapes[index].x * shown * sine / (radiansPerUnit * radiansPerUnit));
    }

    place.Foam = FoamAmount > 0.0 && spacing < LongestWave * 0.3 ? FindFoam(calm) : 0.0;
    return place;
}
