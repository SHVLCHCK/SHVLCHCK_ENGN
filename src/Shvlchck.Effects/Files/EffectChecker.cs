// 261228_code
// 261228_documentation
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>Finds mistakes in the file of an effect that its schema cannot see, such as a part that waits for itself.</summary>
/// <remarks>Games, the check command and SFXEDTR all use it, so they can never disagree.</remarks>
internal sealed class EffectChecker
{
    /// <summary>More flashes than this in one second can make people ill. No setting changes it.</summary>
    public const int MostFlashesPerSecond = 3;

    /// <summary>So many parts can wait at once, because a playing effect has a fixed number of places for them.</summary>
    public const int MostParts = 32;

    private const int MostControls = 4;

    private readonly byte[] contents;
    private readonly string displayName;
    private readonly EffectFile file;
    private readonly JsonObject json;
    private readonly List<DataProblem> problems = [];

    private EffectChecker(byte[] contents, string displayName)
    {
        this.contents = contents;
        this.displayName = displayName;
        json = EffectText.Parse(contents);
        file = json.Deserialize(EffectsJson.Default.EffectFile)!;
    }

    private IReadOnlyList<EffectPart> Parts => file.Parts ?? [];

    /// <summary>Finds everything that is wrong with a file, first with the help of its schema.</summary>
    /// <param name="contents">The bytes of the file.</param>
    /// <param name="displayName">The name to use in the messages.</param>
    /// <param name="otherFiles">The files that it can name, such as sounds, or null to believe that they are there.</param>
    public static IReadOnlyList<DataProblem> Check(byte[] contents, string displayName, DataFileIndex? otherFiles)
    {
        IReadOnlyList<DataProblem> problems = DataFileChecker.Check(contents, displayName, EffectFile.Format.Shape, otherFiles);
        return problems.Count > 0 ? problems : CheckMeaning(contents, displayName);
    }

    /// <summary>Finds what a schema cannot say, in a file that fits its schema.</summary>
    public static IReadOnlyList<DataProblem> CheckMeaning(byte[] contents, string displayName)
    {
        EffectChecker checker = new(contents, displayName);
        checker.CheckFamily();
        checker.CheckColors();
        checker.CheckOwnCurves();
        checker.CheckCurveNames();
        checker.CheckParts();
        checker.CheckControls();

        if (checker.problems.Count == 0)
        {
            checker.CheckStyles();
            checker.CheckFlashes();
        }

        return [.. checker.problems.OrderBy(problem => problem.Line)];
    }

    private void CheckFamily()
    {
        string[] families = [.. EffectText.SingleGroups.Prepend("parts").Where(name => json[name] is not null)];

        if (families.Length != 1)
        {
            string found = families.Length == 0
                ? "The file does not say what the effect does"
                : $"The file has {string.Join(" and ", families.Select(name => $"'{name}'"))}";
            AddProblem("name", $"{found}. It needs exactly one of 'parts', {string.Join(", ", EffectText.SingleGroups.Select(name => $"'{name}'"))}.");
        }

        if (file.Parts is { Count: 0 or > MostParts })
        {
            AddProblem("parts", $"'parts' has {file.Parts.Count} parts. It must have 1 to {MostParts}.");
        }

        if (file.Views.Count == 0)
        {
            AddProblem("views", "'views' is empty. Write \"2d\", \"3d\" or both.");
        }

        if (file.Parts is null)
        {
            CheckUnusedMultiplier("size", file.Size);
            CheckUnusedMultiplier("speed", file.Speed);
        }

        if (file.Sky is { Haze: null })
        {
            CheckUnusedMultiplier("strength", file.Strength);
        }
    }

    private void CheckUnusedMultiplier(string name, float? value)
    {
        if (value is not null)
        {
            AddProblem(name, $"'{name}' changes nothing in this effect. Remove it.");
        }
    }

