// 270101_code
// 270101_documentation
using System.Globalization;

namespace Shvlchck.Core.Data;

/// <summary>What one value in a data file must look like. Made from a C# type or from a JSON schema.</summary>
internal abstract record DataShape
{
    /// <summary>Gets what is allowed, in words that fit after "It must be".</summary>
    public abstract string Expected { get; }
}

/// <summary>Text, which can have a pattern or name another data file.</summary>
/// <param name="Pattern">A regular expression that the text must match.</param>
/// <param name="PatternMeaning">What the pattern allows, in words that fit after "It must be".</param>
/// <param name="FileExtension">The kind of data file that the text names.</param>
/// <param name="EditorHint">The "format" keyword of JSON schemas, which only helps code editors.</param>
internal sealed record TextShape(
    string? Pattern = null, string? PatternMeaning = null, string? FileExtension = null, string? EditorHint = null) : DataShape
{
    private const string PngExtension = ".png";
    private const string JpgExtension = ".jpg";

    /// <summary>A color. The hint makes some code editors show it, with a way to pick another one.</summary>
    public static TextShape Color { get; } =
        new(DataColorConverter.Pattern, DataColorConverter.PatternMeaning, EditorHint: "color-hex");

    /// <summary>Gets another kind of data file that the text can name instead, or null.</summary>
    public string? OtherFileExtension { get; init; }

    /// <summary>Gets whether a voice says the text aloud.</summary>
    public bool IsSpoken { get; init; }

    /// <summary>Gets whether the text is the name of a voice.</summary>
    public bool IsVoiceName { get; init; }

    /// <summary>Gets all kinds of files that the text can name. A place for a PNG picture takes a JPG picture too.</summary>
    public IReadOnlyList<string> FileExtensions
    {
        get
        {
            string?[] extensions = [FileExtension, FileExtension == PngExtension ? JpgExtension : null, OtherFileExtension];
            return [.. extensions.OfType<string>()];
        }
    }

    public override string Expected => (PatternMeaning, FileExtension) switch
    {
        (string meaning, _) => meaning,
        (_, string extension) =>
            $"the name of a {string.Join(" or ", FileExtensions)} file in the data folder, such as folder/name{extension}",
        _ => "text in double quotes",
    };

    /// <summary>Whether a text ends as one of the files that it can name.</summary>
    public bool NamesFile(string text)
    {
        return FileExtensions.Any(extension => text.EndsWith(extension, StringComparison.Ordinal));
    }
}

/// <summary>One name from a fixed list.</summary>
internal sealed record ChoiceShape(IReadOnlyList<string> Names) : DataShape
{
    /// <summary>More names than this would make an error message too long to read.</summary>
    private const int MostListedNames = 20;

    public override string Expected => Names.Count <= MostListedNames
        ? $"one of these names: {string.Join(", ", Names.Select(name => $"\"{name}\""))}"
        : $"one of the {Names.Count} names that the file's schema lists, such as \"{Names[0]}\"";
}

/// <summary>A number, with its limits.</summary>
internal sealed record NumberShape(bool IsWhole, double? Minimum = null, double? Maximum = null) : DataShape
{
    public double SmallestAllowed => Minimum ?? (IsWhole ? int.MinValue : float.MinValue);

    public double LargestAllowed => Maximum ?? (IsWhole ? int.MaxValue : float.MaxValue);

    public override string Expected => (IsWhole ? "a whole number" : "a number") + DescribeLimits();

    private string DescribeLimits()
    {
        return (Minimum, Maximum) switch
        {
            (double smallest, double largest) => $" from {Format(smallest)} to {Format(largest)}",
            (double smallest, null) => $", {Format(smallest)} or more",
            (null, double largest) => $", {Format(largest)} or less",
            _ => "",
        };
    }

    private static string Format(double number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>An <see cref="Amount"/>: a number, a range, or a curve if the value can change over time.</summary>
/// <param name="Number">What each number must be.</param>
/// <param name="CanUseCurve">Whether the name of a curve is allowed.</param>
internal sealed record AmountShape(NumberShape Number, bool CanUseCurve) : DataShape
{
    public override string Expected => CanUseCurve
        ? $"{Number.Expected}, a range such as [1, 2], or a curve such as \"fade\" or [\"fade\", 2]"
        : $"{Number.Expected}, or a range such as [1, 2]";
}

/// <summary>True or false.</summary>
internal sealed record SwitchShape : DataShape
{
    public override string Expected => "true or false";
}

/// <summary>Any number of values of the same kind.</summary>
internal sealed record ListShape(DataShape Item) : DataShape
{
    public override string Expected => "a list in [ ]";
}

/// <summary>Any number of values of the same kind, each with a name that the file chooses.</summary>
internal sealed record NamedValuesShape(DataShape Value) : DataShape
{
    public override string Expected => "a group of named values in { }";
}

/// <summary>A group of values with fixed names.</summary>
internal sealed record GroupShape(IReadOnlyList<DataProperty> Properties) : DataShape
{
    public override string Expected => "a group of values in { }";
}

/// <summary>A group of values that can be of several kinds. One of its values names the kind, which decides about the others.</summary>
/// <param name="KindName">The name of the value that names the kind.</param>
/// <param name="Kinds">What the group must look like for each kind. The value that names the kind is one of its properties.</param>
internal sealed record KindsShape(string KindName, IReadOnlyDictionary<string, GroupShape> Kinds) : DataShape
{
    public override string Expected => "a group of values in { }";

    /// <summary>Gets what the value that names the kind must be.</summary>
    public ChoiceShape Choice { get; } = new([.. Kinds.Keys]);

    /// <summary>Describes one kind, whose group gets the value that names it.</summary>
    public static GroupShape CreateKind(string kindName, string kind, GroupShape values)
    {
        DataProperty property = new(kindName, "The kind. It decides which other values there are.", new ChoiceShape([kind]), IsRequired: true);
        return new GroupShape([property, .. values.Properties]);
    }
}

/// <summary>One value in a <see cref="GroupShape"/>.</summary>
internal sealed record DataProperty(string Name, string Description, DataShape Shape, bool IsRequired)
{
    /// <summary>Whether the file can say null instead of leaving the value out. Only other programs do that.</summary>
    public bool CanBeNull { get; init; }
}

/// <summary>What a whole data file must look like.</summary>
/// <param name="Name">The name of the format, such as "game".</param>
/// <param name="Version">The newest formatVersion, and the only one that is accepted unless <see cref="OldestVersion"/> says something else.</param>
/// <param name="Description">What the file is for.</param>
/// <param name="Contents">The values, without the formatVersion and $schema that every file has.</param>
internal sealed record DataFileShape(string Name, int Version, string Description, GroupShape Contents)
{
    public const string VersionProperty = "formatVersion";
    public const string SchemaProperty = "$schema";
    public const string SchemaFileExtension = ".schema.json";

    /// <summary>Gets which program makes the files.</summary>
    public DataFileOrigin Origin { get; init; } = DataFileOrigin.Engine;

    /// <summary>Gets the oldest formatVersion that is still accepted.</summary>
    public int OldestVersion { get; init; } = Version;

    /// <summary>Gets the versions that are accepted, for messages.</summary>
    public string AcceptedVersions => OldestVersion == Version ? $"{Version}" : $"from {OldestVersion} to {Version}";

    public string SchemaFileName => Name + SchemaFileExtension;
}
