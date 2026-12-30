// Where the pictures of what the ground remembers lie in the world.

struct MemoryNow
{
    // These come from GroundMemoryUniforms.cs, in the same order.
    float2 Middle; // The X and Z around which it remembers.
    float Reach;
    float PicturesPerUnit; // How much of a picture one unit of the world is. The pictures repeat, and only one of them is near enough.
    float CellSize;
    float MostDepth;
    float IsOnlyInSnow;
    float Unused;
};

// Gives how much of the memory one sees at a place. It fades at its edge, so that no mark comes or goes at once.
float FindShareOfMemory(MemoryNow memory, float2 place)
{
    float2 away = abs(place - memory.Middle);
    return 1.0 - smoothstep(memory.Reach * 0.85, memory.Reach, max(away.x, away.y));
}