    private void CheckColors()
    {
        HashSet<string> used = [];

        foreach ((string path, string color) in FindColorNames())
        {
            used.Add(color);

            if (!file.Colors.ContainsKey(color))
            {
                AddUnknownName(path, color, "There is no such color in 'colors'.", file.Colors.Keys);
            }
        }

        foreach (string color in file.Colors.Keys.Where(color => !used.Contains(color)))
        {
            AddProblem($"colors.{color}", $"Nothing uses the color \"{color}\", so changing it would change nothing. Remove it, or use it.");
        }
    }

    private IEnumerable<(string Path, string Color)> FindColorNames()
    {
        IEnumerable<(string Path, string? Color)> names = Parts
            .SelectMany((part, index) => part.GetColorNames().Select(name => ($"parts[{index}].{name.ValueName}", name.Color)))
            .Concat((file.Mood?.GetColorNames() ?? []).Select(name => ($"mood.{name.ValueName}", name.Color)))
            .Concat((file.Sky?.GetColorNames() ?? []).Select(name => ($"sky.{name.ValueName}", name.Color)));

        foreach ((string path, string? color) in names)
        {
            if (color is not null)
            {
                yield return (path, color);
            }
        }
    }

    private void CheckOwnCurves()
    {
        foreach ((string name, IReadOnlyList<CurvePoint> points) in file.Curves ?? new Dictionary<string, IReadOnlyList<CurvePoint>>())
        {
            string path = $"curves.{name}";

            if (LibraryValues.UsualCurves.ContainsKey(name))
            {
                AddProblem(path, $"\"{name}\" is one of the usual curves, which look the same in every effect. Choose another name.");
            }

            if (points.Count < 2)
            {
                AddProblem(path, $"The curve \"{name}\" needs at least two points.");
            }
            else if (points.Zip(points.Skip(1)).Any(pair => pair.Second.At <= pair.First.At))
            {
                AddProblem(path, $"The points of the curve \"{name}\" are not in order. Each 'at' must be larger than the one before.");
            }
        }
    }

    private void CheckCurveNames()
    {
        for (int index = 0; index < Parts.Count; index++)
        {
            foreach ((string valueName, Amount? amount) in Parts[index].GetCurvedAmounts())
            {
                CheckCurveName($"parts[{index}].{valueName}", amount);
            }
        }

        foreach ((string style, IReadOnlyDictionary<string, Amount> values) in GetStyles())
        {
            foreach ((string place, Amount amount) in values)
            {
                CheckCurveName($"styles.{style}", amount, place);
            }
        }
    }

    private void CheckCurveName(string path, Amount? amount, string? place = null)
    {
        if (amount?.Curve is string curve && FindCurve(curve) is null)
        {
            string description = place is null ? path : $"{path}.{place}";
            AddUnknownName(path, curve, "There is no such curve.", [.. LibraryValues.UsualCurves.Keys, .. file.Curves?.Keys ?? []], description);
        }
    }

    private EffectCurve? FindCurve(string name)
    {
        IReadOnlyList<CurvePoint>? points = file.Curves?.GetValueOrDefault(name) ?? LibraryValues.UsualCurves.GetValueOrDefault(name);
        return points is null ? null : new EffectCurve(points);
    }

    private void CheckParts()
    {
        HashSet<string> ids = [];

        for (int index = 0; index < Parts.Count; index++)
        {
            string path = $"parts[{index}]";

            if (!ids.Add(Parts[index].Id) || EffectText.SingleGroups.Contains(Parts[index].Id))
            {
                AddProblem($"{path}.id", $"'{path}.id' is \"{Parts[index].Id}\", which something else is called already. Choose another id.");
            }

            CheckWaiting(Parts[index], path);
            CheckOwnValues(Parts[index], path);
        }

        CheckLastWords();
        CheckCircles();
    }

    private void CheckWaiting(EffectPart part, string path)
    {
        if (part.StartWith is not null && part.StartAfter is not null)
        {
            AddProblem($"{path}.startAfter", $"'{path}' has both 'startWith' and 'startAfter'. Remove one of them.");
        }

        foreach ((string name, string? id) in new[] { ("startWith", part.StartWith), ("startAfter", part.StartAfter) })
        {
            if (id is not null && Parts.All(other => other.Id != id))
            {
                AddUnknownName($"{path}.{name}", id, "There is no part with this id.", Parts.Select(other => other.Id).Where(other => other != part.Id));
            }
        }
    }

