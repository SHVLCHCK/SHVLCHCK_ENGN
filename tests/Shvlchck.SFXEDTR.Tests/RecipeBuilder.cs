// 261229_code
// 261228_documentation
using System.Text;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Builds an effect from the library again, value by value, as a person would who has it on another screen.</summary>
internal sealed class RecipeBuilder(EditorHand hand, EffectFile recipe, JsonObject recipeText)
{
    /// <summary>What each color of the recipe is called in the new effect, because a ready part can have brought the same name along.</summary>
    private readonly Dictionary<string, string> namedColors = new(StringComparer.Ordinal);

    /// <summary>Builds all parts of the recipe, and then its controls and the names of its colors.</summary>
    /// <param name="readyParts">What each part begins with: the id in the recipe and the name of the ready part.</param>
    public void Build(IReadOnlyDictionary<string, string> readyParts)
    {
        foreach (JsonObject part in recipeText["parts"]!.AsArray().OfType<JsonObject>())
        {
            BuildPart(part, readyParts[GetId(part)]);
        }

        BuildControls();
        DescribeEffect();
    }

    private void BuildControls()
    {
        hand.GoTo(EditingWay.Simple);

        // A new one comes after the others, so what is looked for is always the last one.
        foreach (EffectControl control in recipe.Controls!)
        {
            hand.Choose("New control for", 1 + FindPlace(control.Changes[0]));
            hand.TypeLast("Name", control.Name);
            hand.TypeLast("What it does", control.About);

            foreach (string change in control.Changes.Skip(1))
            {
                hand.ChooseLast("Also changes", 1 + FindPlace(change));
            }

            if (control.Most is float most)
            {
                hand.TypeLast("Goes up to number", EditorHand.Write(most));
            }
        }
    }

    /// <summary>Says where a game puts it and how high it is, so that the view shows all of it.</summary>
    private void DescribeEffect()
    {
        hand.Type("What the effect is", recipe.About);
        hand.Choose("A game puts it", (int)recipe.Spot!);
        hand.Type("How high it is", EditorHand.Write(recipe.Height!.Value));
    }

    private int FindPlace(string place)
    {
        return EffectNumber.List(hand.Document.History.Current, hand.File.Style)
            .Where(number => number.Amount is not { From: 0f, To: 0f }).ToList().FindIndex(number => number.Place == place);
    }

    private static string GetId(JsonObject part)
    {
        return part["id"]!.GetValue<string>();
    }

    private JsonObject Current(string id)
    {
        return JsonNode.Parse(hand.Document.History.Current)!["parts"]!.AsArray().OfType<JsonObject>().First(part => GetId(part) == id);
    }

    private void BuildPart(JsonObject wanted, string ready)
    {
        string id = GetId(wanted);
        hand.AddPart(ready);
        hand.Type("Name", ValueNames.MakeReadable(id));
        Assert.Equal(id, hand.Document.ChosenPart);

        if (!hand.CanFind("Add a value"))
        {
            hand.Click("Show everything");
        }

        if (wanted["behind"]?.GetValue<string>() is string carrier)
        {
            IReadOnlyList<string> carriers = PartEdits.FindPossibleCarriers(hand.File.Parts!, id);
            hand.Choose("Behind", 1 + carriers.ToList().IndexOf(carrier));
        }

        if (Current(id)[EffectPart.KindName]!.GetValue<string>() is "particles" or "puffs" or "pieces")
        {
            hand.Choose("They come", wanted["perSecond"] is null ? wanted["seconds"] is null ? 0 : 1 : wanted["seconds"] is null ? 3 : 2);
        }

        AddMissing(id, wanted);
        RemoveOthers(id, wanted);

        // What decides how others are read comes first, such as a form.
        foreach ((string name, JsonNode? value) in wanted.OrderBy(value => value.Key == "form" ? 0 : 1))
        {
            if (PartValues.IsColor(name))
            {
                SetColor(id, name, value!.GetValue<string>());
            }
            else if (name is not ("id" or "kind" or "behind") && !JsonNode.DeepEquals(Current(id)[name], value))
            {
                SetValue(id, name, value!);
            }
        }
    }

