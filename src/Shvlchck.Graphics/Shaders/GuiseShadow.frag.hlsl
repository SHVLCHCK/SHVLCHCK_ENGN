// Draws a thing that is dissolving into the shadow map, so that its shadow goes together with it.

#include "Guise.hlsli"

void main(SilhouetteCorner input)
{
    Guised guised = FindGuise(input);

    // A shadow map has no half shadows, so a point of the thing either throws one or not.
    clip((guised.Color.a * guised.Share) - 0.5);
}
