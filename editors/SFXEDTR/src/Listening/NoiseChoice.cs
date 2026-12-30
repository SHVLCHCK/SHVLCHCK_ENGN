// 261229_code
// 261229_documentation
using Shvlchck.Effects;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Lets somebody choose what makes the noise in the house with the rooms: the effect itself, or any sound of the library that is made.</summary>
internal sealed class NoiseChoice(EffectLibrary library, RoomsEntry entry)
{
    private const string ItselfName = "This sound";

    /// <summary>What can be chosen. Null is the effect itself.</summary>
    private ShelfEffect?[] noises = [];
    private string[] names = [];
    private int chosen;
    private bool hasOwnSound;

    /// <summary>The name of the noise that is chosen.</summary>
    public string? ChosenName => chosen < names.Length ? names[chosen] : null;

    /// <summary>Goes back to the usual noise, because another effect was opened.</summary>
    public void Begin(EffectFile file)
    {
        hasOwnSound = file.Sound is not null;
        List(hasOwnSound ? null : file.Room is not null ? entry.UsualNoiseInRoom : entry.UsualNoiseOfFilter);
    }

    /// <summary>Reads the library again, and keeps what was chosen when it is still there.</summary>
    public void Forget()
    {
        List(chosen < noises.Length ? noises[chosen]?.Name : null);
    }

    /// <summary>Lets the chosen noise be heard in a house.</summary>
    public void GiveTo(RoomsScene? rooms)
    {
        ShelfEffect? noise = chosen < noises.Length ? noises[chosen] : null;
        rooms?.ChooseNoise(noise is null ? null : EffectText.Adjust(noise.Contents, noise.File.Style));
    }

    public void Show(ToolScreen screen, RoomsScene rooms)
    {
        if (screen.Choice("Noise", names, ref chosen))
        {
            GiveTo(rooms);
        }

        screen.Hint("What is heard in the rooms. Drag it and the listener in the view, also through the doors. It changes only this view.");
    }

    private void List(string? wanted)
    {
        noises =
        [
            .. hasOwnSound ? (ShelfEffect?[])[null] : [],
            .. library.Effects.Where(effect => effect.File is { IsOnlyHeard: true, Sound: not null })
                .OrderBy(effect => effect.File.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
        names = [.. noises.Select(noise => noise?.File.Name ?? ItselfName)];
        chosen = Math.Max(0, Array.FindIndex(noises, noise => noise?.Name == wanted));
    }
}
