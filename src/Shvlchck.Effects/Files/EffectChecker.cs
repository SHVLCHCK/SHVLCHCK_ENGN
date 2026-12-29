// 261229_code
// 261229_documentation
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

    /// <summary>All controls must be seen at once.</summary>
    public const int MostControls = 4;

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
        checker.CheckSky();
        checker.CheckWater();
        checker.CheckMaterial();
        checker.CheckWind();
        checker.CheckGrass();
        checker.CheckWeather();
        checker.CheckOnlyFlat("slime", "Slime", "In a world with depth, use a 'material' that shines and lets light through.");
        checker.CheckOnlyFlat("jelly", "Jelly", "It bends a picture, and a world with depth has none.");
        checker.CheckMarks();
        checker.CheckSound();
        checker.CheckSurroundings();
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

        // The sand of a storm flies in its own wind, and so does rain. Lightning is made of parts.
        bool canBeTogether = families is ["parts", "wind"] or ["parts", "weather"] or ["wind", "weather"] or ["parts", "wind", "weather"];

        if (families.Length != 1 && !canBeTogether && !file.IsOnlyHeard)
        {
            string found = families.Length == 0
                ? "The file does not say what the effect does"
                : $"The file has {string.Join(" and ", families.Select(name => $"'{name}'"))}";
            AddProblem("name", $"{found}. It needs exactly one of 'parts', {string.Join(", ", EffectText.SingleGroups.Select(name => $"'{name}'"))}. Only 'wind' and 'weather' can be together, and with 'parts'. A file that is only heard has a 'sound', a 'room' or a 'filter' instead.");
        }

        if (file.Parts is { Count: 0 or > MostParts })
        {
            AddProblem("parts", $"'parts' has {file.Parts.Count} parts. It must have 1 to {MostParts}.");
        }

        if (file.Parts is { Count: > 0 } parts && parts.All(EffectTimes.IsOff))
        {
            AddProblem("parts", "All parts are switched off, so the effect does nothing. Remove 'isOff' from one of them.");
        }

        if (file.Views.Count == 0)
        {
            AddProblem("views", "'views' is empty. Write \"2d\", \"3d\" or both.");
        }

        if (file.IsOnlyHeard)
        {
            CheckMultipliersOfSound(file.Sound);
        }
        else if (file.Parts is null && file.Water is null && file.Material is null && file.Slime is null && file.Jelly is null)
        {
            CheckUnusedMultiplier("size", file.Size);

            if (file.Sky is not { Moves: true })
            {
                CheckUnusedMultiplier("speed", file.Speed);
            }
        }

        if (file.Jelly is not null)
        {
            CheckUnusedMultiplier("size", file.Size);
        }

        if (file.Sky is { HasAir: false } || file.Change is not null || file.Grass is not null || file.Slime is not null || file is { Wind: not null, Parts: null } or { Weather: not null, Parts: null })
        {
            CheckUnusedMultiplier("strength", file.Strength);
        }

        CheckFormOfPicture("screen");
        CheckFormOfPicture("change");
    }

    /// <summary>Finds values of a look of the picture or of a change that only another form has.</summary>
    private void CheckFormOfPicture(string family)
    {
        if (json[family] is not JsonObject values)
        {
            return;
        }

        string form = values["form"]!.GetValue<string>();

        foreach (string value in values.Select(value => value.Key))
        {
            IReadOnlyList<string> forms = PictureForms.FindForms(family, value);

            if (forms.Count > 0 && !forms.Contains(form))
            {
                string others = string.Join(", ", forms.Select(other => $"\"{other}\""));
                AddProblem($"{family}.{value}", $"'{family}.{value}' changes nothing for \"{form}\", but only for {others}. Remove it, or change 'form'.");
            }
        }
    }

    /// <summary>Finds what a sky without a time is missing, and values that change nothing because another one is missing.</summary>
    private void CheckSky()
    {
        if (file.Sky is not SkyValues sky)
        {
            return;
        }

        JsonNode values = json["sky"]!;
        bool hasHour = sky.Hour is not null;

        if (hasHour)
        {
            string[] ofColors = ["top", "horizon", "below", "horizonDegrees", "sun", "shade", "cloudColor", "cloudShade"];

            foreach (string name in ofColors.Where(name => values[name] is not null))
            {
                AddProblem($"sky.{name}", $"'sky.{name}' changes nothing with 'hour', because the time says it. Remove it, or remove 'hour'.");
            }
        }
        else
        {
            string[] needed = ["top", "horizon", "below", "horizonDegrees", "sun", "sunStrength", "sunDegrees", "shade", "shadeStrength"];

            foreach (string name in needed.Where(name => values[name] is null))
            {
                AddProblem("sky", $"'sky' has no '{name}'. Add it, or write 'hour', so that the time of the day says what the sky and the light look like.");
            }
        }

        CheckNeeds(["daySeconds", "moonStrength", "moonWidth", "moonPhase"], hasHour, "'hour'");
        CheckNeeds(["sunGlow", "rainbow"], sky.HasSun, "a sun to see, so 'sunWidth' or 'hour'");
        CheckNeeds(["starAmount", "starTwinkle", "milkyWay"], hasHour || sky.Stars is not null, "'stars'");
        CheckNeeds(["cloudSize", "cloudSoftness", "cloudThickness", "cloudSpeed", "cloudDegrees"], sky.Clouds is not null, "'clouds'");
        CheckNeeds(["cloudColor", "cloudShade"], hasHour || sky.Clouds is not null, "'clouds'");
        CheckNeeds(["northernLow", "northernHigh"], sky.NorthernLights is not null, "'northernLights'");
        CheckNeeds(["fogTop", "fogHeight", "fogHalf", "fogLumps", "fogSpeed", "fogColor"], sky.GroundFog is not null, "'groundFog'");
        CheckNeeds(["beamReach", "beamDust"], sky.Sunbeams is not null, "'sunbeams'");

        void CheckNeeds(string[] names, bool isUsed, string needed)
        {
            foreach (string name in names.Where(name => !isUsed && values[name] is not null))
            {
                AddProblem($"sky.{name}", $"'sky.{name}' changes nothing without {needed}. Remove it, or add that.");
            }
        }
    }

    /// <summary>Finds waves that cannot be, and values that change nothing in this kind of water.</summary>
    private void CheckWater()
    {
        if (file.Water is not WaterValues water)
        {
            return;
        }

        bool hasWaves = water.WaveHeight is not null;
        bool flows = water.FlowSpeed is not null;
        bool hasDepth = file.Views.Contains(EffectWorld.Space);
        CheckViewValues("water", WaterValues.OnlyFlat, WaterValues.OnlyWithDepth);

        if (hasDepth && hasWaves && flows)
        {
            AddProblem("water.flowSpeed", "'water' has both 'waveHeight' and 'flowSpeed', but a sea does not flow. Remove one of them.");
        }

        if (hasWaves && water.WaveLength is null)
        {
            AddProblem("water.waveHeight", "'water.waveHeight' needs 'waveLength', which says how far it is from one wave to the next.");
        }

        if (water is { WaveHeight: float height, WaveLength: float length } && height > length * WaterValues.HighestWaveForLength)
        {
            AddProblem("water.waveHeight", FormattableString.Invariant(
                $"'water.waveHeight' is {height}, but waves with a length of {length} break when they are higher than a seventh of that. Write at most {MathF.Floor(length * WaterValues.HighestWaveForLength * 100f) / 100f:0.##}, or make 'waveLength' longer."));
        }

        string[] needWaves = hasWaves ? [] : ["waveLength", "waveSteepness", "waveDegrees", "waveSpread", "crestColor"];
        string[] needFoam = hasWaves || flows || !hasDepth ? [] : ["foam", "foamColor"];

        foreach (string name in needWaves.Where(name => json["water"]![name] is not null))
        {
            AddProblem($"water.{name}", $"'water.{name}' changes nothing without waves. Remove it, or add 'waveHeight'.");
        }

        foreach (string name in needFoam.Where(name => json["water"]![name] is not null))
        {
            AddProblem($"water.{name}", $"'water.{name}' changes nothing in still water. Remove it, or add 'waveHeight' for a sea or 'flowSpeed' for a river.");
        }
    }

    /// <summary>Finds values of a material that change nothing, because another one is missing.</summary>
    private void CheckMaterial()
    {
        if (file.Material is not MaterialValues material)
        {
            return;
        }

        CheckHasDepth("A material");
        bool hasPattern = material.Pattern is not null;
        bool isLava = material.Pattern == SurfacePattern.Lava;
        CheckNeededColor("patternColor", material.PatternColor, "pattern", hasPattern);
        CheckNeededColor("glowColor", material.GlowColor, "glowStrength", material.GlowStrength is not null);
        CheckNeeds("patternStrength", hasPattern, "'pattern'");
        CheckNeeds("patternSize", material.HasPatternSize, "'pattern' or 'bumps'");
        CheckNeeds("flowSpeed", isLava, "the pattern \"lava\"");
        CheckNeeds("thickness", material.Clearness is not null, "'clearness'");
        CheckNeeds("bending", material.Clearness is not null, "'clearness'");

        if (!material.HasPatternSize)
        {
            CheckUnusedMultiplier("size", file.Size);
            CheckUnusedMultiplier("strength", file.Strength);
        }

        if (!isLava)
        {
            CheckUnusedMultiplier("speed", file.Speed);
        }

        void CheckNeededColor(string name, string? color, string user, bool isUsed)
        {
            CheckNeeds(name, isUsed, $"'{user}'");

            if (isUsed && color is null)
            {
                AddProblem($"material.{user}", $"'material.{user}' needs '{name}', which is the name of one of the 'colors'.");
            }
        }

        void CheckNeeds(string name, bool isUsed, string needed)
        {
            CheckValueNeeds("material", name, isUsed, needed);
        }
    }

    private void CheckWind()
    {
        if (file.Wind is not WindValues wind)
        {
            return;
        }

        if (file.Weather is null)
        {
            CheckHasDepth("A wind without 'weather'");
        }

        bool hasHaze = wind.Haze is not null;
        CheckValueNeeds("wind", "hazeColor", hasHaze, "'haze'");
        CheckValueNeeds("wind", "hazeStart", hasHaze, "'haze'");
        CheckValueNeeds("wind", "hazeHalf", hasHaze, "'haze'");

        if (hasHaze && wind.HazeColor is null)
        {
            AddProblem("wind.haze", "'wind.haze' needs 'hazeColor', which is the name of one of the 'colors'.");
        }
    }

    private void CheckGrass()
    {
        if (file.Grass is not GrassValues grass)
        {
            return;
        }

        CheckHasDepth("Grass");
        bool hasDryness = grass.Dryness is not null;
        CheckValueNeeds("grass", "dryColor", hasDryness, "'dryness'");

        if (hasDryness && grass.DryColor is null)
        {
            AddProblem("grass.dryness", "'grass.dryness' needs 'dryColor', which is the name of one of the 'colors'.");
        }
    }

    /// <summary>Finds values that change nothing with what falls, or because another one is missing.</summary>
    private void CheckWeather()
    {
        if (file.Weather is not WeatherValues weather)
        {
            return;
        }

        CheckViewValues("weather", WeatherValues.OnlyFlat, WeatherValues.OnlyWithDepth);
        CheckFog(weather);
        bool isRain = weather.Kind is WeatherKind.Rain or WeatherKind.Fog;
        bool isFlake = weather.Kind is WeatherKind.Snow or WeatherKind.Ash;
        bool hasLightning = weather.Lightning is not null;
        CheckValueNeeds("weather", "sway", isFlake, "the kind \"snow\" or \"ash\"");
        CheckValueNeeds("weather", "glow", weather.Kind == WeatherKind.Ash, "the kind \"ash\"");
        CheckValueNeeds("weather", "cover", !isRain, "the kind \"snow\", \"hail\" or \"ash\"");
        CheckValueNeeds("weather", "coverColor", !isRain, "the kind \"snow\", \"hail\" or \"ash\"");
        CheckValueNeeds("weather", "coverDepth", !isRain, "the kind \"snow\", \"hail\" or \"ash\"");
        bool hasFog = weather.Haze is not null || weather.Kind == WeatherKind.Fog;
        CheckValueNeeds("weather", "fogHeight", hasFog, "'haze' or the kind \"fog\"");
        CheckValueNeeds("weather", "fogSize", hasFog, "'haze' or the kind \"fog\"");

        foreach (string name in new[] { "hazeColor", "hazeStart", "hazeHalf" })
        {
            CheckValueNeeds("weather", name, hasFog, "'haze'");
        }

        foreach (string name in new[] { "lightningColor", "lightningLight", "lightningNear", "lightningFar", "thunder" })
        {
            CheckValueNeeds("weather", name, hasLightning, "'lightning'");
        }

        if (weather is { LightningNear: float near, LightningFar: float far } && far < near)
        {
            AddProblem("weather.lightningFar", "'weather.lightningFar' is less than 'lightningNear'. Write the larger number there.");
        }

        if (file.Wind?.Haze is not null)
        {
            AddProblem("wind.haze", "'wind.haze' and 'weather' are both here, but there is only one haze. Write it as 'weather.haze'.");
        }
    }

    /// <summary>Finds marks without anything in which they could be, and values that change nothing there.</summary>
    /// <summary>Fog lies in the way of nothing that falls, so it has none of the values for drops.</summary>
    private void CheckFog(WeatherValues weather)
    {
        if (weather.Kind != WeatherKind.Fog)
        {
            return;
        }

        if (file.Views.Contains(EffectWorld.Space))
        {
            AddProblem("weather.kind", "The kind \"fog\" is only for a flat view. Write [\"2d\"] into 'views'. A world with depth has fog in 'sky.groundFog'.");
        }

        foreach (string name in new[] { "dropSize", "fallSpeed", "color", "haze" }.Where(name => json["weather"]![name] is not null))
        {
            AddProblem($"weather.{name}", $"'weather.{name}' changes nothing for \"fog\", because nothing falls. Remove it. 'amount' says how much the fog hides, and 'hazeColor' is its color.");
        }
    }

    private void CheckMarks()
    {
        if (file.Marks is null)
        {
            return;
        }

        bool isInSnow = file.Weather is { Kind: not WeatherKind.Rain };
        bool isInGround = file.Material is { Clearness: null or 0f } || isInSnow;
        CheckHasDepth("The ground with marks");

        if (!isInGround && file.Grass is null && file.Sky?.GroundFog is null)
        {
            AddProblem("marks", "'marks' needs something in which one sees them: a 'material' that is no glass, a 'weather' of the kind \"snow\", \"hail\" or \"ash\", 'grass', or a 'sky' with 'groundFog'.");
            return;
        }

        CheckValueNeeds("marks", "depth", isInGround, "a 'material' or a 'weather'");
        CheckValueNeeds("marks", "edge", isInGround, "a 'material' or a 'weather'");
        CheckValueNeeds("marks", "flatness", file.Grass is not null, "'grass'");
    }

    /// <summary>Finds values that this kind of sound does not use.</summary>
    private void CheckSound()
    {
        if (file.Sound is not SoundValues sound)
        {
            return;
        }

        string kind = WriteName(sound.Kind);
        SoundRules rules = SoundRules.Get(sound.Kind);

        foreach (string value in json["sound"]!.AsObject().Select(value => value.Key).Where(value => !rules.Uses(value)))
        {
            string others = string.Join(", ", SoundRules.FindKinds(value).Select(other => $"\"{WriteName(other)}\""));
            AddProblem($"sound.{value}", $"'sound.{value}' changes nothing for \"{kind}\", but only for {others}. Remove it, or change 'kind'.");
        }

        string grounds = string.Join(", ", rules.Grounds.Select(ground => $"\"{WriteName(ground)}\""));

        if (rules.NeedsGround && sound.Ground is null)
        {
            AddProblem("sound", $"'sound' has no 'ground', which says on what one hears a \"{kind}\". Add one of {grounds}.");
        }
        else if (sound.Ground is SoundGround found && rules.Grounds.Count > 0 && !rules.Grounds.Contains(found))
        {
            AddProblem("sound.ground", $"'sound.ground' is \"{WriteName(found)}\", which \"{kind}\" does not have. Write one of {grounds}.");
        }

        if (sound.Notes is { Count: 0 or > SoundRules.MostNotes } notes)
        {
            AddProblem("sound.notes", $"'sound.notes' has {notes.Count} notes. It must have 1 to {SoundRules.MostNotes}.");
        }

        if (sound is { Low: float low, High: float high } && low >= high)
        {
            AddProblem("sound.low", "'sound.low' is not lower than 'sound.high', so nothing is left between them. Lower it, or raise 'high'.");
        }
    }

    /// <summary>
    /// A sound alone uses the multipliers of the whole effect, except one for a time that it does not have. A room and a filter use none.
    /// </summary>
    private void CheckMultipliersOfSound(SoundValues? sound)
    {
        if (sound is null)
        {
            CheckUnusedMultiplier("size", file.Size);
            CheckUnusedMultiplier("strength", file.Strength);
        }

        if (sound is null || !SoundRules.Get(sound.Kind).Uses("seconds"))
        {
            CheckUnusedMultiplier("speed", file.Speed);
        }
    }

    /// <summary>Finds a room, a filter or a movement in a file that cannot use it, and values that do not fit together.</summary>
    private void CheckSurroundings()
    {
        if (!file.IsOnlyHeard)
        {
            foreach (string group in EffectText.SurroundingsGroups.Where(group => json[group] is not null))
            {
                AddProblem(group, $"'{group}' is only for a file that is only heard. Put it into a file of its own.");
            }

            return;
        }

        if (file.Room is not null && (file.Sound is not null || file.Filter is not null))
        {
            AddProblem("room", "'room' has to be alone in its file, because all sounds near the listener echo in it. Put the 'sound' or the 'filter' into another file.");
        }

        if (file.Filter is { Low: float low, High: float high } && low >= high)
        {
            AddProblem("filter.low", "'filter.low' is not lower than 'filter.high', so nothing is left between them. Lower it, or raise 'high'.");
        }

        if (file.Movement is MovementValues movement)
        {
            CheckMovement(movement);
        }
    }

    private void CheckMovement(MovementValues movement)
    {
        bool isStill = movement.Kind == MovementKind.Still;

        if (file.Sound is null)
        {
            AddProblem("movement", "'movement' needs a 'sound' that moves. Add it, or remove 'movement'.");
        }

        if (movement.Speed is null && !isStill)
        {
            AddProblem("movement", $"'movement' has no 'speed', which \"{WriteName(movement.Kind)}\" needs. Add it, or write \"still\".");
        }

        if (movement.Speed is not null && isStill)
        {
            AddProblem("movement.speed", "'movement.speed' changes nothing for \"still\". Remove it, or change 'kind'.");
        }

        if (movement.Reach <= movement.Distance)
        {
            AddProblem("movement.reach", "'movement.reach' is not more than 'distance', so the sound would never be heard. Raise it.");
        }
    }

    private static string WriteName<TName>(TName name)
        where TName : struct, Enum
    {
        return JsonNamingPolicy.CamelCase.ConvertName(name.ToString());
    }

    private void CheckHasDepth(string what)
    {
        if (file.Views.Contains(EffectWorld.Flat))
        {
            AddProblem("views", $"{what} is only for a world with depth. Write [\"3d\"].");
        }
    }

    /// <summary>Finds a value that changes nothing because another one is missing.</summary>
    private void CheckOnlyFlat(string group, string what, string advice)
    {
        if (json[group] is not null && file.Views.Contains(EffectWorld.Space))
        {
            AddProblem("views", $"{what} is only for a flat view. Write [\"2d\"]. {advice}");
        }
    }

    /// <summary>Finds values that change nothing in any of the views of the file.</summary>
    private void CheckViewValues(string group, string[] onlyFlat, string[] onlyWithDepth)
    {
        bool isFlat = file.Views.Contains(EffectWorld.Flat);
        bool hasDepth = file.Views.Contains(EffectWorld.Space);

        foreach (string name in onlyFlat.Where(name => !isFlat && hasDepth && json[group]![name] is not null))
        {
            AddProblem($"{group}.{name}", $"'{group}.{name}' changes something only in a flat view. Remove it, or add \"2d\" to 'views'.");
        }

        foreach (string name in onlyWithDepth.Where(name => isFlat && !hasDepth && json[group]![name] is not null))
        {
            AddProblem($"{group}.{name}", $"'{group}.{name}' changes something only in a world with depth. Remove it, or add \"3d\" to 'views'.");
        }
    }

    private void CheckValueNeeds(string group, string name, bool isUsed, string needed)
    {
        if (!isUsed && json[group]![name] is not null)
        {
            AddProblem($"{group}.{name}", $"'{group}.{name}' changes nothing without {needed}. Remove it, or add that.");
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

        foreach ((string path, string color) in file.FindColorNames())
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

            if (!ids.Add(Parts[index].Id) || EffectText.ForbiddenIds.Contains(Parts[index].Id)
                || (file.Wind is not null && Parts[index].Id == "wind")
                || (file.Weather is not null && Parts[index].Id == "weather")
                || (file.Marks is not null && Parts[index].Id == EffectText.MarksName)
                || (file.Sound is not null && Parts[index].Id == EffectText.SoundName))
            {
                AddProblem($"{path}.id", $"'{path}.id' is \"{Parts[index].Id}\", which something else is called already. Choose another id.");
            }

            CheckWaiting(Parts[index], path);
        }

        if (problems.Count == 0)
        {
            PartChecker.Check(Parts, AddProblem);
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

        if (part is RibbonPart { Behind: string behind } && !Parts.OfType<FlyingPart>().Any(other => other.Id == behind))
        {
            AddUnknownName($"{path}.behind", behind, "No part with this id has things that fly.", Parts.OfType<FlyingPart>().Select(other => other.Id));
        }

        foreach (string target in (part as FlyingPart)?.BurstInto ?? [])
        {
            if (Parts.All(other => other.Id != target))
            {
                AddUnknownName($"{path}.burstInto", target, "There is no part with this id.", Parts.Select(other => other.Id).Where(other => other != part.Id));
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
            string name = Parts[first] is { StartWith: null, StartAfter: null } ? "burstInto" : Parts[first].StartWith is null ? "startAfter" : "startWith";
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
            .Concat(EffectText.AllGroups.Where(name => json[name] is not null).Select(name => (name, json[name]!.AsObject())));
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
