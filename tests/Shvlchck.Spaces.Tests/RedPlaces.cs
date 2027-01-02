// 270101_code
// 270101_documentation
using System.Collections.Concurrent;
using System.Reflection;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Tests.Shared;
using Xunit.v3;

[assembly: Shvlchck.Spaces.Tests.RememberResult]
[assembly: AssemblyFixture(typeof(Shvlchck.Spaces.Tests.RedPlaces))]

namespace Shvlchck.Spaces.Tests;

/// <summary>
/// Remembers which spaces each test uses, and writes those of the tests that fail into the file from which the map gets its red places. No
/// test has to do anything for it: starting a space with <see cref="SpaceGames"/> or getting its name as an argument is enough.
/// </summary>
public sealed class RedPlaces : IDisposable
{
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, bool>> SpacesByTest = new();
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, bool>> FailedSpaces = new();
    private static readonly ConcurrentDictionary<string, bool> Results = new();

    /// <summary>Says that the test that runs now uses a space.</summary>
    internal static void Use(string space)
    {
        if (TestContext.Current.Test?.UniqueID is string test)
        {
            SpacesByTest.GetOrAdd(test, _ => new()).TryAdd(space, true);
        }
    }

    /// <summary>
    /// Remembers a result. A test with several rows of data fails when one of them does, and only the spaces of the rows that fail are red.
    /// </summary>
    internal static void Remember(IXunitTest test, bool hasFailed)
    {
        foreach (string space in test.TestMethodArguments.OfType<string>().Where(argument => SpaceList.Find(argument) is not null))
        {
            Use(space);
        }

        string name = FindName(test.TestMethod);
        Results.AddOrUpdate(name, hasFailed, (_, before) => before || hasFailed);

        if (hasFailed && SpacesByTest.TryGetValue(test.UniqueID, out ConcurrentDictionary<string, bool>? spaces))
        {
            ConcurrentDictionary<string, bool> failed = FailedSpaces.GetOrAdd(name, _ => new());

            foreach (string space in spaces.Keys)
            {
                failed.TryAdd(space, true);
            }
        }
    }

    /// <summary>Puts the new results in place of the old ones of the same tests. Tests that did not run keep theirs.</summary>
    /// <param name="before">The spaces of the tests that failed before.</param>
    /// <param name="results">Whether each test that ran now has failed.</param>
    /// <param name="findSpaces">Gives the spaces of a test that failed now.</param>
    /// <param name="isThere">Whether a test still exists. Nothing would ever clear the red place of one that is gone.</param>
    internal static Dictionary<string, string[]> Combine(
        IReadOnlyDictionary<string, string[]> before,
        IReadOnlyDictionary<string, bool> results,
        Func<string, string[]> findSpaces,
        Func<string, bool> isThere)
    {
        Dictionary<string, string[]> combined = before.Where(test => !results.ContainsKey(test.Key) && isThere(test.Key)).ToDictionary();

        foreach (string test in results.Where(result => result.Value).Select(result => result.Key))
        {
            if (findSpaces(test) is { Length: > 0 } spaces)
            {
                combined[test] = spaces;
            }
        }

        return combined;
    }

    /// <summary>All tests are done.</summary>
    public void Dispose()
    {
        string path = Path.Combine(SavedSchema.FindRepository(), FailingTests.FileName);
        HashSet<string> all = [.. typeof(RedPlaces).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods().Select(method => $"{type.FullName}.{method.Name}"))];
        FailingTests.Write(path, Combine(
            FailingTests.Read(path),
            Results,
            test => FailedSpaces.TryGetValue(test, out ConcurrentDictionary<string, bool>? spaces) ? [.. spaces.Keys.Order()] : [],
            all.Contains));
    }

    private static string FindName(Xunit.Sdk.ITestMethod method)
    {
        return $"{method.TestClass.TestClassName}.{method.MethodName}";
    }
}

/// <summary>Tells <see cref="RedPlaces"/> how each test of this project ended.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
internal sealed class RememberResultAttribute : BeforeAfterTestAttribute
{
    public override void After(MethodInfo methodUnderTest, IXunitTest test)
    {
        RedPlaces.Remember(test, TestContext.Current.TestState?.Result == TestResult.Failed);
    }
}
