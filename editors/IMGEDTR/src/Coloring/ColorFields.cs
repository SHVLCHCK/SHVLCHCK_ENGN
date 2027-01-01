// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The fields with the colors of a picture. Each changes all tones of a color, and its tones can be opened for changing only one.</summary>
internal static class ColorFields
{
    private const float TonesWidth = 62f;
    private const float ToneIndent = 16f;

    public static void Show(ToolScreen screen, ColorDraft draft)
    {
        for (int index = 0; index < draft.Colors.Groups.Count; index++)
        {
            screen.BeginNames(index);
            ShowGroup(screen, draft, draft.Colors.Groups[index]);
            screen.EndNames();
        }
    }

    private static void ShowGroup(ToolScreen screen, ColorDraft draft, ColorGroup group)
    {
        Color color = group.Color;
        bool hasTones = group.Tones.Count > 1;

        if (hasTones)
        {
            screen.LeaveRoomRight(TonesWidth);
        }

        if (screen.ColorField(group.Name, ref color))
        {
            draft.History.Change(group.Name, draft.Colors.With(group.WithColor(color)));
        }

        if (!hasTones)
        {
            return;
        }

        screen.Hint("Changes all tones of this color together, so that light and shade stay.");
        bool isOpen = draft.OpenGroups.Contains(group.Path);
        screen.SameLine();
        screen.SetNextWidth(TonesWidth);

        if (screen.ToggleButton("Tones", ref isOpen))
        {
            _ = isOpen ? draft.OpenGroups.Add(group.Path) : draft.OpenGroups.Remove(group.Path);
        }

        screen.Hint("Shows its tones, from dark to light, to change only one of them.");

        if (isOpen)
        {
            ShowTones(screen, draft, group);
        }
    }

    private static void ShowTones(ToolScreen screen, ColorDraft draft, ColorGroup group)
    {
        for (int index = 0; index < group.Tones.Count; index++)
        {
            ColorTone tone = group.Tones[index];
            Color color = tone.Color;
            screen.Indent(ToneIndent);

            if (screen.ColorField(tone.Name, ref color))
            {
                draft.History.Change($"{group.Name}: {tone.Name}", draft.Colors.With(group.WithTone(index, color)));
            }
        }
    }
}
