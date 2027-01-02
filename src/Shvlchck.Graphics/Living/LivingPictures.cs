// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Makes painted pictures live as a data file says, such as all cards of a game. No two of them move in step.</summary>
/// <remarks>
/// <code>
/// living = LivingPictures.Load(start.Data, "living-pictures.json");       // In Load.
/// living.Step(stepSeconds);                                               // In Update.
/// frame.Draw(living.Create("kraken", texture, size, look: "sea", shine: "golden") with { Position = place });   // In Draw.
/// </code>
/// </remarks>
public sealed class LivingPictures
{
    private readonly string fileName;
    private readonly LivingPicturesFile file;

    /// <summary>A float would get too coarse for smooth movements after some hours.</summary>
    private double seconds;

    private LivingPictures(string fileName, LivingPicturesFile file)
    {
        this.fileName = fileName;
        this.file = file;
    }

    /// <summary>Gets or sets whether only the soft light breathes. Connect it to the setting for players who do not want much to move.</summary>
    public bool IsCalm { get; set; }

    /// <summary>Gets what the file says, such as to list the names of its looks.</summary>
    public LivingPicturesFile File => file;

    /// <summary>Reads and checks a file.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as "living-pictures.json".</param>
    /// <returns>The looks, the shines and the eyes.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public static LivingPictures Load(GameData data, string fileName)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.ReadChecked(() =>
        {
            LivingPicturesFile file = data.Read(fileName, LivingPicturesFile.Format);
            ThrowIfTooManyEyes(fileName, file);
            return new LivingPictures(fileName, file);
        });
    }

    /// <summary>Lets time go by. Call it in each step of the game, also while the game is paused if its pictures should go on.</summary>
    /// <param name="stepSeconds">How long this step is.</param>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        seconds += stepSeconds;
    }

    /// <summary>Gives a picture as it is now. Say with <c>with</c> where it is and how it is turned.</summary>
    /// <param name="name">What the game calls the picture. The file finds its eyes by it, and it decides where in its movement the picture is.</param>
    /// <param name="texture">The picture.</param>
    /// <param name="size">How wide and high it is, in units of the world.</param>
    /// <param name="look">The name of its look in the file.</param>
    /// <param name="shine">The name of the light that sweeps over it, or null for none.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has no such look or shine. The message lists those it has.</exception>
    public LivingPicture Create(string name, Texture texture, Vector2 size, string look, string? shine = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(look);

        return new LivingPicture(texture, size)
        {
            Look = Find(file.Looks, "look", look),
            Shine = shine is null ? null : Find(file.Shines, "shine", shine),
            Eyes = file.Eyes?.GetValueOrDefault(name),
            Seconds = (float)seconds,
            Seed = FindSeed(name),
            IsCalm = IsCalm,
        };
    }

    private static void ThrowIfTooManyEyes(string fileName, LivingPicturesFile file)
    {
        foreach ((string name, IReadOnlyList<LivingEye> eyes) in file.Eyes ?? new Dictionary<string, IReadOnlyList<LivingEye>>())
        {
            if (eyes.Count > LivingEye.MostEyes)
            {
                throw new ShvlchckException(
                    GraphicsErrorCodes.WrongLivingPicture,
                    $"{fileName}: The picture '{name}' has {eyes.Count} glowing eyes, but there can be at most {LivingEye.MostEyes}.");
            }
        }
    }

    /// <summary>Gives a number from 0 to 1 that is always the same for a name, on every computer.</summary>
    private static float FindSeed(string name)
    {
        const int Spread = 31;
        int number = 0;

        foreach (char letter in name)
        {
            number = unchecked((number * Spread) + letter);
        }

        return SteadyNoise.FindNumber(number, place: 1);
    }

    private TValue Find<TValue>(IReadOnlyDictionary<string, TValue>? values, string kind, string name)
        where TValue : class
    {
        if (values is not null && values.TryGetValue(name, out TValue? value))
        {
            return value;
        }

        string others = values is null or { Count: 0 } ? "It has none." : $"It has these: {string.Join(", ", values.Keys)}.";
        throw new ShvlchckException(GraphicsErrorCodes.WrongLivingPicture, $"{fileName} has no {kind} '{name}'. {others}");
    }
}
