// 270101_code
// 270101_documentation
using System.Globalization;

namespace Shvlchck.Panels;

/// <summary>
/// What an editor has around its pages: the tabs at the top, how large everything is, and the manual that can cover the page. It is the same in all of
/// our editors. <see cref="ToolScreen.TopBar"/> shows the bar, and <see cref="ToolScreen.ManualPage"/> the manual.
/// </summary>
/// <example>
/// <code>
/// screen.Zoom = bar.Zoom / 100f;
/// screen.Begin(time, input);
///
/// if (bar.IsManualOpen)
/// {
///     ShowWebPage(screen.ManualPage(bar));
/// }
/// else
/// {
///     if (screen.TopBar(bar, "Library.md"))
///     {
///         window.ShowLicenses();
///     }
///
///     ShowPage(bar.Page);
/// }
/// </code>
/// </example>
public sealed class ProgramBar
{
    private const int UsualZoom = 100;

    private int page;
    private int zoomIndex;

    /// <summary>Creates a bar that shows the first page at the usual size.</summary>
    /// <param name="pageNames">The names of the pages, in the order of their tabs.</param>
    /// <param name="zooms">The sizes that can be chosen, in percent. Without 100 among them, it begins with the first one.</param>
    /// <param name="manual">The manual.</param>
    public ProgramBar(IReadOnlyList<string> pageNames, IReadOnlyList<int> zooms, ManualPanel manual)
    {
        ArgumentNullException.ThrowIfNull(pageNames);
        ArgumentNullException.ThrowIfNull(zooms);
        ArgumentNullException.ThrowIfNull(manual);
        ArgumentOutOfRangeException.ThrowIfZero(pageNames.Count);
        ArgumentOutOfRangeException.ThrowIfZero(zooms.Count);
        PageNames = pageNames;
        Zooms = zooms;
        Manual = manual;
        ZoomNames = [.. zooms.Select(percent => string.Create(CultureInfo.InvariantCulture, $"{percent} %"))];
        zoomIndex = Math.Max(0, zooms.ToList().IndexOf(UsualZoom));
    }

    /// <summary>Gets or sets the number of the page that is open. The first one is 0.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is no such page.</exception>
    public int Page
    {
        get => page;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value, PageNames.Count);
            page = value;
        }
    }

    /// <summary>Gets how large everything is, in percent. Give a hundredth of it to <see cref="ToolScreen.Zoom"/> before each step.</summary>
    public int Zoom => Zooms[zoomIndex];

    /// <summary>Gets whether the manual covers the page. The page is the same as before when it is closed.</summary>
    public bool IsManualOpen { get; internal set; }

    /// <summary>Gets the manual.</summary>
    public ManualPanel Manual { get; }

    internal IReadOnlyList<string> PageNames { get; }

    internal IReadOnlyList<int> Zooms { get; }

    internal IReadOnlyList<string> ZoomNames { get; }

    internal ref int OpenPage => ref page;

    internal ref int ZoomIndex => ref zoomIndex;

    /// <summary>Opens the manual, or closes it when it is open. Call it for the key F1.</summary>
    /// <param name="manualPage">The page about what is on the screen now, as <see cref="ManualPanel.Open"/> needs it. Without one, the list of all pages shows.</param>
    /// <exception cref="ArgumentException">Thrown when the manual does not have the page.</exception>
    public void OpenOrCloseManual(string? manualPage = null)
    {
        if (!IsManualOpen)
        {
            Manual.Open(manualPage);
        }

        IsManualOpen = !IsManualOpen;
    }
}
