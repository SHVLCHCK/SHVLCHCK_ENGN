// 261230_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>A way through the editor from start to finish, which the manual describes step by step.</summary>
/// <param name="Page">The name of its page, and of the file with the effect that comes out.</param>
/// <param name="Follow">Follows it.</param>
internal sealed record Walkthrough(string Page, Action<Walk> Follow)
{
    public static IReadOnlyList<Walkthrough> All { get; } =
    [
        new("Make-a-Dragon-Sneeze", MakeDragonSneeze),
        new("Make-a-Star-Burst", MakeStarBurst),
        new("Make-a-Pixel-Pop", MakePixelPop),
        new("Make-Rain-on-a-Hut", MakeRainOnHut),
    ];

    /// <summary>The file with the effect that comes out, to see when the editor makes another one from the same steps.</summary>
    public string ResultFile => Path.Combine(ManualFiles.EditorFolder, "manual", "Results", $"{Page}.json");

    /// <summary>Gives the name of the picture of a step, counted from 1.</summary>
    public string FindPicture(int step)
    {
        return $"{Page}-{step}.png";
    }

    /// <summary>The place of wood among the grounds on which rain can fall.</summary>
    private static int WoodUnderRain => SoundRules.Get(SoundKind.Rain).Grounds.ToList().IndexOf(SoundGround.Wood);

    /// <summary>Everything between the top bar and the lower edge, except the controls on the right.</summary>
    private static ScreenArea LeftAndView => ScreenArea.FromSides(0f, 46f, 876f, 720f);

    private static ScreenArea ViewAndControls => ScreenArea.FromSides(252f, 46f, 1280f, 720f);

    private static ScreenArea BelowTabs => ScreenArea.FromSides(0f, 46f, 1280f, 720f);

    /// <summary>Begins with a part that is ready.</summary>
    private static void MakeDragonSneeze(Walk walk)
    {
        walk.BeginStep();
        walk.Click("New effect");
        walk.Type("Name", "Dragon sneeze");
        walk.Choose("Kind", 1, "Smoke and fire");
        walk.PickReadyPart("Ball of fire");
        walk.Show(BelowTabs, "Name", "Kind", "ready parts", "Make it");
        walk.Click("Make it");

        walk.BeginStep();
        walk.SetColor("glowColor", "#28c840");
        walk.SetColor("hotColor", "#f0ffa0");
        walk.ShowPlaying(24, ViewAndControls, "##glowColor color", "##hotColor color");

        walk.BeginStep();
        AddPart(walk, 0, "Sparks and specks", "Sparks");
        walk.SetNumber("count", 60f, 90f);
        walk.SetColor("color", "#c8ff78");
        walk.ShowPlaying(14, BelowTabs, "part list", "##sparks.count from");

        walk.BeginStep();
        AddPart(walk, 1, "Smoke and fire", "Smoke");
        walk.Choose("Begins", 1, "With Fireball");
        walk.SetNumber("start", 0.3f);
        walk.Choose("They come", 2, "A stream for a while");
        walk.SetNumber("seconds", 1.2f);
        walk.ShowPlaying(42, BelowTabs, "Begins", "##smoke.start from", "bars");

        walk.BeginStep();
        AddPart(walk, 8, "Sound", "Small bang");
        walk.ShowPlaying(20, BelowTabs, "Kind", "ready parts", "Add it");

        walk.BeginStep();
        walk.ShowPlaying(26, BelowTabs, "Save", "Save as a new one");
        walk.Click("Save");
    }

    /// <summary>Begins with nothing, and puts every part into its place in time.</summary>
    private static void MakeStarBurst(Walk walk)
    {
        walk.BeginStep();
        walk.Click("New effect");
        walk.Type("Name", "Star burst");
        walk.Choose("Begin with", 1, "Nothing");
        walk.Choose("Theme", 2, "Magic and energy");
        walk.Show(BelowTabs, "Name", "Begin with", "Theme", "Make it");
        walk.Click("Make it");

        walk.BeginStep();
        AddPart(walk, 4, "Flash, ring and pattern", "Flash");
        AddPart(walk, 4, "Flash, ring and pattern", "Ring");
        AddPart(walk, 0, "Sparks and specks", "Sparks");
        walk.ShowPlaying(9, LeftAndView, "part list", "Kind", "ready parts", "Add it");

        walk.BeginStep();
        walk.DragBar("ring", TimelineGrip.Bar, 0.1f);
        walk.DragBar("sparks", TimelineGrip.Bar, 0.2f);
        walk.ShowPlaying(14, LeftAndView, "bars");

        walk.BeginStep();
        walk.DragBar("ring", TimelineGrip.End, 0.4f);
        walk.ShowPlaying(20, BelowTabs, "bars", "##ring.seconds from");

        walk.BeginStep();
        walk.Click("Size");
        walk.Choose("Over time", LibraryValues.UsualCurves.Count + 1, "Draw a new one");
        walk.Type("Times##curve", "0.1");
        walk.Click("Add a point");
        walk.Type("When##curve", "0.35");
        walk.Type("Times##curve", "1.2");
        walk.ShowPlaying(24, ViewAndControls, "Over time", "Curve", "When##curve", "Times##curve");

        walk.BeginStep();
        walk.SetColor("color", "#50a0ff");
        walk.PickPart("sparks");
        walk.SetColor("color", "#c8e4ff");
        walk.SetColor("endColor", "#3c64ff");
        walk.ShowPlaying(26, BelowTabs, "part list", "##color color", "##endColor color");

        walk.BeginStep();
        walk.ShowPlaying(22, BelowTabs, "bars", "Save");
        walk.Click("Save");
    }