    /// <summary>What begins when the game ends the effect must end by itself, because nobody ends it a second time.</summary>
    private void CheckLastWords()
    {
        for (int index = 0; index < Parts.Count; index++)
        {
            EffectPart? awaited = Parts.FirstOrDefault(other => other.Id == Parts[index].StartAfter);

            if (awaited is not null && float.IsInfinity(EffectTimes.GetLength(awaited)) && float.IsInfinity(EffectTimes.GetLength(Parts[index])))
            {
                AddProblem(
                    $"parts[{index}].startAfter",
                    $"The part \"{Parts[index].Id}\" begins when the game ends the effect, but would then never end. Give it 'seconds'.");
            }
        }
    }

    private void CheckOwnValues(EffectPart part, string path)
    {
        switch (part)
        {
            case ParticlesPart particles when particles.Count is null == particles.PerSecond is null:
                AddProblem(path, $"'{path}' needs either 'count' for a certain number, or 'perSecond' for a stream, and not both.");
                break;

            case FeelPart { Shake: null, Flash: null }:
                AddProblem(path, $"'{path}' has neither 'shake' nor 'flash', so nobody feels it. Add one of them.");
                break;

            case FeelPart { Flash: null, Color: not null }:
                AddProblem($"{path}.color", $"'{path}.color' is only for a flash, and there is none. Remove it, or add 'flash'.");
                break;

            case LampPart { Flicker: null, ChangesPerSecond: not null }:
                AddProblem($"{path}.changesPerSecond", $"'{path}.changesPerSecond' is only for a light that flickers. Remove it, or add 'flicker'.");
                break;

            case LampPart { ConeDegrees: null } lamp when FindValueOfCone(lamp) is string name:
                AddProblem($"{path}.{name}", $"'{path}.{name}' is only for a cone of light. Remove it, or add 'coneDegrees'.");
                break;

            case BendPart { Form: not BendForm.Ring, RingWidth: not null }:
                AddProblem($"{path}.ringWidth", $"'{path}.ringWidth' is only for a ring. Remove it, or change 'form'.");
                break;

            case BendPart { Form: not BendForm.Heat, WaveLength: not null }:
                AddProblem($"{path}.waveLength", $"'{path}.waveLength' is only for heat. Remove it, or change 'form'.");
                break;
        }
    }

    /// <summary>Gives the name of a value that only a cone needs, or null when the lamp has none.</summary>
    private static string? FindValueOfCone(LampPart lamp)
    {
        return lamp switch
        {
            { ConeSoftness: not null } => "coneSoftness",
            { RaisedDegrees: not null } => "raisedDegrees",
            { AimDegrees: not null } => "aimDegrees",
            _ => null,
        };
    }

    private void CheckCircles()
    {
        // Unknown ids are reported already, and would look like circles.
        if (problems.Count > 0)
        {
            return;
        }

        IReadOnlyList<int> sorted = EffectTimes.Sort(Parts);

        if (Enumerable.Range(0, Parts.Count).FirstOrDefault(index => !sorted.Contains(index), -1) is int first and >= 0)
        {
            string name = Parts[first].StartWith is null ? "startAfter" : "startWith";
            AddProblem(
                $"parts[{first}].{name}",
                $"The part \"{Parts[first].Id}\" waits for itself, directly or through other parts, so it would never start. Let one of them "
                    + "start by itself.");
        }
    }

    private void CheckControls()
    {
        if (file.Controls is not IReadOnlyList<EffectControl> controls)
        {
            return;
        }

        if (controls.Count > MostControls)
        {
            AddProblem("controls", $"'controls' has {controls.Count} controls. It can have {MostControls}, so that they are seen at once.");
        }

        for (int index = 0; index < controls.Count; index++)
        {
            CheckControl(controls[index], $"controls[{index}]");
        }
    }

