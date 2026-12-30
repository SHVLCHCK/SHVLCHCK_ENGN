// Shows what belongs to one piece of a broken picture.

Texture2D<float4> OldPicture : register(t0, space2);
SamplerState OldPictureSampler : register(s0, space2);

cbuffer Break : register(b0, space3)
{
    float4 Moment; // The width of the picture for a height of 1, how far the change has come, a number for chance, and the height in pixels.
    float4 Count; // How many pieces there are.
    float4 EdgeColor;
    float4 Seeds[16]; // Two in each. A place belongs to the piece with the nearest one.
};

float4 main(float2 place : TEXCOORD0, nointerpolation float2 looks : TEXCOORD1) : SV_Target0
{
    int piece = int(looks.x + 0.5);
    float4 own = Seeds[piece >> 1];
    float2 ownSeed = (piece & 1) == 0 ? own.xy : own.zw;
    float nearest = 1000.0;

    for (int index = 0; index < int(Count.x + 0.5); index++)
    {
        float4 pair = Seeds[index >> 1];
        float2 seed = (index & 1) == 0 ? pair.xy : pair.zw;

        if (index != piece)
        {
            // How far it is to the border between both.
            float2 way = seed - ownSeed;
            nearest = min(nearest, dot(((seed + ownSeed) * 0.5) - place, way) / max(length(way), 0.00001));
        }
    }

    float2 at = float2((place.x / Moment.x) + 0.5, 0.5 - place.y);
    float2 inside = min(at, 1.0 - at) * float2(Moment.x, 1.0);

    if (nearest < 0.0 || min(inside.x, inside.y) < 0.0)
    {
        discard;
    }

    // The edges of the glass catch the light as soon as it breaks.
    float begun = saturate(Moment.y * 14.0);
    float edge = saturate(1.0 - (nearest * 130.0)) * begun;
    float3 color = OldPicture.SampleLevel(OldPictureSampler, at, 0.0).rgb * looks.y;
    return float4(lerp(color, EdgeColor.rgb, edge * EdgeColor.a), 1.0);
}
