// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>A look of the whole picture, from the file of an effect, such as an old TV or rain on the lens. It can come and go softly.</summary>
/// <remarks>
/// Call <see cref="Step"/> in every step, and <see cref="Use(Frame)"/> for every picture. To use several at once, give all of them to
/// <see cref="Use(Frame, ReadOnlySpan{EffectScreen})"/>. <see cref="PictureLooks"/> explains in which order the picture goes through them.
/// </remarks>
public sealed class EffectScreen
{
    private readonly ScreenValues values;
    private readonly Color color;

    /// <summary>What the frame gets. The first one of several has the others in it too.</summary>
    private readonly PictureLooks looks = new();
    private readonly float strength;
    private readonly float growSeconds;
    private bool isWanted = true;
    private float seconds;
    private float previousSeconds;
    private float grown = 1f;
    private float previouslyGrown = 1f;

    internal EffectScreen(EffectFile file)
    {
        values = file.Screen!;
        Name = file.Name;
        strength = Math.Clamp((values.Strength ?? 1f) * (file.Strength ?? 1f), 0f, 1f);
        growSeconds = values.GrowSeconds ?? 0f;
        color = values.Color is string name ? file.Colors[name] : FindUsualColor(values.Form);
    }

    /// <summary>Gets the name that people read.</summary>
    public string Name { get; }

    /// <summary>Gets which look it is.</summary>
    public ScreenForm Form => values.Form;

