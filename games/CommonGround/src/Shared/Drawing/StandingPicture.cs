// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>Draws the ground and everybody on it, so that whoever stands lower on the picture covers those behind them.</summary>
internal sealed class StandingPicture(GroundPicture ground, HeroinePicture heroinePicture, EnemyPictures enemyPictures)
{
    private readonly DrawOrder order = new();

    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="view">The camera.</param>
    /// <param name="heroine">The heroine.</param>
    /// <param name="enemies">All others.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, Camera view, Fighter heroine, ReadOnlySpan<Enemy> enemies, float blend)
    {
        Vector2 middle = new(view.Target.X, view.Target.Y);
        Vector2 half = view.GetViewSize(frame.ScreenSize) / 2f;
        TileRange visible = TileRange.Find(middle - half, middle + half);
        order.Clear();
        ground.Draw(frame, visible, order);
        AddFigures(visible.Grow(ground.MostTilesAround), heroine, enemies, blend);
        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            (StandingKind kind, int number) = order[index];

            if (kind != StandingKind.Figure)
            {
                ground.DrawStanding(frame, kind, number);
            }
            else if (number == enemies.Length)
            {
                heroinePicture.Draw(frame, heroine, FindGround(heroine, blend), blend);
            }
            else
            {
                enemyPictures.Draw(frame, enemies[number], FindGround(enemies[number].Fighter, blend), blend);
            }
        }
    }

    /// <summary>Puts everybody into the order whom the picture shows. The number after the last enemy is the heroine.</summary>
    private void AddFigures(TileRange visible, Fighter heroine, ReadOnlySpan<Enemy> enemies, float blend)
    {
        for (int index = 0; index < enemies.Length; index++)
        {
            if (visible.Contains(enemies[index].Fighter.Feet))
            {
                order.Add(StandingKind.Figure, index, FindFeet(enemies[index].Fighter, blend).Y);
            }
        }

        order.Add(StandingKind.Figure, enemies.Length, FindFeet(heroine, blend).Y);
    }

    private static Vector2 FindFeet(Fighter fighter, float blend)
    {
        return Vector2.Lerp(fighter.PreviousFeet, fighter.Feet, blend);
    }

    /// <summary>The box is where the feet are, so the point between them is in its middle.</summary>
    private static Vector2 FindGround(Fighter fighter, float blend)
    {
        return FindFeet(fighter, blend) + new Vector2(0f, fighter.Body.Y / 2f);
    }
}
