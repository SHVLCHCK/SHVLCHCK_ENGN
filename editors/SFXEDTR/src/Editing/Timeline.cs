// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>What somebody holds in a line of the timeline.</summary>
internal enum TimelineGrip
{
    Nothing,

    /// <summary>The bar itself, which moves.</summary>
    Bar,

    /// <summary>The moment from which nothing new comes.</summary>
    Steady,

    /// <summary>The end.</summary>
    End,
}

/// <summary>
/// A bar for each part of an effect, from its beginning to its end. Bars can be moved and stretched, and dragging along the numbers above
/// them moves through the time.
/// </summary>
internal sealed class Timeline
{
    private const float NamesWidth = 120f;
    private const float RowHeight = 22f;

    /// <summary>How far beside an end the mouse can be.</summary>
    private const float Reach = 6f;

    /// <summary>A mouse button that goes down and up moves the mouse a little, and that is still a click.</summary>
    private const float LeastDrag = 4f;

    /// <summary>How close two moments must be until a bar catches there.</summary>
    private const float CatchDistance = 5f;

    /// <summary>How far one press of a key goes, in seconds.</summary>
    private const float KeyStep = 0.05f;

    private const float ShortestTime = 0.01f;

    private readonly TimelinePainter painter = new();
    private readonly KeyChange keyChange = new();
    private string shownText = "";
    private ArtStyleName shownStyle;
    private PartTimes? times;
    private IReadOnlyList<PartTime> rows = [];
    private TimeScale scale;
    private Grabbed? grabbed;
    private bool wasDragged;
    private bool isPressed;
    private bool isSeeking;
    private float soughtPlace;
    private float left;

    /// <summary>The moment to which somebody went, for when the effect is already over there.</summary>
    private float? soughtSeconds;
    private EffectDocument? shownDocument;
    private string? shownPart;

    /// <summary>Whether somebody moves or stretches a bar at the moment. All of it is one change.</summary>
    public bool IsDragging => (grabbed is not null && wasDragged) || keyChange.IsGoingOn;

    /// <summary>What the timeline shows, or null before it was seen for the first time.</summary>
    public PartTimes? Times => times;

    /// <summary>Where a moment is on the screen, for tests.</summary>
    public TimeScale Scale => scale;

    /// <summary>Where all bars are on the screen, for tests. Some can be scrolled out of sight.</summary>
    public ScreenArea Bars { get; private set; }

    /// <summary>What can be seen of the timeline, for tests.</summary>
    public ScreenArea View { get; private set; }

    /// <summary>Describes the timeline in the current area, which should have no padding.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="input">What the player does.</param>
    /// <param name="document">The effect.</param>
    /// <param name="style">The style in which it is seen.</param>
    /// <param name="stage">Where it plays.</param>
    /// <param name="area">The current area.</param>
    /// <param name="chosen">The part whose numbers are shown, or null when there is none.</param>
    /// <returns>Whether the effect should stand still from now on, or null when nobody did anything about it.</returns>
    public bool? Show(
        ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, EffectStage stage, ScreenArea area, string? chosen)
    {
        keyChange.Step();
        Read(document.ShownText, style);
        FitScale(screen, area);
        bool? standsStill = ShowTime(screen, input, stage);
        screen.BeginArea("bars", AreaSide.Rest, options: AreaOptions.NoPadding);

        if (rows.Count == 0)
        {
            screen.Note("Each part gets a bar here.");
        }
        else
        {
            screen.BeginDisabled(document.ShowsSaved);
            ShowBars(screen, input, document, style, stage, chosen);
            screen.EndDisabled();
        }

        screen.EndArea();
        return standsStill;
    }

    private void Read(string text, ArtStyleName style)
    {
        if (ReferenceEquals(text, shownText) && style == shownStyle)
        {
            return;
        }

        shownText = text;
        shownStyle = style;
        times = new PartTimes(text, style);

        // Lines that change places under the mouse would be hard to follow, so they wait until it lets go.
        rows = grabbed is null ? times.Rows : SortAs(times.Rows, grabbed.Order);
    }

    private static PartTime[] SortAs(IReadOnlyList<PartTime> rows, string[] order)
    {
        return [.. rows.OrderBy(row => Array.IndexOf(order, row.Id))];
    }

