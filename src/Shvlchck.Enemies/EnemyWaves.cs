// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.Enemies;

/// <summary>Brings enemies in waves, as <c>waves.json</c> says.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in each step of the fight, right before <see cref="EnemyGroup.Step"/>. Enemies that the game adds to the group by
/// itself belong to no wave.<br/>
/// Every wave comes to an end. Nobody appears where no way leads to the hero. Whoever loses the way later, such as behind a door that closed,
/// comes again from somewhere else after a few seconds. When there is no place for somebody for ten seconds, they stay away.<br/>
/// The same seed and the same steps have the same waves on every computer.
/// </remarks>
public sealed class EnemyWaves
{
    /// <summary>How long somebody waits for a free mark until any place will do.</summary>
    private const float SecondsForMarks = 3f;

    /// <summary>How long somebody waits for any place at all.</summary>
    private const float SecondsForAnyPlace = 10f;

    /// <summary>How long somebody can be without a way to the hero.</summary>
    private const float SecondsWithoutWay = 4f;

    /// <summary>How often each one's way is looked at.</summary>
    private const int LooksPerSecond = 2;

    private readonly EnemyGroup group;
    private readonly WavesFile file;
    private readonly WavePlaces places;
    private readonly int stepsPerSecond;
    private readonly float howMany;
    private readonly float howFast;

    /// <summary>Everybody who still has to come, for each entry of each wave.</summary>
    private readonly List<Arriving>[] arrivings;
    private int stepsSinceBeginning;
    private int stepsSinceBeaten;
    private int stepCount;

    /// <summary>Creates waves of which none has begun.</summary>
    /// <param name="group">The enemies to which they come.</param>
    /// <param name="file">The waves.</param>
    /// <param name="random">The random numbers of the game. They pick the places.</param>
    /// <param name="stepsPerSecond">How many steps make one second, which is <c>stepsPerSecond</c> in <c>game.json</c>.</param>
    /// <param name="difficulty">
    /// One of the <see cref="WavesFile.Difficulties"/>, or null for the waves exactly as they are in the file. It also sets
    /// <see cref="EnemyGroup.Tempo"/>.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when an enemy, a mark or the difficulty is missing.</exception>
    public EnemyWaves(EnemyGroup group, WavesFile file, RandomNumbers random, int stepsPerSecond, string? difficulty = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);

        // Whoever loaded the file with the same enemies and the same map has read about these mistakes already.
        if (file.FindMistakes(group.File, group.Map).FirstOrDefault() is { Message: string mistake })
        {
            throw new ArgumentException(mistake, nameof(file));
        }

        this.group = group;
        this.file = file;
        this.stepsPerSecond = stepsPerSecond;
        places = new WavePlaces(group, random, file.TilesFromHero);
        (howMany, howFast) = (1f, 1f);

        if (difficulty is not null)
        {
            WaveDifficulty chosen = file.Difficulties?.GetValueOrDefault(difficulty)
                ?? throw new ArgumentException(
                    $"There is no difficulty '{difficulty}'. They are {EnemiesFile.ListNames(file.Difficulties?.Keys ?? [])}.", nameof(difficulty));
            (howMany, howFast) = (chosen.HowMany, chosen.HowFast);
            group.Tempo = chosen.Tempo;
        }

