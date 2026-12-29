// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The scenes: several effects of the library that play together.</summary>
internal sealed class ScenesPage
{
    private readonly EffectLibrary library;
    private readonly EditorFile file;
    private readonly Backdrops backdrops;
    private readonly GameDevices devices;
    private readonly StagePicture picture;
    private readonly HeardSounds sounds;
    private IReadOnlyList<SceneInFile> scenes = [];
    private IReadOnlyList<ShelfEffect> effects = [];
    private string problem = "";
    private EffectStage? stage;
    private int chosen;
    private int shown = -1;

    public ScenesPage(EffectLibrary library, EditorFile file, Backdrops backdrops, GameDevices devices, GameData data)
    {
        this.library = library;
        this.file = file;
        this.backdrops = backdrops;
        this.devices = devices;
        picture = new StagePicture(devices.Graphics);
        sounds = new HeardSounds(devices.Mixer, library);
        Reload(data);
    }

    public IReadOnlyList<SceneInFile> Scenes => scenes;

    /// <summary>The stage, or null before a scene was shown.</summary>
    public EffectStage? Stage => stage;

    public HeardSounds Sounds => sounds;

    /// <summary>Where the scene is seen, in pixels.</summary>
    public ScreenArea ViewArea { get; private set; }

    /// <summary>Whether somebody asked for the tour in this step.</summary>
    public bool WantsTour { get; set; }

    public void Reload(GameData data)
    {
        scenes = SceneLibrary.Read(data);
        chosen = Math.Clamp(chosen, 0, Math.Max(0, scenes.Count - 1));
        shown = -1;
        sounds.Forget();
    }

    /// <summary>Chooses a scene, by its place in the list.</summary>
    public void Choose(int scene)
    {
        chosen = Math.Clamp(scene, 0, scenes.Count - 1);
    }

    /// <summary>Describes the page.</summary>
    /// <returns>The effect that somebody wants to open, or null.</returns>
    public ShelfEffect? Show(ToolScreen screen)
    {
        ShelfEffect? opened = ShowList(screen);

        ScreenArea area = screen.BeginArea("scene view", AreaSide.Rest, options: AreaOptions.SeeThrough | AreaOptions.NoPadding);
        ViewArea = area;
        picture.Show(screen, area);
        screen.EndArea();
        return opened;
    }

    /// <summary>Goes on with the scene that is chosen, and lets it be heard.</summary>
    public void Step()
    {
        if (scenes.Count == 0)
        {
            return;
        }

        if (shown != chosen)
        {
            ShowChosen();
        }

        if (stage is null)
        {
            return;
        }

        EditorMemory memory = library.Memory;
        stage.IsCalm = memory.IsCalm;
        stage.Vibration = memory.Vibrates ? devices.Vibration : null;
        stage.Step(speed: 1f);
        sounds.Step(memory.HasSound ? stage : null);
    }

    public void Draw(float blend)
    {
        if (stage is not null)
        {
            picture.Draw(stage, blend);
        }
    }

    public void Silence()
    {
        sounds.Silence();
    }

    public void ReportState(GameState state)
    {
        state.Add("scene", scenes.Count > 0 ? scenes[chosen].Scene.Name : "");
        state.Add("effects", string.Join(", ", effects.Select(effect => effect.File.Name)));
        state.Add("problem", problem);
        state.Add("seconds", stage?.Seconds ?? 0f);
        state.Add("things", stage?.ThingCount ?? 0);
        state.Add("sounds", sounds.SceneSoundCount);
    }

    private ShelfEffect? ShowList(ToolScreen screen)
    {
        ShelfEffect? opened = null;
        screen.BeginArea("scene list", AreaSide.Left, file.ControlsWidth, file.LeastAreaWidth);
        screen.Heading("Scenes");

        for (int index = 0; index < scenes.Count; index++)
        {
            if (screen.Button($"{(index == chosen ? "> " : "")}{scenes[index].Scene.Name}##scene {index}"))
            {
                chosen = index;
            }
        }

        if (screen.Button("From the beginning"))
        {
            shown = -1;
        }

        screen.SameLine();

        if (screen.Button("Play the tour"))
        {
            WantsTour = true;
        }

        screen.Hint("Shows every scene and one effect of each theme. Any key or click ends it.");

        if (scenes.Count > 0)
        {
            screen.Text(scenes[chosen].Scene.About);
            screen.Heading("In this scene");

            foreach (ShelfEffect effect in effects)
            {
                if (screen.Button($"{effect.File.Name}##in scene {effect.Name}"))
                {
                    opened = effect;
                }

                screen.Hint($"Opens this effect. {effect.File.About}");
            }
        }

        if (problem.Length > 0)
        {
            screen.Note(problem);
        }

        ShowSwitches(screen);
        screen.EndArea();
        return opened;
    }

    private void ShowSwitches(ToolScreen screen)
    {
        EditorMemory memory = library.Memory;
        bool isCalm = memory.IsCalm;
        bool hasSound = memory.HasSound;
        bool hasVibration = memory.Vibrates;

        if (screen.CheckBox("Calm##scene", ref isCalm))
        {
            library.Remember(memory with { IsCalm = isCalm });
        }

        screen.SameLine();

        if (screen.CheckBox("Sound##scene", ref hasSound))
        {
            library.Remember(library.Memory with { HasSound = hasSound });
        }

        screen.SameLine();

        if (screen.CheckBox("Vibration##scene", ref hasVibration))
        {
            library.Remember(library.Memory with { HasVibration = hasVibration });
        }
    }

    private void ShowChosen()
    {
        shown = chosen;
        EffectSceneFile scene = scenes[chosen].Scene;
        IReadOnlyList<string> problems = SceneLibrary.FindProblems(scene, library);
        problem = string.Join(" ", problems);
        effects = [.. scene.Effects.Select(entry => library.Find(entry.Effect)).OfType<ShelfEffect>().Distinct()];
        sounds.Silence();

        if (problems.Count > 0)
        {
            stage = null;
            return;
        }

        stage ??= new EffectStage(backdrops, devices.Graphics);
        stage.ShowScene(SceneShow.Create(scene, library, style => stage.FitStyle(style, scene.Backdrop)));
    }
}
