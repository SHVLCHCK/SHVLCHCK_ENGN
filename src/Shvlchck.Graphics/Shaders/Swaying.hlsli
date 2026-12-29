// Bends what stands on the ground, such as a blade or a tree. It bends like a rod whose length stays the same.

struct Bent
{
    float Along; // How far the place is from the root, in the direction of the bend.
    float Up;
    float Turn; // How far the rod leans there, in radians.
};

// Gives where a place on the middle of a rod is. The way is measured along the rod, and the curve in radians for each unit.
Bent FindBent(float way, float curve)
{
    Bent bent;
    bent.Turn = way * curve;

    // With hardly any curve, dividing by it would lose all digits.
    bool isStraight = abs(curve) < 0.0001;
    float divisor = isStraight ? 1.0 : curve;
    bent.Along = isStraight ? way * bent.Turn * 0.5 : (1.0 - cos(bent.Turn)) / divisor;
    bent.Up = isStraight ? way : sin(bent.Turn) / divisor;
    return bent;
}

// Gives how far something leans in a wind, from 0 without any to almost 1 in a storm.
float FindLeaning(float windSpeed)
{
    return 1.0 - exp(-windSpeed / 9.0);
}