        arrivings = [.. file.Waves.Select(wave => wave.Comes.Select(Prepare).ToList())];
    }

    /// <summary>Gets how many waves there are.</summary>
    public int Count => file.Waves.Count;

    /// <summary>Gets which wave began last, counted from 1. Before the first one it is 0.</summary>
    public int Number { get; private set; }

    /// <summary>Gets whether a wave began in the last step, such as for a sound.</summary>
    public bool HasJustBegun { get; private set; }

    /// <summary>
    /// Gets how many enemies of the waves so far are left: those who are there, and those who still come. Whoever was beaten counts until it can
    /// no longer be seen, because others can still come out of it.
    /// </summary>
    public int RemainingCount { get; private set; }

    /// <summary>Gets whether all waves have come and everybody in them is beaten.</summary>
    public bool AreOver => Number == Count && RemainingCount == 0;

    /// <summary>
    /// Gets how long it takes until the next wave, in seconds. It is infinite after the last one, and while somebody has to be beaten first.
    /// </summary>
    public float SecondsUntilNext
    {
        get
        {
            if (Number == Count || (file.Waves[Number].Begins is BeginsWhenBeaten && RemainingCount > 0))
            {
                return float.PositiveInfinity;
            }

            return (float)Math.Max(CountStepsUntil(file.Waves[Number].Begins) - StepsWaited, 0) / stepsPerSecond;
        }
    }

    /// <summary>Gets how far away from the hero everybody appears, in tiles.</summary>
    public float TilesFromHero => file.TilesFromHero;

    private int StepsWaited => file.Waves[Number].Begins is BeginsWhenBeaten ? stepsSinceBeaten : stepsSinceBeginning;

    /// <summary>
    /// Says what the camera shows, for enemies that come from the <c>edges</c>. Call it whenever the camera moves. Without it, they come from
    /// the edges of a view of 20 by 12 tiles around the hero.
    /// </summary>
    /// <param name="center">The middle of the view, in tiles.</param>
    /// <param name="tiles">How wide and high it is, in tiles.</param>
    public void SetView(Vector2 center, Vector2 tiles)
    {
        NumberCheck.ThrowIfNotFinite(center, nameof(center));
        NumberCheck.ThrowIfNotAboveZero(tiles.X, nameof(tiles));
        NumberCheck.ThrowIfNotAboveZero(tiles.Y, nameof(tiles));
        places.View = (center, tiles);
    }

    /// <summary>Goes on by one step: begins the next wave when its time has come, and brings whoever has to come now.</summary>
    /// <param name="hero">Whom they are after.</param>
    public void Step(Fighter hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        stepCount++;
        stepsSinceBeginning++;
        TakeThoseWithoutWay(hero);
        RemainingCount = CountLeft();
        stepsSinceBeaten = RemainingCount == 0 ? stepsSinceBeaten + 1 : 0;
        HasJustBegun = false;

        if (Number < Count && IsTimeForNext())
        {
            Number++;
            HasJustBegun = true;
            stepsSinceBeginning = 0;
            stepsSinceBeaten = 0;
        }

        for (int wave = 0; wave < Number; wave++)
        {
            foreach (Arriving arriving in arrivings[wave])
            {
                Bring(arriving, wave + 1, hero);
            }
        }

        RemainingCount = CountLeft();
    }

    /// <summary>
    /// Adds the waves to the state of the game, for a run without a window. Call it from <c>ReportState</c> of the game, with a group of its own
    /// such as <c>state.AddGroup("waves")</c>.
    /// </summary>
    /// <param name="state">The group that gets them.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        EnemyReport.Write(this, state);
    }

    private Arriving Prepare(WaveArrival arrival)
    {
        int count = arrival.Count == 1 ? 1 : Math.Max((int)MathF.Round(arrival.Count * howMany), 1);
        return new Arriving(arrival, count, CountSteps(arrival.AfterSeconds ?? 0f), CountSteps(arrival.OverSeconds ?? 0f));
    }

    private bool IsTimeForNext()
    {
        WaveBeginning begins = file.Waves[Number].Begins;
        return (begins is not BeginsWhenBeaten || RemainingCount == 0) && StepsWaited >= CountStepsUntil(begins);
    }

    private int CountStepsUntil(WaveBeginning begins)
    {
        return CountSteps(begins.Seconds);
    }

    private void Bring(Arriving arriving, int wave, Fighter hero)
    {
        if (arriving.Left == 0)
        {
            return;
        }

        arriving.StepCount++;

        while (arriving.IsSomebodyDue)
        {
            bool isAnyPlaceFine = arriving.StepsWaited >= SecondsForMarks * stepsPerSecond;

            if (places.Bring(arriving.Settings, hero, isAnyPlaceFine) is Enemy enemy)
            {
                EnemyGroup.Send(enemy, wave);
                arriving.NoteOne();
            }
            else if (arriving.StepsWaited++ >= SecondsForAnyPlace * stepsPerSecond)
            {
                // There is no place for them, so the wave would never end.
                arriving.NoteOne();
            }
            else
            {
                break;
            }
        }
    }

    /// <summary>Takes away whoever has had no way to the hero for a while, and lets another one come instead.</summary>
    private void TakeThoseWithoutWay(Fighter hero)
    {
        int stepsBetweenLooks = Math.Max(stepsPerSecond / LooksPerSecond, 1);

        foreach (Enemy enemy in group.All)
        {
            Fighter fighter = enemy.Fighter;

            if (enemy.Wave == 0 || fighter.IsBeaten || fighter.IsGone || (stepCount + fighter.Number) % stepsBetweenLooks != 0)
            {
                continue;
            }

            enemy.StepsWithoutWay = group.IsWayFree(enemy.Settings, fighter.Feet, hero) ? 0 : enemy.StepsWithoutWay + stepsBetweenLooks;

            if (enemy.StepsWithoutWay >= SecondsWithoutWay * stepsPerSecond)
            {
                group.Fight.Remove(fighter);
                LetComeAgain(enemy);
            }
        }
    }

    /// <summary>Whoever came out of somebody else, or was called, has no entry of its own and stays away.</summary>
    private void LetComeAgain(Enemy enemy)
    {
        foreach (Arriving arriving in arrivings[enemy.Wave - 1])
        {
            if (arriving.TryGiveBack(enemy.Name))
            {
                return;
            }
        }
    }

    private int CountLeft()
    {
        int left = 0;

        foreach (Enemy enemy in group.All)
        {
            // Whoever was beaten can still become others in this step.
            bool isThere = !enemy.Fighter.IsGone || enemy.Fighter.IsBeaten;
            left += enemy.Wave > 0 && isThere ? 1 : 0;
        }

        for (int wave = 0; wave < Number; wave++)
        {
            foreach (Arriving arriving in arrivings[wave])
            {
                left += arriving.Left;
            }
        }

        return left;
    }

    private int CountSteps(float seconds)
    {
        return (int)MathF.Round(seconds / howFast * stepsPerSecond);
    }

    /// <summary>Those of one kind who still have to come in a wave.</summary>
    /// <param name="settings">What the file says.</param>
    /// <param name="count">How many there are in all.</param>
    /// <param name="stepsBefore">When the first one comes.</param>
    /// <param name="stepsOver">How long it takes until all have come.</param>
    private sealed class Arriving(WaveArrival settings, int count, int stepsBefore, int stepsOver)
    {
        private int came;

        public WaveArrival Settings => settings;

        public int Left => count - came;

        public int StepCount { get; set; }

        /// <summary>Gets or sets how long the next one has been waiting for a place.</summary>
        public int StepsWaited { get; set; }

        /// <summary>Gets whether it is time for the next one. They come at equal times.</summary>
        public bool IsSomebodyDue => came < count && StepCount - 1 >= stepsBefore + (int)((long)came * stepsOver / count);

        public void NoteOne()
        {
            came++;
        }

        /// <summary>Lets one come again, if it was one of these.</summary>
        public bool TryGiveBack(string name)
        {
            if (settings.Enemy != name || came == 0)
            {
                return false;
            }

            came--;
            return true;
        }
    }
}
