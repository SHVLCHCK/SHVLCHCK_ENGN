// 261230_code
// 261230_documentation
using System.Reflection;
using SHVLCHCK.Soundtrack.Core;

namespace Shvlchck.ComposingReferences;

/// <summary>Does what the editor's buttons do, without its window. The editor keeps this class for itself, so it is found by its name.</summary>
internal sealed class EditorActions
{
    private const string TypeName = "SHVLCHCK.Soundtrack.Editor.EditorModel, SHVLCHCK.Soundtrack.Editor";

    private static readonly Type ModelType = Type.GetType(TypeName, throwOnError: true)!;

    /// <summary>The model only uses these folders when something is saved, which does not happen here.</summary>
    private readonly object model = Activator.CreateInstance(ModelType, Path.GetTempPath(), Path.GetTempPath(), null)!;

    public Project Project => (Project)ModelType.GetProperty(nameof(Project))!.GetValue(model)!;

    /// <param name="action">The name of the method.</param>
    /// <param name="arguments">Its arguments, with exactly the types that the method has.</param>
    public void Do(string action, params object[] arguments)
    {
        MethodInfo method = ModelType.GetMethod(action, [.. arguments.Select(argument => argument.GetType())])
            ?? throw new InvalidOperationException($"The editor has no action '{action}' with these arguments.");
        method.Invoke(model, arguments);
    }
}