    /// <summary>
    /// Gets or sets how much of it the game wants, from 0 for nothing to 1 for what the file says. Danger can follow the life of a player this way.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float Share
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Share));
            field = value;
        }
    } = 1f;

    /// <summary>
    /// Gets or sets whether it is calm: a broken signal and color fringes keep only <see cref="CalmShare"/> of their strength, danger does not beat,
    /// and an old film stands still.
    /// </summary>
    /// <remarks>Connect it to the same setting as <see cref="EffectPlayer.IsCalm"/>.</remarks>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets how much is left of a broken signal and color fringes while it is calm, from 0 to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not a number from 0 to 1.
    /// </exception>
    public float CalmShare
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(CalmShare));
            field = value;
        }
    } = 0.2f;

    /// <summary>Gets whether something of it is seen at the moment.</summary>
    public bool IsVisible => grown > 0f && Share > 0f && strength > 0f;

    /// <summary>Reads a look of the screen from a file of the game.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The name of the file, such as <c>effects/old-tv.json</c>.</param>
    /// <returns>The look. It is there from the beginning. Call <see cref="HideAtOnce"/> when it should come later.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing, has mistakes or is no look of the screen.
    /// </exception>
    public static EffectScreen Load(GameData data, string fileName)
    {
        EffectFile file = EffectReader.Read(data, fileName, style: null);
        return file.Screen is null ? throw EffectFamilies.CreateError(data, fileName, file) : new EffectScreen(file);
    }

    /// <summary>Lets it come. It needs as long as the file says.</summary>
    public void Show()
    {
        isWanted = true;
    }

    /// <summary>Lets it go. It needs as long as the file says.</summary>
    public void Hide()
    {
        isWanted = false;
    }

    /// <summary>Takes it away at once, such as before it comes for the first time.</summary>
    public void HideAtOnce()
    {
        isWanted = false;
        grown = 0f;
        previouslyGrown = 0f;
    }

    /// <summary>Lets time go by. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        previousSeconds = seconds;
        seconds += stepSeconds;
        previouslyGrown = grown;
        float change = growSeconds > 0f ? stepSeconds / growSeconds : 1f;
        grown = Math.Clamp(grown + (isWanted ? change : -change), 0f, 1f);
    }

    /// <summary>Uses only this look for a picture.</summary>
    /// <param name="frame">The picture.</param>
    public void Use(Frame frame)
    {
        Use(frame, [this]);
    }

    /// <summary>Uses several looks at once for a picture. Their order makes no difference. Of two with the same form, the last one counts.</summary>
    /// <remarks>Texts and menus change too when one of the looks that are seen wants it.</remarks>
    /// <param name="frame">The picture.</param>
    /// <param name="screens">The looks.</param>
    public static void Use(Frame frame, params ReadOnlySpan<EffectScreen> screens)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (screens.IsEmpty)
        {
            return;
        }

        PictureLooks together = screens[0].looks;
        Clear(together);
        together.Seconds = float.Lerp(screens[0].previousSeconds, screens[0].seconds, frame.Blend);

        foreach (EffectScreen screen in screens)
        {
            screen.AddTo(together, frame.Blend);
        }

        frame.UseLooks(together);
    }

    private static void Clear(PictureLooks looks)
    {
        looks.Rain = null;
        looks.Frost = null;
        looks.Fisheye = null;
        looks.Fringes = null;
        looks.BigPixels = null;
        looks.NightVision = null;
        looks.Danger = null;
        looks.Film = null;
        looks.Signal = null;
        looks.Tv = null;
        looks.CoverScreen = false;
    }

    private void AddTo(PictureLooks together, float blend)
    {
        float seen = strength * Share * float.Lerp(previouslyGrown, grown, blend);

        if (seen <= 0f)
        {
            return;
        }

        float softened = IsCalm ? seen * CalmShare : seen;
        together.CoverScreen |= values.CoversTexts ?? false;

        switch (values.Form)
        {
            case ScreenForm.Tv:
                together.Tv = CreateTv(seen);
                break;
            case ScreenForm.Signal:
                BrokenSignal signal = new(softened);
                together.Signal = signal with
                {
                    Slip = values.Slip ?? signal.Slip,
                    Fringes = values.Fringes ?? signal.Fringes,
                    Blocks = values.Blocks ?? signal.Blocks,
                };
                break;
            case ScreenForm.Film:
                together.Film = CreateFilm(seen);
                break;
            case ScreenForm.Fringes:
                together.Fringes = new ColorFringes(softened) { InMiddle = values.InMiddle ?? 0f };
                break;
            case ScreenForm.Danger:
                together.Danger = CreateDanger(seen);
                break;
            case ScreenForm.NightVision:
                NightVision night = new(seen);
                together.NightVision = night with
                {
                    Color = color,
                    Grain = values.Grain ?? night.Grain,
                    Boost = values.Boost ?? night.Boost,
                    Glasses = values.Glasses ?? night.Glasses,
                };
                break;
            case ScreenForm.Fisheye:
                together.Fisheye = new FisheyeLens(seen);
                break;
            case ScreenForm.BigPixels:
                BigPixels pixels = new(seen);
                together.BigPixels = pixels with { Height = values.Rows ?? pixels.Height, ColorSteps = values.ColorSteps ?? 0 };
                break;
            case ScreenForm.Rain:
                RainOnLens rain = new(seen);
                together.Rain = rain with
                {
                    Size = values.DropSize ?? rain.Size,
                    Speed = values.DropSpeed ?? rain.Speed,
                    Mist = values.Mist ?? rain.Mist,
                };
                break;
            default:
                FrostOnLens frost = new(seen);
                together.Frost = frost with
                {
                    Color = color,
                    Needles = values.Needles ?? frost.Needles,
                    Thickness = values.Thickness ?? frost.Thickness,
                };
                break;
        }
    }

    private OldTv CreateTv(float seen)
    {
        OldTv usual = new(seen);
        return usual with
        {
            Curve = values.Curve ?? usual.Curve,
            Lines = values.Lines ?? usual.Lines,
            LineCount = values.LineCount ?? usual.LineCount,
            Softness = values.Softness ?? usual.Softness,
            Stripes = values.Stripes ?? usual.Stripes,
            DarkEdge = values.DarkEdge ?? usual.DarkEdge,
            Band = values.Band ?? usual.Band,
        };
    }

    private OldFilm CreateFilm(float seen)
    {
        OldFilm usual = new(seen);
        return usual with
        {
            Color = color,
            Grain = values.Grain ?? usual.Grain,
            Scratches = values.Scratches ?? usual.Scratches,
            Unrest = IsCalm ? 0f : values.Unrest ?? usual.Unrest,
            DarkEdge = values.DarkEdge ?? usual.DarkEdge,
        };
    }

    private DangerAtEdges CreateDanger(float seen)
    {
        DangerAtEdges usual = new(seen);
        return usual with
        {
            Color = color,
            Reach = values.Reach ?? usual.Reach,
            Roughness = values.Ragged ?? usual.Roughness,
            Beats = values.Beats ?? usual.Beats,
            BeatStrength = IsCalm ? 0f : values.BeatStrength ?? usual.BeatStrength,
        };
    }

    private static Color FindUsualColor(ScreenForm form)
    {
        return form switch
        {
            ScreenForm.Film => new OldFilm(1f).Color,
            ScreenForm.Danger => new DangerAtEdges(1f).Color,
            ScreenForm.NightVision => new NightVision(1f).Color,
            _ => new FrostOnLens(1f).Color,
        };
    }
}