    private void FitScale(ToolScreen screen, ScreenArea area)
    {
        float names = MathF.Min(NamesWidth * screen.Scale, area.Width / 3f);
        left = area.Left;
        View = area;
        float right = (screen.Style.Sizes.ScrollBarWidth + screen.Style.Sizes.Spacing) * screen.Scale;

        // The same is true for the scale.
        float length = grabbed is null ? times!.Length : scale.Length;
        scale = new TimeScale(area.Left + names, MathF.Max(0f, area.Width - names - right), length);
        painter.Fit(screen, scale);
    }

    /// <summary>Shows the numbers of the seconds, and lets somebody move through the time.</summary>
    private bool? ShowTime(ToolScreen screen, InputState input, EffectStage stage)
    {
        bool? standsStill = null;
        soughtSeconds = stage.OwnSeconds is null ? soughtSeconds : null;
        float height = screen.Style.Sizes.ControlHeight;
        screen.BeginArea("time", AreaSide.Top, height, options: AreaOptions.NoPadding | AreaOptions.FixedSize);
        bool canEnd = times!.GameEnd is not null && stage.CanEnd;

        if (canEnd)
        {
            screen.SetNextWidth(MathF.Max(1f, ((scale.Left - left) / screen.Scale) - screen.Style.Sizes.Spacing));
            screen.BeginDisabled(stage.EndedAt is not null);

            if (screen.Button("End it"))
            {
                // Whoever ends it wants to see how it goes out.
                stage.EndEffect();
                standsStill = false;
            }

            screen.Hint("Ends the effect softly, as a game does. Until then, the time waits at the line. \"Play\" begins again.");
            screen.EndDisabled();
            screen.SameLine();
        }

        screen.BeginDisabled(!stage.HasMoments);
        OwnControl control = screen.AddOwnControl("time line", 0f, height);
        standsStill = MoveThroughTime(screen, control, input, stage) ? true : standsStill;
        painter.PaintSeconds(screen, control.Area, hasName: !canEnd, times, FindNow(stage));
        screen.Hint(stage.HasMoments
            ? "Drag here to move through the time, also backward. The effect stops and shows that moment. The arrow keys do the same."
            : "The weather begins these parts with each lightning, so there is no time to move through.");
        screen.EndDisabled();
        screen.EndArea();
        return standsStill;
    }

    private bool MoveThroughTime(ToolScreen screen, OwnControl control, InputState input, EffectStage stage)
    {
        float? wanted = null;

        if (control.IsHeld && input.MousePosition is Vector2 mouse)
        {
            wanted = !isSeeking || mouse.X != soughtPlace ? scale.FindSeconds(mouse.X) : null;
            soughtPlace = mouse.X;
        }

        isSeeking = control.IsHeld;

        if (control.HasFocus)
        {
            float now = FindNow(stage) ?? 0f;
            wanted = screen.WasKeyPressed(EditingKey.Left) ? now - KeyStep : wanted;
            wanted = screen.WasKeyPressed(EditingKey.Right) ? now + KeyStep : wanted;
            wanted = screen.WasKeyPressed(EditingKey.Home) ? 0f : wanted;
            wanted = screen.WasKeyPressed(EditingKey.End) ? times!.Length : wanted;
        }

        if (wanted is not float seconds)
        {
            return false;
        }

        seconds = Math.Clamp(seconds, 0f, times!.Length);
        soughtSeconds = seconds;
        stage.GoTo(seconds, times);
        return true;
    }

    private float? FindNow(EffectStage stage)
    {
        return stage.OwnSeconds is float own ? times!.FindShown(own, stage.EndedAt) : soughtSeconds;
    }

