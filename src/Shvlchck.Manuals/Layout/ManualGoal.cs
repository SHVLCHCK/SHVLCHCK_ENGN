// 261229_code
// 261229_documentation
namespace Shvlchck.Manuals;

/// <summary>What a link on the screen does.</summary>
internal enum GoalKind
{
    /// <summary>Opens a page of the manual.</summary>
    Page,

    /// <summary>Asks whether to open an address on the web.</summary>
    Address,

    /// <summary>Opens the address that the page asks about.</summary>
    Yes,

    /// <summary>Goes back without opening it.</summary>
    No,
}

/// <summary>Where a link on the screen leads.</summary>
/// <param name="Kind">What it does.</param>
/// <param name="Page">The number of the page, where 0 is the first one.</param>
/// <param name="HeadingName">The heading on that page, or null for its top.</param>
/// <param name="Address">The address on the web, or null.</param>
internal readonly record struct ManualGoal(GoalKind Kind, int Page, string? HeadingName, string? Address)
{
    public static ManualGoal ToPage(int page, string? headingName)
    {
        return new ManualGoal(GoalKind.Page, page, headingName, null);
    }

    public static ManualGoal ToAddress(string address)
    {
        return new ManualGoal(GoalKind.Address, 0, null, address);
    }
}
