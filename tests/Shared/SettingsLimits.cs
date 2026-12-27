// 261227_code
// 261227_documentation
using System.Reflection;
using System.Runtime.CompilerServices;
using Shvlchck.Core;

namespace Shvlchck.Tests.Shared;

/// <summary>
/// The limits of settings are written down twice: for the schema of a file, and for settings that are made in code. This checks that
/// both are the same.
/// </summary>
internal static class SettingsLimits
{
    /// <summary>Changes one number after the other to its limits, and to numbers just outside of them.</summary>
    /// <param name="good">Settings without a mistake.</param>
    /// <param name="throwIfWrong">Checks settings, and throws an <see cref="ArgumentException"/> when one is wrong.</param>
    public static void AssertSameAsInAFile<TSettings>(TSettings good, Action<TSettings> throwIfWrong)
        where TSettings : class
    {
        throwIfWrong(good);
        int numbers = 0;

        foreach (PropertyInfo property in typeof(TSettings).GetProperties().Where(IsNumber))
        {
            DataValueAttribute limits = property.GetCustomAttribute<DataValueAttribute>()!;
            bool isWhole = property.PropertyType == typeof(int);

            foreach ((double limit, int side) in (ReadOnlySpan<(double, int)>)[(limits.Minimum, -1), (limits.Maximum, 1)])
            {
                double outside = limit + (side * (isWhole ? 1 : Math.Max(Math.Abs(limit) * 0.001, 0.0001)));
                throwIfWrong(Change(good, property, limit));
                Assert.Contains(
                    property.Name,
                    Assert.Throws<ArgumentException>(() => throwIfWrong(Change(good, property, outside))).Message,
                    StringComparison.Ordinal);
                numbers++;
            }
        }

        Assert.NotEqual(0, numbers);
    }

    private static bool IsNumber(PropertyInfo property)
    {
        return property.PropertyType == typeof(float) || property.PropertyType == typeof(int);
    }

    private static TSettings Change<TSettings>(TSettings good, PropertyInfo changed, double value)
        where TSettings : class
    {
        TSettings copy = (TSettings)RuntimeHelpers.GetUninitializedObject(typeof(TSettings));

        foreach (PropertyInfo property in typeof(TSettings).GetProperties())
        {
            property.SetValue(copy, property == changed ? Convert.ChangeType(value, property.PropertyType) : property.GetValue(good));
        }

        return copy;
    }
}