    private void ShowBars(
        ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, EffectStage stage, string? chosen)
    {
        OwnControl control = screen.AddOwnControl("bars", 0f, rows.Count * RowHeight);
        Bars = control.Area;
        float rowHeight = control.Area.Height / rows.Count;
        Vector2? mouse = input.MousePosition;
        PartTime? pointed = control.IsHovered && mouse is Vector2 place ? FindRow(control.Area, rowHeight, place) : null;
        string? held = grabbed?.Row.Id ?? pointed?.Id;
        TimelineGrip grip = grabbed?.Grip ?? (pointed is null ? TimelineGrip.Nothing : FindGrip(pointed, mouse!.Value.X, screen.Scale));

        if (control.IsHeld && mouse is Vector2 at)
        {
            Drag(document, style, at.X, pointed, grip, screen.Scale);
        }
        else if (isPressed)
        {
            LetGo();
        }

        isPressed = control.IsHeld;

        if (control.HasFocus && !control.IsHeld)
        {
            UseKeys(screen, document, style, document.ChosenPart ?? chosen);
        }

        ScrollToChosen(screen, control.Area, rowHeight, document, document.ChosenPart ?? chosen);

        for (int index = 0; index < rows.Count; index++)
        {
            ScreenArea line = control.Area with { Top = control.Area.Top + (index * rowHeight), Height = rowHeight };
            PartTime row = rows[index];
            painter.PaintRow(screen, line, row, row.Id == (document.ChosenPart ?? chosen), row.Id == held ? grip : TimelineGrip.Nothing);
        }

        painter.PaintLines(screen, control.Area, times!, FindNow(stage));
        screen.Hint(Explain(pointed, grip));
    }

    /// <summary>Shows the line of a part that was just chosen, also in the list. After that, somebody can scroll away from it.</summary>
    private void ScrollToChosen(ToolScreen screen, ScreenArea bars, float rowHeight, EffectDocument document, string? chosen)
    {
        if (document == shownDocument && chosen == shownPart)
        {
            return;
        }

        shownDocument = document;
        shownPart = chosen;
        screen.ScrollTo(bars with { Top = bars.Top + (FindIndex(chosen) * rowHeight), Height = rowHeight });
    }

    private static string Explain(PartTime? row, TimelineGrip grip)
    {
        return (row, grip) switch
        {
            (null, _) => "Up and down choose a part. Left and right move it, and Page Up and Page Down change how long it goes on.",
            (_, TimelineGrip.Steady) => "Drag this edge to say for how long new things come. What is behind it is the time of the last ones.",
            (_, TimelineGrip.End) when row.Steady is not null => "Drag the end to say how long each thing is there.",
            (_, TimelineGrip.End) => "Drag the end to say how long it goes on.",
            _ => row.About,
        };
    }

    private PartTime? FindRow(ScreenArea area, float rowHeight, Vector2 mouse)
    {
        int index = (int)MathF.Floor((mouse.Y - area.Top) / rowHeight);
        return index >= 0 && index < rows.Count ? rows[index] : null;
    }

    /// <summary>Finds what the mouse would hold. The ends can also be held a little beside a bar, because some bars are very short.</summary>
    private TimelineGrip FindGrip(PartTime row, float place, float screenScale)
    {
        float reach = Reach * screenScale;
        float begin = scale.FindPlace(row.Begin);
        float steady = scale.FindPlace(row.SteadyEnd);
        float end = scale.FindPlace(row.End);

        // In a short bar, the left half still moves it.
        float toEnd = row.Rest is not null && place > (begin + end) / 2f ? MathF.Abs(place - end) : float.PositiveInfinity;
        float toSteady = row.Steady is not null && place > (begin + steady) / 2f ? MathF.Abs(place - steady) : float.PositiveInfinity;

        if (toEnd <= reach && toEnd <= toSteady)
        {
            return TimelineGrip.End;
        }

        return toSteady <= reach ? TimelineGrip.Steady
            : place >= begin - reach && place <= end + reach && row.Start is not null ? TimelineGrip.Bar : TimelineGrip.Nothing;
    }

    private void Drag(EffectDocument document, ArtStyleName style, float mouse, PartTime? pointed, TimelineGrip grip, float screenScale)
    {
        if (!isPressed)
        {
            keyChange.Settle();
            wasDragged = false;

            if (pointed is not null)
            {
                document.ChosenPart = pointed.Id;
                grabbed = grip == TimelineGrip.Nothing ? null : new Grabbed(pointed, grip, mouse, [.. rows.Select(row => row.Id)], FindCatches(pointed.Id));
            }

            return;
        }

        if (grabbed is not Grabbed held)
        {
            return;
        }

        wasDragged |= MathF.Abs(mouse - held.Mouse) >= LeastDrag * screenScale;

        if (wasDragged)
        {
            float way = scale.FindSeconds(mouse) - scale.FindSeconds(held.Mouse);
            Change(document, style, held.Row, held.Grip, Catch(held, way, screenScale));
        }
    }

