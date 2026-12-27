// Gives how much light of one lamp arrives at a pixel. The graphics card adds it to that of the other lamps.

struct LampCorner
{
    float2 FromCenter : TEXCOORD0;
    nointerpolation float3 Light : TEXCOORD1;
};

float4 main(LampCorner input) : SV_Target0
{
    // This is 1 in the middle and 0 at the end, and is level at both, so that no point and no edge can be seen.
    float share = saturate(1.0 - dot(input.FromCenter, input.FromCenter));
    return float4(input.Light * share * share, 0.0);
}
