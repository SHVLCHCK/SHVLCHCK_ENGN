// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Shows every scene and some effects by itself, one after another, until somebody presses a key or clicks.</summary>
internal sealed class Tour(EffectLibrary library, Backdrops backdrops, GameDevices devices, ChosenControls controls, GameData data)
{
    private readonly StagePicture picture = new(devices.Graphics);
    private readonly HeardSounds sounds = new(devices.Mixer, library);
    private TourFile? file;
    private IReadOnlyList<SceneInFile> scenes = [];
    private EffectStage? stage;
    private int stop = -1;
    private float seconds;
    private float secondsOfStop;
    private string title = "";

    public bool IsRunning => stop >= 0;

    /// <summary>The place in the tour, from 0, or -1 while it does not run.</summary>
    public int Stop => stop;

    /// <summary>How many places it has.</summary>
    public int StopCount => scenes.Count + (file?.Effects.Count ?? 0);

    /// <summary>The name of what is shown.</summary>
    public string Title => title;

    /// <summary>The stage, or null while it does not run.</summary>
    public EffectStage? Stage => IsRunning ? stage : null;

    public void Start()
    {
        file = library.ReadTour();
        scenes = SceneLibrary.Read(data);
        stage = new EffectStage(backdrops, devices.Graphics);
        ShowStop(0);
    }

    /// <summary>Ends the tour.</summary>
    public void End()
    {
        stop = -1;
        sounds.Silence();
        devices.Vibration.Stop();
        stage = null;
    }

    /// <summary>Goes on, and ends when somebody presses a key or clicks.</summary>
    public void Step(StepTime time, InputState input)
    {
        if (!IsRunning)
        {
            return;
        }

        if (input.PressedControl is not null)
        {
            End();
            return;
        }

        controls.ListenInNextStep();
        seconds += time.StepSeconds;

        if (seconds >= secondsOfStop)
        {
            if (stop + 1 >= StopCount)
            {
                End();
                return;
            }

            ShowStop(stop + 1);
        }

        EditorMemory memory = library.Memory;
        stage!.IsCalm = memory.IsCalm;
        stage.Vibration = memory.Vibrates ? devices.Vibration : null;
        stage.Step(speed: 1f);
        sounds.Step(memory.HasSound ? stage : null);
    }

    /// <summary>Describes the whole window.</summary>
    public void Show(ToolScreen screen)
    {
        ScreenArea area = screen.BeginArea("tour", AreaSide.Rest, options: AreaOptions.SeeThrough | AreaOptions.NoPadding);
        picture.Show(screen, area);
        float distance = screen.Style.Sizes.Spacing * screen.Scale;
        string text = $"{title}   {stop + 1} of {StopCount}   Press any key or click to stop.";
        System.Numerics.Vector2 size = screen.MeasureText(text);
        System.Numerics.Vector2 place = new(area.Left + distance, area.Bottom - size.Y - distance);
        screen.PaintBox(
            new ScreenArea(place.X - (distance / 2f), place.Y - (distance / 4f), size.X + distance, size.Y + (distance / 2f)),
            screen.Style.Colors.Shade,
            hasRoundCorners: true);
        screen.PaintText(text, place);
        screen.EndArea();
    }

    public void Draw(float blend)
    {
        if (IsRunning)
        {
            picture.Draw(stage!, blend);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("stop", stop);
        state.Add("title", title);
    }

    private void ShowStop(int index)
    {
        stop = index;
        seconds = 0f;
        sounds.Silence();

        if (index < scenes.Count)
        {
            EffectSceneFile scene = scenes[index].Scene;
            title = scene.Name;
            secondsOfStop = file!.SceneSeconds;
            stage!.ShowScene(SceneShow.Create(scene, library, style => stage.FitStyle(style, scene.Backdrop)));
            return;
        }

        ShelfEffect effect = library.Find(file!.Effects[index - scenes.Count])!;
        EffectFile adjusted = EffectText.Adjust(effect.Contents, effect.File.Style);
        title = effect.File.Name;
        secondsOfStop = file.EffectSeconds;
        stage!.Show(adjusted, ArtStyle.Get(effect.File.Style), EffectStage.FindBackdrops(adjusted)[0]);
    }
}