    private void LetGo()
    {
        grabbed = null;
        wasDragged = false;
        rows = times!.Rows;
    }

    /// <summary>Gives the beginnings and ends of all parts that stay where they are when one of them moves.</summary>
    private float[] FindCatches(string id)
    {
        IReadOnlySet<string> moved = times!.FindMovedWith(id);
        return [.. rows.Where(row => !moved.Contains(row.Id)).SelectMany(row => (float[])[row.Begin, row.SteadyEnd, row.End]), .. times.GameEnd is float end ? (float[])[end] : []];
    }

    /// <summary>Lets a way end where another part begins or ends, when that is close.</summary>
    private float Catch(Grabbed held, float way, float screenScale)
    {
        ReadOnlySpan<float> edges = held.Grip switch
        {
            TimelineGrip.Bar => [held.Row.Begin, held.Row.End],
            TimelineGrip.Steady => [held.Row.SteadyEnd],
            _ => [held.Row.End],
        };
        float nearest = scale.FindSeconds(scale.Left + (CatchDistance * screenScale));
        float caught = way;

        foreach (float edge in edges)
        {
            foreach (float moment in held.Catches)
            {
                float rest = moment - edge - way;

                if (MathF.Abs(rest) < nearest)
                {
                    nearest = MathF.Abs(rest);
                    caught = moment - edge;
                }
            }
        }

        return caught;
    }

    private static void Change(EffectDocument document, ArtStyleName style, PartTime row, TimelineGrip grip, float way)
    {
        string text = document.History.Current;
        (TimeValue? value, string changed) = grip switch
        {
            TimelineGrip.Bar when row.Start is TimeValue start => (start, start.Move(text, style, start.Shown.From + way)),
            TimelineGrip.Steady when row.Steady is TimeValue steady => (steady, Stretch(steady)),
            TimelineGrip.End when row.Rest is TimeValue rest => (rest, Stretch(rest)),
            _ => (null, text),
        };

        // A bar that is already at the beginning cannot go further, and then there is nothing to undo.
        if (value is not null && changed != text)
        {
            document.History.Change(value.ChangeName, changed);
        }

        string Stretch(TimeValue stretched)
        {
            return stretched.Stretch(text, style, MathF.Max(ShortestTime, stretched.Shown.To + way));
        }
    }

    private void UseKeys(ToolScreen screen, EffectDocument document, ArtStyleName style, string? chosen)
    {
        int index = FindIndex(chosen);
        int wanted = index + (screen.WasKeyPressed(EditingKey.Down) ? 1 : 0) - (screen.WasKeyPressed(EditingKey.Up) ? 1 : 0);

        if (wanted != index && wanted >= 0 && wanted < rows.Count)
        {
            document.ChosenPart = rows[wanted].Id;
            keyChange.Settle();
            return;
        }

        PartTime row = rows[index];
        Press(EditingKey.Left, TimelineGrip.Bar, -KeyStep);
        Press(EditingKey.Right, TimelineGrip.Bar, KeyStep);
        TimelineGrip longer = row.Steady is null ? TimelineGrip.End : TimelineGrip.Steady;
        Press(EditingKey.PageUp, longer, KeyStep);
        Press(EditingKey.PageDown, longer, -KeyStep);

        void Press(EditingKey key, TimelineGrip grip, float way)
        {
            if (screen.WasKeyPressed(key))
            {
                keyChange.Begin();
                Change(document, style, row, grip, way);
            }
        }
    }

    /// <summary>Finds the line of a part, or the first one.</summary>
    private int FindIndex(string? id)
    {
        for (int index = 0; index < rows.Count; index++)
        {
            if (rows[index].Id == id)
            {
                return index;
            }
        }

        return 0;
    }

    /// <summary>What was under the mouse when it went down.</summary>
    /// <param name="Row">The part as it was then.</param>
    /// <param name="Grip">What is held.</param>
    /// <param name="Mouse">Where the mouse was, in pixels.</param>
    /// <param name="Order">The order of the lines, which stays until the mouse lets go.</param>
    /// <param name="Catches">The moments at which a bar catches.</param>
    private sealed record Grabbed(PartTime Row, TimelineGrip Grip, float Mouse, string[] Order, float[] Catches);
}
