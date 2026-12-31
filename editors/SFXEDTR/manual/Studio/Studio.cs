// 261230_code
// 261230_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>An editor without a window, for a new person who has saved nothing yet, and a camera for it.</summary>
internal sealed class Studio : IDisposable
{
    public const int StepsPerSecond = 60;

    /// <summary>The size of the window when somebody starts the editor.</summary>
    private static readonly ScreenSize WindowSize = new(1280, 720);

    private readonly string playerFolder = Directory.CreateTempSubdirectory("sfxedtr-manual-").FullName;
    private readonly HeadlessGame<EffectsEditor> editor;
    private readonly bool canLook;

    /// <param name="canLook">Whether pictures are taken, which needs a graphics card.</param>
    public Studio(bool canLook = true)
    {
        this.canLook = canLook;
        editor = HeadlessGame.Start(
            start => new EffectsEditor(start), canTakeScreenshots: canLook, screenSize: WindowSize, playerFiles: PlayerFiles.InFolder(playerFolder), isExported: true);
        Hand = new EditorHand(editor);
        Wait(2);
    }

    /// <summary>The whole window.</summary>
    public static ScreenArea Window => new(0f, 0f, WindowSize.Width, WindowSize.Height);

    public EffectsEditor Game => editor.Game;

    public EditorHand Hand { get; }

    /// <summary>The view in which the effect plays.</summary>
    public ScreenArea View => Game.Page == EditorPage.Scenes ? Game.ScenesPage.ViewArea : Game.EffectPage.ViewArea;

    public void Dispose()
    {
        editor.Dispose();
        Directory.Delete(playerFolder, recursive: true);
    }

    public void Wait(int steps)
    {
        Hand.Play($"wait {steps} steps");
    }

    /// <summary>Opens an effect of the library, as a click on its card does.</summary>
    /// <param name="name">Its file without the folder "effects" and without the end, such as "sounds/cave".</param>
    public void Open(string name)
    {
        Game.Open(Game.Library.Find($"effects/{name}.json") ?? throw new InvalidOperationException($"The library has no effect '{name}'."));
        Wait(2);
    }

    /// <summary>Puts the effect in front of another backdrop, with the choice below the view.</summary>
    public void ChooseBackdrop(BackdropKind backdrop)
    {
        Hand.Choose("Backdrop", FindLine(backdrop));
    }

    /// <summary>The view without its lower edge, where a line says how much there is to draw.</summary>
    public ScreenArea ViewAboveNote => View with { Height = View.Height - 34f };

    /// <summary>Shows the effect in another art style, with the choice below the view.</summary>
    public void ChooseStyle(ArtStyleName style)
    {
        Hand.Choose("Style", (int)style);
    }

    /// <summary>Lets the effect begin again and plays it for some steps.</summary>
    public void PlayAgain(int steps)
    {
        Hand.Play($"press playAgain\nwait {steps} steps");
    }

    /// <summary>Finds one of the handles in the view.</summary>
    public Vector2 FindHandle(StagePoint point)
    {
        ScreenSize size = new((int)View.Width, (int)View.Height);
        return new Vector2(View.Left, View.Top) + Game.EffectPage.Stage.FindInView(point, size)!.Value;
    }

    /// <summary>Finds the line of a backdrop, because each effect offers only those that suit it.</summary>
    public int FindLine(BackdropKind backdrop)
    {
        return EffectStage.FindBackdrops(Game.EffectPage.Document!.Effect.File).ToList().IndexOf(backdrop);
    }

    /// <summary>Goes to a page with its tab.</summary>
    public void GoTo(EditorPage page)
    {
        Hand.Click("pages");
        string toTheFirst = string.Concat(Enumerable.Repeat("press key left\n", Enum.GetValues<EditorPage>().Length));
        Hand.Play(toTheFirst + string.Concat(Enumerable.Repeat("press key right\n", (int)page)) + "wait 2 steps");
        PutMouseAway();
    }

    /// <summary>Moves the mouse to where it is over nothing.</summary>
    public void PutMouseAway()
    {
        Hand.Play("move mouse to 640 14\nwait 2 steps");
    }

    /// <summary>Waits until the cards of the library have their pictures. A few are painted each time the window is drawn.</summary>
    public void LetCardsAppear()
    {
        const int Enough = 30;

        for (int time = 0; canLook && time < Enough; time++)
        {
            Wait(2);
            editor.TakeScreenshot();
        }
    }

    /// <summary>Finds where a control is, or where several are together.</summary>
    /// <param name="names">Their names, with everything after ##. They all have to be seen at the same time.</param>
    public ScreenArea Find(params string[] names)
    {
        ScreenArea? all = null;

        foreach (string name in names)
        {
            Hand.Find(name);
            ScreenArea area = Game.Screen.FindControl(name)!.Value.Visible;
            all = all is ScreenArea before ? Join(before, area) : area;
        }

        return all!.Value;
    }

    /// <summary>Finds where each of several controls is, when they are seen together.</summary>
    private ScreenArea[] FindEach(string[] names)
    {
        // Finding the first time moves the page until the control is seen, so the places count only afterward.
        foreach (string name in names)
        {
            Hand.Find(name);
        }

        string? hidden = names.FirstOrDefault(name => !IsWhole(Game.Screen.FindControl(name)!.Value));

        if (hidden is not null)
        {
            throw new InvalidOperationException($"'{hidden}' is not seen together with the other controls of the picture.");
        }

        return [.. names.Select(name => Game.Screen.FindControl(name)!.Value.Visible)];
    }

    /// <summary>Whether at least most of a control is inside its page.</summary>
    private static bool IsWhole(ShownControl control)
    {
        const float Most = 0.6f;
        return control.Visible.Height >= control.Area.Height * Most;
    }

