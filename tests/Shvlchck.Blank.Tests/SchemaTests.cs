// 270101_code
// 270101_documentation
using System.Reflection;
using Shvlchck.Core;
using Shvlchck.Games.Blank;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Blank.Tests;

public sealed class SchemaTests
{
    /// <summary>
    /// When a record for a data file changes, this fails and says how to save its schema again. It finds every record with a <c>Format</c> by
    /// itself, so a new one needs no line here.
    /// </summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        (string CurrentSchema, string SavedPath)[] schemas = [.. typeof(BlankGame).Assembly.GetTypes()
            .Select(type => type.GetProperty("Format", BindingFlags.Public | BindingFlags.Static)?.GetValue(null))
            .OfType<object>()
            .Where(format => format.GetType().IsGenericType && format.GetType().GetGenericTypeDefinition() == typeof(DataFormat<>))
            .Select(format => (dynamic)format)
            .Select(format => ((string)format.CreateSchema(), $"games/Blank/src/schemas/{(string)format.SchemaFileName}"))];

        Assert.NotEmpty(schemas);
        SavedSchema.AssertAreCurrent(schemas);
    }
}
