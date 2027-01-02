// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text.RegularExpressions;

namespace Shvlchck.Cli.New;

/// <summary>The two lines with dates that a C# file begins with.</summary>
internal static partial class CodeDates
{
    /// <summary>Writes today's local date in both of them. A copy is a new file, so it is as old as its game.</summary>
    public static string DateToday(string code)
    {
        string today = DateTime.Now.ToString("yyMMdd", CultureInfo.InvariantCulture);
        return DateLines().Replace(code, $"// {today}_code${{newline}}// {today}_documentation");
    }

    /// <summary>Takes them away, to compare two files that were made on different days.</summary>
    public static string Remove(string code)
    {
        return DateLines().Replace(code, "");
    }

    [GeneratedRegex(@"\A// \d{6}_code(?<newline>\r?\n)// \d{6}_documentation")]
    private static partial Regex DateLines();
}
