// 261230_code
// 261228_documentation
using Shvlchck.Cli.Setup;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Cli.Effects;

/// <summary>Lists the effects of the library in SFXEDTR, and copies one with its sounds into a game.</summary>
internal sealed class EffectsCommand(TextWriter output, TextWriter errors)
{
    /// <summary>The option with which other files of the game may be replaced.</summary>
    public const string ReplaceOption = "--replace";

    private const string LibraryFolder = "editors/SFXEDTR/src/data";

    /// <summary>Lists every effect with the sentence that says what it is.</summary>
    /// <param name="startingFolder">Any folder inside the engine's repository, or inside a game that has a folder of its own.</param>
    public int List(string startingFolder)
    {
        return Run(startingFolder, (shelf, _) =>
        {
            foreach (IGrouping<EffectTheme, ShelfEffect> theme in shelf.Effects.GroupBy(effect => effect.File.Theme).OrderBy(theme => theme.Key))
            {
                output.WriteLine(EffectNames.Describe(theme.Key));
                int width = theme.Max(effect => GetShortName(effect).Length);

                foreach (ShelfEffect effect in theme.OrderBy(GetShortName, StringComparer.Ordinal))
                {
                    string views = string.Join(" and ", effect.File.Views.Select(EffectNames.Describe));
                    output.WriteLine($"  {GetShortName(effect).PadRight(width)}  {effect.File.About} ({views})");
                }

                output.WriteLine();
            }

            output.WriteLine("Copy one into a game with: effects <effect> <program>");
            return ExitCode.Success;
        });
    }

    /// <summary>Copies an effect into the data folder of a game. Nothing is replaced unless that was asked for.</summary>
    /// <param name="startingFolder">Any folder inside the engine's repository, or inside a game that has a folder of its own.</param>
    /// <param name="effectName">The name of the file without its ending, or the name that people read.</param>
    /// <param name="programPath">The folder of the game.</param>
    /// <param name="canReplace">Whether other files with the same names may be replaced.</param>
    public int Copy(string startingFolder, string effectName, string programPath, bool canReplace)
    {
        return Run(startingFolder, (shelf, library) =>
        {
            if (shelf.Effects.FirstOrDefault(effect => IsNamed(effect, effectName)) is not ShelfEffect effect)
            {
                errors.WriteLine($"There is no effect '{effectName}'. The effects command without anything after it lists them all.");
                return ExitCode.Failed;
            }

            GameEffects game = GameEffects.Open(programPath);
            IReadOnlyList<string> inTheWay = game.Copy(effect, library.ReadBytes, canReplace);

            if (inTheWay.Count > 0)
            {
                errors.WriteLine(
                    $"Nothing was copied, because {game.Title} has other files with these names: {string.Join(", ", inTheWay)}. "
                        + $"Add {ReplaceOption} at the end to replace them, which cannot be undone.");
                return ExitCode.Failed;
            }

            output.WriteLine($"Copied {effect.File.Name} to {game.GetPath(effect)}");

            if (!game.HasLibrary)
            {
                output.WriteLine(
                    "The game does not use Shvlchck.Effects yet. Add it to its project file, as \"Play an effect from the library\" in "
                        + "docs/man/AI-Guide.md shows.");
            }

            if (HasWords(effect))
            {
                output.WriteLine(
                    "The effect writes words or numbers. Give the EffectPlayer a font as WordFont before you start it, or Start stops the game.");
            }

            return ExitCode.Success;
        });
    }

    private static bool HasWords(ShelfEffect effect)
    {
        return effect.File.Parts?.Any(part => part is WordPart && part.IsOff != true) == true;
    }

    private int Run(string startingFolder, Func<EffectShelf, GameData, int> use)
    {
        try
        {
            using GameData library = GameData.OpenFolder(Path.Combine(Workplace.FindFrom(startingFolder).EngineFolder, LibraryFolder));
            EffectShelf shelf = EffectShelf.Read(library.FileNames, library.ReadBytes);

            foreach (string problem in shelf.DescribeProblems())
            {
                errors.WriteLine(problem);
            }

            return use(shelf, library);
        }
        catch (Exception exception) when (exception is SetupException or ShvlchckException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine(exception.Message);
            return ExitCode.Failed;
        }
    }

    private static string GetShortName(ShelfEffect effect)
    {
        return Path.GetFileNameWithoutExtension(effect.FileName);
    }

    private static bool IsNamed(ShelfEffect effect, string name)
    {
        return string.Equals(GetShortName(effect), name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effect.File.Name, name, StringComparison.OrdinalIgnoreCase);
    }
}
