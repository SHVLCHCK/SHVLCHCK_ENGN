// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>The figures of all enemies in a room. A figure whose enemy is gone waits for the next one of its kind, so that a crowd makes no garbage.</summary>
internal sealed class EnemyFigures
{
    private readonly Dictionary<string, Kind> kinds;
    private readonly Dictionary<Fighter, (Kind Kind, EnemyFigure Figure)> shown = [];
    private readonly CrowdLook crowd;
    private readonly string holds;
    private readonly Silhouette attackerLine;

    /// <param name="look">How the fight looks.</param>
    /// <param name="files">What the files say about the fight.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when an enemy has no figure, or a figure has a mistake.</exception>
    public EnemyFigures(FightLookFile look, FightFiles files, GameData data, GraphicsDevice graphics)
    {
        crowd = look.Crowd;
        holds = files.Fight.Holes.Begins;
        attackerLine = new Silhouette(crowd.AttackerLine) { Part = SilhouettePart.Edge, Width = crowd.AttackerLineWidth };

        foreach (string enemy in files.Enemies.Enemies.Keys)
        {
            if (!look.Enemies.ContainsKey(enemy))
            {
                throw DataMistake.In(FightLookFile.FileName, $"The enemy '{enemy}' has no figure in 'enemies'.");
            }
        }

        // Two enemies may have the same figure in two sizes, and then share its picture.
        Dictionary<string, FigureModel> models = look.Enemies.Values
            .DistinctBy(entry => entry.Figure)
            .ToDictionary(entry => entry.Figure, entry => FigureModel.Load(data, entry.Figure, entry.Movements, graphics));
        kinds = look.Enemies.ToDictionary(pair => pair.Key, pair => new Kind(models[pair.Value.Figure], pair.Value, []));
    }

    /// <summary>Gives the figure of somebody, or null for the heroine and for somebody who is gone.</summary>
    public EnemyFigure? Find(Fighter fighter)
    {
        return shown.TryGetValue(fighter, out (Kind Kind, EnemyFigure Figure) found) && found.Figure.Number == fighter.Number ? found.Figure : null;
    }

    /// <summary>Lets the figures of those who are gone wait. Call it for each step, before anybody new comes.</summary>
    public void Forget(ReadOnlySpan<FightEvent> events)
    {
        foreach (ref readonly FightEvent happened in events)
        {
            if (happened.Kind == FightEventKind.Gone)
            {
                Forget(happened.Fighter);
            }
        }
    }

    /// <summary>Forgets everybody, because another visit begins.</summary>
    public void Clear()
    {
        foreach ((Kind kind, EnemyFigure figure) in shown.Values)
        {
            kind.Unused.Push(figure);
        }

        shown.Clear();
    }

    public void Step(RoomVisit visit, float seconds)
    {
        foreach (Enemy enemy in visit.Enemies.All)
        {
            FindOrBegin(enemy, visit.Files.Moves).Step(enemy, crowd.Tint, visit.Calls.CanCall(enemy.Fighter), holds, seconds);
        }
    }

    public void Draw(in FigureDrawing drawing, FigurePainter painter, ReadOnlySpan<Enemy> enemies)
    {
        foreach (Enemy enemy in enemies)
        {
            Find(enemy.Fighter)?.Draw(drawing, painter, enemy.Fighter, attackerLine);
        }
    }

    private EnemyFigure FindOrBegin(Enemy enemy, MovesFile moves)
    {
        Fighter fighter = enemy.Fighter;

        if (Find(fighter) is EnemyFigure known)
        {
            return known;
        }

        // The fight uses the object of somebody who is gone again, also for another kind.
        Forget(fighter);
        Kind kind = kinds[enemy.Name];
        EnemyFigure figure = kind.Unused.Count > 0 ? kind.Unused.Pop() : new EnemyFigure(kind.Model, kind.Entry);
        figure.Begin(fighter, crowd.Tint, moves);
        shown.Add(fighter, (kind, figure));
        return figure;
    }

    private void Forget(Fighter fighter)
    {
        if (shown.Remove(fighter, out (Kind Kind, EnemyFigure Figure) gone))
        {
            gone.Kind.Unused.Push(gone.Figure);
        }
    }

    /// <summary>A kind of enemy, and its figures that nobody needs now.</summary>
    private sealed record Kind(FigureModel Model, FigureEntry Entry, Stack<EnemyFigure> Unused);
}
