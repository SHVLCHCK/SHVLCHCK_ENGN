// 261230_code
// 261230_documentation
using System.Diagnostics.CodeAnalysis;

namespace Shvlchck.Engine.Intro;

/// <summary>Leaves the player of the intro out of exported games that do not have it.</summary>
internal static class EngineIntroSwitch
{
    /// <summary>build/Shvlchck.Game.targets sets this in every exported game.</summary>
    private const string SwitchName = "Shvlchck.EngineIntro";

    /// <summary>
    /// False in an exported game without the intro. The compiler knows that already, so nothing that only the intro needs is in the program.
    /// </summary>
    [FeatureSwitchDefinition(SwitchName)]
    public static bool IsIncluded => !AppContext.TryGetSwitch(SwitchName, out bool isIncluded) || isIncluded;
}
