// 261228_code
// 261228_documentation
using System.Text.Json.Serialization.Metadata;
using Shvlchck.Core;

namespace Shvlchck.Scenes;

/// <summary>The formats of files with scenes. A game without directions of its own needs only <see cref="Story.Load(GameData, string, StorySettings)"/>.</summary>
public static class SceneFormat
{
    /// <summary>What the name of a fact or an ending looks like, for <see cref="DataValueAttribute.Pattern"/> in files of your own.</summary>
    public const string NamePattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>The words for <see cref="NamePattern"/>, for <see cref="DataValueAttribute.PatternMeaning"/>.</summary>
    public const string NamePatternMeaning = "lowercase letters and digits, with hyphens between words, such as heard-the-first-jar";

    internal const string TextPattern = @"\S";
    internal const string TextPatternMeaning = "text that is not blank";

    /// <summary>Gets the format for scenes with the directions of the engine. Its schema is schemas/scene.schema.json.</summary>
    public static DataFormat<SceneFile<StageDirection>> Usual { get; } = Create(ScenesJson.Default.SceneFile);

    /// <summary>Makes the format for scenes with directions of your own. Save its schema with your game.</summary>
    /// <typeparam name="TDirection">Your directions, which inherit <see cref="StageDirection"/>.</typeparam>
    /// <param name="typeInfo">The code that .NET generates for <c>SceneFile&lt;TDirection&gt;</c>, from a <c>JsonSerializerContext</c> of your game.</param>
    /// <returns>The format.</returns>
    public static DataFormat<SceneFile<TDirection>> Create<TDirection>(JsonTypeInfo<SceneFile<TDirection>> typeInfo)
        where TDirection : StageDirection
    {
        return new DataFormat<SceneFile<TDirection>>("scene", version: 1, "A scene of a story.", typeInfo);
    }
}
