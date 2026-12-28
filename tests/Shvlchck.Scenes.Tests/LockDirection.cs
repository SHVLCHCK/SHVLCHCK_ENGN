// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Scenes.Tests;

/// <summary>A direction that only these tests have: somebody can be locked in, and let out again.</summary>
internal sealed record LockDirection : StageDirection
{
    private const string Mark = "locked";

    [DataValue("Who is locked in.")]
    public string? Lock { get; init; }

    [DataValue("Who is let out.")]
    public string? Unlock { get; init; }

    public static bool IsLocked(Stage stage, string name)
    {
        return stage.HasMark(name, Mark);
    }

    protected internal override IReadOnlyList<StageAction> ListActions()
    {
        return [.. base.ListActions(), new("lock", Lock), new("unlock", Unlock)];
    }

    protected internal override IReadOnlyList<StageAction> ListPeople()
    {
        return [new("lock", Lock), new("unlock", Unlock)];
    }

    protected internal override Stage Change(Stage stage)
    {
        return (Lock, Unlock) switch
        {
            (string name, _) => stage.Mark(name, Mark),
            (_, string name) => stage.Unmark(name, Mark),
            _ => stage,
        };
    }

    protected internal override string? FindMistake(Stage stage)
    {
        return (Lock, Unlock) switch
        {
            (string name, _) when IsLocked(stage, name) => $"'{name}' is locked already.",
            (_, string name) when !IsLocked(stage, name) => $"'{name}' is not locked.",
            _ => null,
        };
    }
}

/// <summary>Tells the program how to read scenes with these directions.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SceneFile<LockDirection>), TypeInfoPropertyName = "SceneFile")]
internal sealed partial class LockJson : JsonSerializerContext;