    private void AddMissing(string id, JsonObject wanted)
    {
        foreach (string name in wanted.Select(value => value.Key))
        {
            JsonObject current = Current(id);
            string[] missing = [.. PartValues.List(current).Select(value => value.Name).Where(value => PartValues.CanAdd(current, value, isBurstTarget: false))];

            if (missing.Contains(name))
            {
                hand.Choose("Add a value", 1 + Array.IndexOf(missing, name));
            }
        }
    }

    private void RemoveOthers(string id, JsonObject wanted)
    {
        foreach (string name in Current(id).Select(value => value.Key).ToArray())
        {
            JsonObject current = Current(id);

            if (wanted[name] is not null || current[name] is null || !PartValues.CanRemove(current, name, isBurstTarget: false))
            {
                continue;
            }

            if (IsNumber(id, name))
            {
                Open(name);
                hand.Click("Remove this value");
            }
            else
            {
                string[] removable =
                [
                    .. PartValues.List(current).Select(value => value.Name)
                        .Where(value => !IsNumber(id, value) && PartValues.CanRemove(current, value, isBurstTarget: false)),
                ];
                hand.Choose("Remove a value", 1 + Array.IndexOf(removable, name));
            }
        }
    }

    private bool IsNumber(string id, string name)
    {
        return EffectNumber.List(hand.Document.History.Current, hand.File.Style).Any(number => number.Place == $"{id}.{name}");
    }

    /// <summary>Opens the choices of a number, unless they are open already.</summary>
    private void Open(string name)
    {
        string shownName = ValueNames.Describe(name);

        // The choices stand below their number, so a number whose choices are open has them after its name.
        hand.Click(shownName);

        if (!hand.CanFind("Keep it in variations"))
        {
            hand.Click(shownName);
        }
    }

    private void Close(string name)
    {
        if (hand.CanFind("Keep it in variations"))
        {
            hand.Click(ValueNames.Describe(name));
        }
    }

    private void SetValue(string id, string name, JsonNode value)
    {
        string text = value.ToJsonString();
        EffectPart typed = recipe.Parts!.First(part => part.Id == id);

        if (text is "true" or "false")
        {
            hand.Click(ValueNames.Describe(name));
        }
        else if (EffectNumber.List(recipeText.ToJsonString(), recipe.Style).FirstOrDefault(number => number.Place == $"{typed.Id}.{name}") is EffectNumber number)
        {
            SetAmount(id, name, number.Amount);
        }
        else
        {
            PartValue shape = PartValues.List(Current(id)).First(found => found.Name == name);
            IReadOnlyList<string> choices = name == "file" ? hand.SoundNames : shape.Choices!;
            hand.Choose(ValueNames.Describe(name), choices.ToList().IndexOf(value.GetValue<string>()));
        }
    }

    private void SetAmount(string id, string name, Amount wanted)
    {
        if (name == "start")
        {
            hand.SetNumber(name, wanted.From);
            return;
        }

        Amount before = EffectNumber.List(hand.Document.History.Current, hand.File.Style).First(number => number.Place == $"{id}.{name}").Amount;

        if (before.IsRange != wanted.IsRange || before.Curve != wanted.Curve)
        {
            Open(name);

            if (before.IsRange != wanted.IsRange)
            {
                hand.Choose("It is", wanted.IsRange ? 1 : 0);
            }

            if (before.Curve != wanted.Curve)
            {
                hand.Choose("Over time", wanted.Curve is null ? 0 : 1 + LibraryValues.UsualCurves.Keys.ToList().IndexOf(wanted.Curve));
            }

            Close(name);
        }

        hand.SetNumber(name, wanted.From, wanted.IsRange ? wanted.To : null);
    }

    /// <summary>Gives a part a color that another one has already, or a new one with the right name.</summary>
    private void SetColor(string id, string value, string color)
    {
        string shownName = ValueNames.Describe(value);
        string[] colors = [.. hand.File.Colors.Keys];

        if (namedColors.TryGetValue(color, out string? known))
        {
            hand.Choose(shownName, Array.IndexOf(colors, known));
            return;
        }

        hand.Choose(shownName, colors.Length);
        string created = hand.File.Colors.Keys.Except(colors).Single();
        hand.SetColor($"##{value} color", recipeText["colors"]![color]!.GetValue<string>());
        hand.NameColor(created, ValueNames.MakeReadable(color));
        namedColors.Add(color, Current(id)[value]!.GetValue<string>());
    }
}
