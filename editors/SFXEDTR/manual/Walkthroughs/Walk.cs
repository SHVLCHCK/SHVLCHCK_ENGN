// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>One step of a walkthrough, as somebody reads it.</summary>
/// <param name="Words">Every name that is clicked and everything that is typed. The text of the step has to say all of it.</param>
internal sealed record WalkStep(IReadOnlyList<string> Words);

/// <summary>Follows a walkthrough of the manual only with the mouse and the keyboard, and keeps what a reader has to be told.</summary>
/// <param name="studio">The editor.</param>
/// <param name="keep">Gets the picture of a step with its number, or null when nobody needs pictures.</param>
internal sealed class Walk(Studio studio, Action<int, Pixels>? keep = null)
{
    private const string FieldOfSlider = " number";

    private readonly List<List<string>> steps = [];

    public Studio Studio => studio;

    public IReadOnlyList<WalkStep> Steps => [.. steps.Select(words => new WalkStep(words))];

    public void BeginStep()
    {
        steps.Add([]);
    }

    /// <summary>Says that the text of the step has to have something, which was done without a name, such as by dragging.</summary>
    public void Say(params string[] words)
    {
        // A field that only its row names has no name of its own.
        steps[^1].AddRange(words.Where(word => word.Length > 0));
    }

    public void Click(string name)
    {
        Say(FindShownName(name));
        studio.Hand.Click(name);
    }

    public void Type(string name, string text)
    {
        Say(FindShownName(name), text);
        studio.Hand.Type(name, text);
    }

    /// <summary>Looks for an effect in the library.</summary>
    public void Search(string text)
    {
        Say(text);
        studio.Hand.Type("search", text);
        studio.LetCardsAppear();
    }

    /// <summary>Opens a choice and takes one of its lines.</summary>
    /// <param name="name">The name of the choice.</param>
    /// <param name="line">The place of the line, counted from 0.</param>
    /// <param name="shown">What the line says.</param>
    public void Choose(string name, int line, string shown)
    {
        Say(FindShownName(name), shown);
        studio.Hand.Choose(name, line);
    }

    /// <summary>Takes a part that is ready from the list below its kind.</summary>
    public void PickReadyPart(string name)
    {
        Say(name);
        studio.Hand.Pick("ready parts", studio.Hand.FindReadyPart(name));
    }

    /// <summary>Chooses a part in the list on the left.</summary>
    /// <param name="id">Its name in the file.</param>
    public void PickPart(string id)
    {
        Say(ValueNames.MakeReadable(id));
        studio.PickPart(id);
    }

    /// <summary>Sets a number of the part that is chosen.</summary>
    /// <param name="value">Its name in the file, such as "count".</param>
    /// <param name="from">The number, or the lower one of two.</param>
    /// <param name="to">The higher one of two, between which chance decides.</param>
    public void SetNumber(string value, float from, float? to = null)
    {
        Say(ValueNames.Describe(value), EditorHand.Write(from));
        Say(to is float highest ? [EditorHand.Write(highest)] : []);
        studio.Hand.SetNumber(value, from, to);
    }

    /// <summary>Gives the color of a value of the chosen part another tone.</summary>
    public void SetColor(string value, string color)
    {
        Say(ValueNames.Describe(value), color);
        studio.Hand.SetColor(ValueNames.GetColorField(value), color);
    }

    /// <summary>Drags the bar of a part on the timeline.</summary>
    /// <param name="part">The id of the part.</param>
    /// <param name="grip">Where it is held.</param>
    /// <param name="seconds">How far it goes.</param>
    public void DragBar(string part, TimelineGrip grip, float seconds)
    {
        Say(ValueNames.MakeReadable(part));
        studio.DragBar(part, grip, seconds);
    }

    /// <summary>Takes the picture of the step, with a number for each control that the text names.</summary>
    public void Show(ScreenArea part, params string[] marks)
    {
        ShowPlaying(null, part, marks);
    }

    /// <summary>Does the same a moment after the effect began again, so that there is something to see of it.</summary>
    /// <param name="moment">How many steps after its beginning, or null to leave it as it is.</param>
    /// <param name="part">The part of the window that is seen.</param>
    /// <param name="marks">What gets a number.</param>
    public void ShowPlaying(int? moment, ScreenArea part, params string[] marks)
    {
        if (keep is not null)
        {
            keep(steps.Count, studio.LookAt(moment, marks).Cut(part));
        }
    }

    /// <summary>What is after ## only tells controls with the same name apart, and nobody sees it.</summary>
    private static string FindShownName(string name)
    {
        int hidden = name.IndexOf("##", StringComparison.Ordinal);
        string shown = hidden < 0 ? name : name[..hidden];

        // The field beside a slider has the name of the slider.
        return shown.EndsWith(FieldOfSlider, StringComparison.Ordinal) ? shown[..^FieldOfSlider.Length] : shown;
    }
}
