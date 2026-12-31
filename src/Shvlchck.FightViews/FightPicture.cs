// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.TileMaps;

namespace Shvlchck.FightViews;

/// <summary>Draws the ground of a fight that is seen from above and everybody on it, so that whoever stands lower on the picture covers those behind them.</summary>
/// <param name="ground">The ground.</param>
/// <param name="heroPicture">The picture of the hero.</param>
/// <param name="enemyPictures">The pictures of all others.</param>
public sealed class FightPicture(MapGround ground, HeroPicture heroPicture, EnemyPictures enemyPictures)
{
    private readonly MapOrder order = new();

    /// <summary>Draws all of them.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="view">The camera.</param>
    /// <param name="hero">The hero.</param>
    /// <param name="enemies">All others.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, Camera view, Fighter hero, ReadOnlySpan<Enemy> enemies, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(hero);

        TileRange visible = TilesInView.Find(view, frame.ScreenSize);
        order.Clear();
        ground.Draw(frame, visible, order);
        AddFigures(visible.Grow(ground.MostTilesAround), hero, enemies, blend);
        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            if (ground.DrawStanding(frame, order[index]))
            {
                continue;
            }

            int number = order[index].Number;

            if (number == enemies.Length)
            {
                heroPicture.Draw(frame, hero, FindGround(hero, blend), blend);
            }
            else
            {
                enemyPictures.Draw(frame, enemies[number], FindGround(enemies[number].Fighter, blend), blend);
            }
        }
    }

    /// <summary>Puts everybody into the order whom the picture shows. The number after the last enemy is the hero.</summary>
    private void AddFigures(TileRange visible, Fighter hero, ReadOnlySpan<Enemy> enemies, float blend)
    {
        for (int index = 0; index < enemies.Length; index++)
        {
            if (visible.Contains(enemies[index].Fighter.Feet))
            {
                order.AddFigure(index, FindFeet(enemies[index].Fighter, blend).Y);
            }
        }

        order.AddFigure(enemies.Length, FindFeet(hero, blend).Y);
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