    /// <summary>Changes an effect of the library for a game in pixel art.</summary>
    private static void MakePixelPop(Walk walk)
    {
        Studio studio = walk.Studio;
        walk.BeginStep();
        walk.Search("small pop");
        walk.Show(BelowTabs, "search", "Explosions");
        walk.Click("Explosions");
        studio.Wait(2);

        walk.BeginStep();
        walk.Choose("Style", 2, "Pixel art");
        walk.Choose("Backdrop", studio.FindLine(BackdropKind.Place), "Garden in pixel art");
        walk.ShowPlaying(9, BelowTabs, "Backdrop", "Style", "Redraw");

        walk.BeginStep();
        walk.Type("Sparks number", "2");
        walk.Studio.Hand.SetColor("Flame", "#c040ff");
        walk.Studio.Hand.SetColor("Hot", "#ffb0f0");
        walk.Say("Flame", "#c040ff", "Hot", "#ffb0f0");
        walk.ShowPlaying(11, ViewAndControls, "Sparks number", "Flame", "Hot");

        walk.BeginStep();
        walk.Studio.Hand.GoTo(EditingWay.Parts);
        walk.Say("Parts");
        walk.PickPart("puffs");
        walk.SetNumber("count", 6f);
        walk.SetNumber("size", 0.7f, 1f);
        walk.ShowPlaying(11, BelowTabs, "part list", "##puffs.count from", "##puffs.size from");

        walk.BeginStep();
        walk.Click("Save as a new one");
        walk.Type("New name", "Pixel pop");
        walk.ShowPlaying(11, BelowTabs, "Save as a new one", "New name", "Save the new one");
        walk.Click("Save the new one");
    }

    /// <summary>Changes a sound, which has no parts.</summary>
    private static void MakeRainOnHut(Walk walk)
    {
        Studio studio = walk.Studio;
        walk.BeginStep();
        studio.GoTo(EditorPage.Sounds);
        walk.Say("Sounds");
        walk.Search("downpour roar");
        walk.Show(BelowTabs, "search", "Rain that is heard");
        walk.Click("Rain that is heard");
        studio.Wait(200);

        walk.BeginStep();
        walk.Type("Near drops number", "0.5");
        walk.Type("Rushing number", "0.8");
        studio.Wait(260);
        walk.Show(ViewAndControls, "Near drops number", "Rushing number");

        walk.BeginStep();
        studio.Hand.GoTo(EditingWay.Parts);
        walk.Say("Every number");
        walk.Choose("On", 1 + WoodUnderRain, "Wood");
        walk.Type("##sound.volume from", "0.45");
        walk.Say("Loudness");
        studio.Wait(260);
        walk.Show(ViewAndControls, "control pages", "On", "##sound.volume from");

        walk.BeginStep();
        walk.Choose("Backdrop", studio.FindLine(BackdropKind.Rooms), "Rooms and a yard");
        studio.Wait(60);
        walk.Show(ViewAndControls, "Backdrop");

        walk.BeginStep();
        walk.Click("Save as a new one");
        walk.Type("New name", "Rain on the hut");
        walk.Show(BelowTabs, "Save as a new one", "New name", "Save the new one");
        walk.Click("Save the new one");
    }

    private static void AddPart(Walk walk, int kind, string shownKind, string ready)
    {
        if (!walk.Studio.Hand.CanFind("Kind"))
        {
            walk.Click("Add a part");
        }

        walk.Choose("Kind", kind, shownKind);
        walk.PickReadyPart(ready);
        walk.Click("Add it");
    }
}