    private void CheckControl(EffectControl control, string path)
    {
        if (control.Value > (control.Most ?? 2f))
        {
            AddProblem($"{path}.value", $"'{path}.value' is higher than the control goes. Lower it, or raise 'most'.");
        }

        if (control.Changes.Count == 0)
        {
            AddProblem(path, $"The control \"{control.Name}\" changes nothing. Write into 'changes' what it changes, such as \"smoke.count\".");
        }

        for (int index = 0; index < control.Changes.Count; index++)
        {
            string place = control.Changes[index];
            string changePath = $"{path}.changes[{index}]";

            if (EffectText.FindPlace(json, place) is not EffectPlace found)
            {
                AddUnknownName(changePath, place, "There is no such value.", FindPlaceNames());
            }
            else if (!found.CanBeMultiplied)
            {
                AddProblem(
                    changePath,
                    $"'{changePath}' is \"{place}\", but the file does not have that value, or it is 0 or no number. The control would change "
                        + "nothing.");
            }
        }
    }

    /// <summary>Lists what a control could change, to find the one that was meant.</summary>
    private IEnumerable<string> FindPlaceNames()
    {
        IEnumerable<(string Id, JsonObject Group)> groups = (json["parts"] as JsonArray ?? [])
            .Select(part => (part!["id"]!.GetValue<string>(), part.AsObject()))
            .Concat(EffectText.SingleGroups.Where(name => json[name] is not null).Select(name => (name, json[name]!.AsObject())));
        return groups.SelectMany(group => group.Group.Select(value => $"{group.Id}.{value.Key}"));
    }

    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, Amount>> GetStyles()
    {
        return file.Styles ?? new Dictionary<string, IReadOnlyDictionary<string, Amount>>();
    }

    private void CheckStyles()
    {
        string[] names = [.. Enum.GetNames<ArtStyleName>().Select(JsonNamingPolicy.CamelCase.ConvertName)];

        foreach ((string style, IReadOnlyDictionary<string, Amount> values) in GetStyles())
        {
            string path = $"styles.{style}";

            if (!names.Contains(style))
            {
                AddUnknownName(path, style, "There is no such art style.", names);
                continue;
            }

            ArtStyleName name = Enum.Parse<ArtStyleName>(style, ignoreCase: true);

            if (name == file.Style)
            {
                AddProblem(path, $"The effect was made for the style \"{style}\", so its values belong into the parts. Move them there.");
            }

            foreach (string place in values.Keys.Where(place => EffectText.FindPlace(json, place) is null))
            {
                AddUnknownName(path, place, "There is no such value.", FindPlaceNames(), path);
            }

            CheckInStyle(name, path);
        }
    }

    /// <summary>The values for a style must fit where they go, which only shows when they are there.</summary>
    private void CheckInStyle(ArtStyleName name, string path)
    {
        byte[] adjusted = JsonSerializer.SerializeToUtf8Bytes(EffectText.AdjustJson(contents, name), EffectsJson.Default.JsonObject);

        if (DataFileChecker.Check(adjusted, displayName, EffectFile.Format.Shape, otherFiles: null).FirstOrDefault() is DataProblem problem)
        {
            AddProblem(path, $"The values of '{path}' do not fit. {problem.Message}");
        }
    }

    private void CheckFlashes()
    {
        // The strongest a control can be does not add flashes, so only the file as it is counts.
        int flashes = EffectTimes.CountMostFlashes(EffectText.Adjust(contents, file.Style), FindCurve);

        if (flashes > MostFlashesPerSecond)
        {
            AddProblem(
                "parts",
                $"The effect flashes {flashes} times in one second. More than {MostFlashesPerSecond} can make people ill, so let some of them "
                    + "start later or at the same moment. Lamps that are bright for a moment count too.");
        }
    }

    private void AddUnknownName(string path, string name, string problem, IEnumerable<string> names, string? description = null)
    {
        string advice = CloseName.Find(name, names) is string closeName
            ? $"Did you mean \"{closeName}\"?"
            : $"These exist: {string.Join(", ", names.Order(StringComparer.Ordinal))}.";
        AddProblem(path, $"'{description ?? path}' is \"{name}\". {problem} {advice}");
    }

    private void AddProblem(string path, string message)
    {
        problems.Add(new DataProblem(displayName, ValueFinder.FindLine(contents, path), message));
    }
}
