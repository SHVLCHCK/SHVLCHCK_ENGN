// Lets the pieces of a whole picture fall towards the viewer. Each of them is a square around the piece, and the pixel shader keeps only what
// belongs to it.

cbuffer Pieces : register(b0, space1)
{
    float4 Moment; // The width of the picture for a height of 1, how far the change has come, a number for chance, and the height in pixels.
    float4 Hit; // The place of the hit from the middle.
    float4 PieceShapes[32]; // The middle, how far the farthest corner is away, and when it begins to fall.
    float4 PieceTurns[32]; // The axis of its turn, and how fast it turns.
};

struct PieceCorner
{
    float2 Place : TEXCOORD0; // On the old picture, from its middle, for a height of 1.
    nointerpolation float2 Looks : TEXCOORD1; // The number of the piece, and how much light falls on it.
    float4 Position : SV_Position;
};

PieceCorner main(uint cornerNumber : SV_VertexID, uint piece : SV_InstanceID)
{
    static const float2 Corners[6] = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, -1 }, { 1, 1 }, { -1, 1 } };
    static const float ViewDistance = 1.6;

    float4 shape = PieceShapes[piece];
    float time = max((Moment.y * 1.35) - shape.w, 0.0);
    float2 offset = Corners[cornerNumber] * shape.z;
    float angle = PieceTurns[piece].w * time;
    float sine;
    float cosine;
    sincos(angle, sine, cosine);
    float3 axis = PieceTurns[piece].xyz;
    float3 corner = float3(offset, 0.0);
    float3 turned = (corner * cosine) + (cross(axis, corner) * sine) + (axis * dot(axis, corner) * (1.0 - cosine));
    float3 looks = (float3(0.0, 0.0, 1.0) * cosine) + (cross(axis, float3(0.0, 0.0, 1.0)) * sine) + (axis * axis.z * (1.0 - cosine));

    float2 away = shape.xy - Hit.xy;
    float3 middle = float3(shape.xy + (away * time * 0.75), time * 0.55);
    middle.y += (0.35 * time) - (3.1 * time * time);
    float3 place = middle + turned;
    float depth = max(ViewDistance - place.z, 0.05);

    PieceCorner output;
    output.Place = shape.xy + offset;
    output.Looks = float2(piece, time > 0.0 ? lerp(1.0, 0.55 + (0.75 * abs(looks.z)) + (0.35 * looks.x), saturate(time * 6.0)) : 1.0);
    output.Position = float4(place.x * 2.0 * ViewDistance / Moment.x, place.y * 2.0 * ViewDistance, 0.0, depth);
    return output;
}