    /// <summary>Adds the word above a choice to its area.</summary>
    public static ScreenArea AddLabel(ScreenArea area)
    {
        const float LabelHeight = 20f;
        return area with { Top = area.Top - LabelHeight, Height = area.Height + LabelHeight };
    }

    /// <summary>Takes a picture of the whole window, on which one can write numbers.</summary>
    public Sheet Look()
    {
        return new Sheet(Pixels.From(editor.TakeScreenshot()));
    }

    /// <summary>Takes a picture on which each control has a number.</summary>
    /// <param name="moment">How many steps after the beginning of the effect, or null to leave it as it is.</param>
    /// <param name="names">The controls, in the order of their numbers. They all have to be seen at the same time.</param>
    public Sheet LookAt(int? moment, params string[] names)
    {
        ScreenArea[] areas = FindEach(names);
        PutMouseAway();

        if (moment is int steps)
        {
            Hand.Play($"press playAgain\nwait {steps} steps");
        }

        Sheet sheet = Look();

        foreach (ScreenArea area in areas)
        {
            sheet.Mark(area);
        }

        return sheet;
    }

    /// <summary>Records what happens as an animation.</summary>
    /// <param name="area">The part of the window that is recorded.</param>
    /// <param name="stepsPerPicture">After how many steps there is a new picture. 60 steps are one second.</param>
    /// <param name="act">What happens meanwhile.</param>
    /// <param name="share">How large the animation is compared with the window, up to 1.</param>
    /// <param name="showsMouse">Whether the pointer is seen.</param>
    public IReadOnlyList<Shot> Record(ScreenArea area, int stepsPerPicture, Action act, float share = 1f, bool showsMouse = true)
    {
        const float HundredthsPerSecond = 100f;
        List<Shot> shots = [];
        int step = 0;
        PutMouseAway();
        Hand.GlideSteps = showsMouse ? StepsPerSecond / 2 : 0;
        Hand.AfterStep = TakeNext;

        try
        {
            act();
        }
        finally
        {
            Hand.AfterStep = null;
            Hand.GlideSteps = 0;
        }

        return shots;

        void TakeNext()
        {
            if (step++ % stepsPerPicture != 0)
            {
                return;
            }

            Pixels picture = Pixels.From(editor.TakeScreenshot());

            if (showsMouse)
            {
                Brush.DrawPointer(picture, Hand.Mouse, Hand.IsPressing);
            }

            // The file knows only whole hundredths, so what is left goes to the next picture.
            int hundredths = FindTime(shots.Count + 1) - FindTime(shots.Count);
            shots.Add(new Shot(picture.Cut(Sheet.ToCutout(area)).Shrink(share), hundredths));
        }

        int FindTime(int pictures)
        {
            return (int)MathF.Round(pictures * stepsPerPicture * HundredthsPerSecond / StepsPerSecond);
        }
    }

    /// <summary>Holds the mouse button and moves from one place to another.</summary>
    public void Drag(Vector2 from, Vector2 to, int steps = 30)
    {
        Hand.MoveTo(from);
        Hand.Play("wait 1 step\nhold press for 2 steps");

        for (int step = 1; step <= steps; step++)
        {
            Vector2 place = Vector2.Lerp(from, to, MathF.Round(Ease(step / (float)steps), 4));
            Hand.Play(string.Create(CultureInfo.InvariantCulture, $"move mouse to {place.X:0.#} {place.Y:0.#}\nhold press for 1 step"));
        }

        Hand.Play("wait 2 steps");
    }

    /// <summary>Chooses a part in the list, in which they are in the order of their beginnings.</summary>
    public void PickPart(string id)
    {
        Hand.Pick("part list", Game.EffectPage.Timeline.Times!.Rows.ToList().FindIndex(row => row.Id == id));

        if (Game.EffectPage.Document!.ChosenPart != id)
        {
            throw new InvalidOperationException($"The list of parts does not have '{id}' where the timeline has it.");
        }
    }

    /// <summary>Finds where one can hold the bar of a part on the timeline.</summary>
    public Vector2 FindOnTimeline(string part, TimelineGrip grip)
    {
        const float SideOfShortBars = 2f;
        Hand.Document.ChosenPart = part;
        Wait(3);
        Timeline timeline = Game.EffectPage.Timeline;
        IReadOnlyList<PartTime> rows = timeline.Times!.Rows;
        PartTime row = rows.First(row => row.Id == part);
        float x = grip switch
        {
            TimelineGrip.Bar => timeline.Scale.FindPlace(row.Begin) + SideOfShortBars,
            TimelineGrip.Steady => timeline.Scale.FindPlace(row.SteadyEnd),
            _ => timeline.Scale.FindPlace(row.End),
        };
        return new Vector2(x, timeline.Bars.Top + ((rows.ToList().IndexOf(row) + 0.5f) * timeline.Bars.Height / rows.Count));
    }

    /// <summary>Drags the bar of a part, or one of its ends.</summary>
    public void DragBar(string part, TimelineGrip grip, float seconds)
    {
        Vector2 from = FindOnTimeline(part, grip);
        TimeScale scale = Game.EffectPage.Timeline.Scale;
        Drag(from, from + new Vector2(scale.FindPlace(seconds) - scale.FindPlace(0f), 0f));
    }

    /// <summary>Starts and stops softly, as a hand does.</summary>
    public static float Ease(float share)
    {
        return share * share * (3f - (2f * share));
    }

    public static ScreenArea Join(ScreenArea one, ScreenArea other)
    {
        return ScreenArea.FromSides(
            MathF.Min(one.Left, other.Left), MathF.Min(one.Top, other.Top), MathF.Max(one.Right, other.Right), MathF.Max(one.Bottom, other.Bottom));
    }
}
