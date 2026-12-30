// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>Turns directions with plain arithmetic, so that every computer gets the same result.</summary>
internal static class Turning
{
    /// <summary>Turns a direction to the left, or to the right for an angle below 0.</summary>
    /// <param name="direction">The direction, one tile long.</param>
    /// <param name="degrees">The angle, from -180 to 180.</param>
    public static Vector2 By(Vector2 direction, float degrees)
    {
        Vector2 turn = AreaCheck.GetDirection(MathF.Abs(degrees));
        return By(direction, degrees < 0f ? new Vector2(turn.X, -turn.Y) : turn);
    }

    /// <summary>Turns a direction toward another one, but not farther than allowed.</summary>
    /// <param name="direction">The direction, one tile long.</param>
    /// <param name="wanted">The other one, one tile long.</param>
    /// <param name="mostTurn">The direction to which the largest turn to the left takes the right side.</param>
    public static Vector2 Toward(Vector2 direction, Vector2 wanted, Vector2 mostTurn)
    {
        float along = (direction.X * wanted.X) + (direction.Y * wanted.Y);

        if (along >= mostTurn.X)
        {
            return wanted;
        }

        bool isLeft = (direction.X * wanted.Y) - (direction.Y * wanted.X) >= 0f;
        Vector2 turned = By(direction, isLeft ? mostTurn : new Vector2(mostTurn.X, -mostTurn.Y));

        // Thousands of small turns would otherwise make it longer or shorter.
        return turned / AreaCheck.GetLength(turned);
    }

    private static Vector2 By(Vector2 direction, Vector2 turn)
    {
        return new Vector2((direction.X * turn.X) - (direction.Y * turn.Y), (direction.X * turn.Y) + (direction.Y * turn.X));
    }
}
