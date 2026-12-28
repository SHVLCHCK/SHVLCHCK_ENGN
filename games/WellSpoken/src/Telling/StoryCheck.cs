// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>Something wrong in a file.</summary>
/// <param name="File">The name of the file.</param>
/// <param name="Text">Where it is, what is wrong and how to correct it.</param>
internal readonly record struct StoryMistake(string File, string Text);

/// <summary>
/// Finds the mistakes in the scenes that neither a schema nor the engine's conversations can find, such as an unknown name or a text that is
/// too long. It looks at each line on its own. <see cref="StoryExplorer"/> finds what depends on the way there.
/// </summary>
/// <param name="data">The data of the game, for finding the line of a mistake.</param>
/// <param name="files">What was read from it.</param>
/// <param name="font">The font of the box.</param>
internal sealed class StoryCheck(GameData data, GameFiles files, Font font)
{
    /// <summary>Finds all mistakes.</summary>
    public IEnumerable<StoryMistake> FindMistakes()
    {
        HashSet<string> facts = [.. files.Story.Rules.Select(rule => rule.Sets)];
        facts.UnionWith(files.Story.Scenes.Values.SelectMany(scene => scene.File.Parts.Values).SelectMany(part => part.Sets ?? []));
        facts.UnionWith(JarForLater.GetFoundFacts(facts));

        return Describe(CastFile.FileName, FindMistakesInCast())
            .Concat(Describe(FacesFile.FileName, FindMistakesInFaces()))
            .Concat(Describe(PlacesFile.FileName, FindMistakesInPlaces(facts)))
            .Concat(Describe(StageFile.FileName, [("titlePlace", FindUnknown(files.Stage.TitlePlace, files.Places.Places.Keys, "place"))]))
            .Concat(Describe(MenusFile.FileName, FindMistakesInEndings().Concat(FindMistakesInMenus())))
            .Concat(Describe(SoundsFile.FileName, FindMistakesInSounds()))
            .Concat(Describe(JarsFile.FileName, FindMistakesInHelp()))
            .Concat(files.Story.Scenes.Values.SelectMany(
                scene => Describe(scene.FileName, FindMistakesInWays(scene, facts).Concat(FindMistakesInLines(scene.File)))));
    }

    private static string? FindUnknown(string? name, IEnumerable<string> names, string kind)
    {
        return name is null || names.Contains(name, StringComparer.Ordinal)
            ? null
            : $"There is no {kind} '{name}'. Correct the name, or add it. These exist: {string.Join(", ", names.Order(StringComparer.Ordinal))}.";
    }

    private IEnumerable<StoryMistake> Describe(string fileName, IEnumerable<(string Path, string? Problem)> problems)
    {
        byte[] contents = data.ReadBytes(fileName);
        return problems
            .Where(problem => problem.Problem is not null)
            .Select(problem => new StoryMistake(fileName, $"{JsonPlaceFinder.FindValue(contents, problem.Path)}: {problem.Problem}"));
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInCast()
    {
        foreach ((string name, CastMember member) in files.Cast.People)
        {
            yield return ($"people.{name}", FindUnknown(name, files.Bank.VoiceNames, "voice"));
            yield return ($"people.{name}.echo", FindUnknown(member.Echo, files.Sounds.Echoes.Keys, "echo"));

            if (member.Person is null == member.Jar is null)
            {
                yield return ($"people.{name}", "Everybody needs either 'person' or 'jar', and not both. Remove one of them, or add the "
                    + "missing one.");
            }

            if (member.Jar is not null)
            {
                yield return ($"people.{name}.jar", FindUnknown(name, files.Scenery.Jars.Keys, "painted jar"));
            }
        }
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInFaces()
    {
        foreach (string feeling in files.Feelings.Feelings.Keys.Where(feeling => !files.Faces.Feelings.ContainsKey(feeling)))
        {
            yield return ("feelings", $"The feeling '{feeling}' of the voices has no face. Add one with this name.");
        }

        foreach ((string name, OwnFaces own) in files.Faces.People)
        {
            yield return ($"people.{name}", FindUnknown(name, files.Cast.People.Keys, "person"));

            foreach (string feeling in own.Feelings?.Keys ?? [])
            {
                string? problem = FindUnknown(feeling, files.Faces.Feelings.Keys, "feeling for everybody with the name");
                yield return ($"people.{name}.feelings.{feeling}", problem);
            }
        }
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInPlaces(HashSet<string> facts)
    {
        foreach ((string name, StoryPlace place) in files.Places.Places)
        {
            string path = $"places.{name}";
            yield return ($"{path}.echo", FindUnknown(place.Echo, files.Sounds.Echoes.Keys, "echo"));
            yield return ($"{path}.picture", FindUnknown(place.Picture, files.Scenery.Pictures.Keys, "painted place"));
            yield return ($"{path}.light", FindUnknown(place.Light, files.Places.Lights.Keys, "light"));

            yield return ($"{path}.sound", FindUnknown(place.Sound, files.Sounds.Sounds.Keys, "sound"));
            yield return ($"{path}.steps", FindUnknown(place.Steps, files.Sounds.Sounds.Keys, "sound"));

            foreach (string air in place.Air ?? [])
            {
                yield return ($"{path}.air", FindUnknown(air, files.Places.Air.Keys, "air"));
            }

            foreach ((int index, ThingOnPlace thing) in (place.Things ?? []).Index())
            {
                yield return ($"{path}.things[{index}]", FindMistakeInThing(place, thing));
            }

            foreach ((int index, PlaceInstead other) in (place.Instead ?? []).Index())
            {
                yield return ($"{path}.instead[{index}]", FindMistakeInInstead(place, other, facts));
            }
        }
    }

    private string? FindMistakeInThing(StoryPlace place, ThingOnPlace thing)
    {
        string[] things = [.. files.Scenery.Things.Where(painted => painted.Value.Picture == place.Picture).Select(painted => painted.Key)];
        return FindUnknown(thing.Thing, things, $"thing for the picture '{place.Picture}' with the name");
    }

    private string? FindMistakeInInstead(StoryPlace place, PlaceInstead other, HashSet<string> facts)
    {
        return FindUnknown(other.Place, files.Places.Places.Keys, "place")
            ?? other.Needs.Select(fact => FindUnknown(fact, facts, "fact")).FirstOrDefault(problem => problem is not null)
            ?? (files.Places.Places[other.Place].Echo == place.Echo
                ? null
                : $"'{other.Place}' has another echo, so voices would sound wrong there. Give both the same one.");
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInEndings()
    {
        string[] endings = [.. files.Story.Scenes.Values.Select(scene => scene.File.Ending).OfType<string>().Distinct(StringComparer.Ordinal)];

        foreach (string name in files.Menus.Ended.Keys)
        {
            yield return ($"ended.{name}", FindUnknown(name, endings, "ending"));
        }

        foreach (string ending in endings.Where(ending => !files.Menus.Ended.ContainsKey(ending)))
        {
            yield return ("ended", $"The ending '{ending}' has no screen. Add one with this name.");
        }
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInWays(StoryScene scene, HashSet<string> facts)
    {
        if (scene.File.Next is null == scene.File.Ending is null)
        {
            yield return ("title", "The scene needs either 'next' or 'ending', and not both. Give it the scenes that follow, or the name of "
                + "the ending when the story is over.");
        }

        IReadOnlyList<SceneWay> ways = scene.File.Next ?? [];

        if (scene.File.Next is not null && !ways.Any(way => way.IsOpenAlways()))
        {
            yield return ("next", "The last way needs neither 'needs' nor 'unless', so that the story always goes on. Add such a way.");
        }

        foreach ((int index, SceneWay way) in ways.Index())
        {
            string path = $"next[{index}]";
            yield return ($"{path}.scene", FindUnknown(way.Scene, files.Story.Scenes.Keys, "scene in story.json with the name"));

            if (way.Scene == scene.FileName)
            {
                yield return ($"{path}.scene", "A scene cannot lead to itself. Lead to a part of it with 'goTo' instead.");
            }

            if (way.IsOpenAlways() && index < ways.Count - 1)
            {
                yield return (path, "This way is always open, so the ones after it are never taken. Make it the last one, or give it a fact.");
            }

            foreach (string fact in (way.Needs ?? []).Concat(way.Unless ?? []).Where(fact => !facts.Contains(fact)))
            {
                yield return (path, $"Nothing ever sets the fact '{fact}'. Correct its name, or let a part of a scene set it with 'sets'.");
            }
        }
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInLines(SceneFile scene)
    {
        foreach ((string name, ScenePart part) in scene.Parts)
        {
            foreach ((int index, SceneLine line) in part.Lines.Index())
            {
                string path = $"parts.{name}.lines[{index}]";
                yield return ($"{path}.who", FindUnknown(line.Who, files.Cast.People.Keys, "person"));
                yield return ($"{path}.voice", FindUnknown(line.Voice, files.Bank.VoiceNames, "voice"));
                yield return ($"{path}.feeling", FindUnknown(line.Feeling, files.Feelings.Feelings.Keys, "feeling"));
                yield return ($"{path}.says", FindTooLong(line.Says));

                foreach ((int number, StageDirection direction) in (line.Before ?? []).Index())
                {
                    foreach ((string key, string? problem) in FindMistakes(direction))
                    {
                        yield return ($"{path}.before[{number}]{key}", problem);
                    }
                }
            }
        }
    }

    private IEnumerable<string> FindJars()
    {
        return files.Cast.People.Where(member => member.Value.Jar is not null).Select(member => member.Key);
    }

    private string? FindTooLong(string says)
    {
        return FindTooLong(says, files.Reading.Box, files.Reading.SaidPage, "")
            ?? FindTooLong(says, files.Reading.LargeBox, files.Reading.LargeSaidPage, " with large words");
    }

    private string? FindTooLong(string says, ConversationStyle box, SaidPageStyle page, string size)
    {
        int lines = box.SplitIntoLines(font, says).Count;
        int most = Math.Min(box.VisibleLines, page.TextLines);
        return lines <= most
            ? null
            : $"The text needs {lines} lines{size}, but only {most} fit into the box. Make it shorter, or make two lines out of it.";
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInMenus()
    {
        foreach ((int index, ChapterName chapter) in files.Menus.Chapters.Items.Index())
        {
            yield return ($"chapters.items[{index}].scene", FindUnknown(chapter.Scene, files.Story.Scenes.Keys, "scene in story.json with the name"));
        }

        yield return ("example.voice", FindUnknown(files.Menus.Example.Voice, files.Bank.VoiceNames, "voice"));
        yield return ("example.echo", FindUnknown(files.Menus.Example.Echo, files.Sounds.Echoes.Keys, "echo"));
    }

    private IEnumerable<(string Path, string? Problem)> FindMistakesInSounds()
    {
        SoundCues cues = files.Sounds.Cues;

        foreach ((string key, string name) in new[] { ("jarArrives", cues.JarArrives), ("waxLoose", cues.WaxLoose), ("waxOff", cues.WaxOff), ("menuMove", cues.MenuMove), ("menuSelect", cues.MenuSelect) })
        {
            yield return ($"cues.{key}", FindUnknown(name, files.Sounds.Sounds.Keys, "sound"));
        }

        yield return ("cues.badger", FindUnknown(cues.Badger, files.Cast.People.Keys, "person"));
    }

    /// <summary>The help for opening a jar has to fit across the picture, in both sizes and for both ways to play.</summary>
    private IEnumerable<(string Path, string? Problem)> FindMistakesInHelp()
    {
        JarOpeningStyle opening = files.Jars.Opening;
        float designWidth = files.Reading.Box.DesignWidth;
        float largest = files.Reading.For(TextSize.Large, TextSpeed.Normal).TextScale;
        IEnumerable<string> closings = files.Cast.People.Values
            .Where(member => member.Jar is not null)
            .Select(member => member.Jar!.Closing ?? opening.UsualClosing)
            .Distinct(StringComparer.Ordinal);

        foreach ((string key, string help) in new[] { ("opening.help", opening.Help), ("opening.gamepadHelp", opening.GamepadHelp) })
        {
            foreach (string closing in closings)
            {
                string words = help.Replace("{closing}", closing, StringComparison.Ordinal);
                Text text = new(font, words) { LineHeight = opening.HelpText.LineHeight * largest };

                if (text.Measure().X + (2f * opening.HelpText.Margin) > designWidth)
                {
                    yield return (key, $"'{words}' is too wide for the picture with large words. Make it shorter.");
                }
            }
        }
    }

    private IEnumerable<(string Key, string? Problem)> FindMistakes(StageDirection direction)
    {
        if (direction.CountVerbs() != 1)
        {
            yield return ("", "A direction needs exactly one of 'enter', 'leave', 'lookAt', 'feels', 'changePlace', 'open', 'seal', 'wait', 'playSound' and "
                + "'playStinger'. "
                + "Make one direction for each thing that happens.");
        }

        if (direction.At is not null && direction.Enter is null)
        {
            yield return (".at", "'at' says where somebody stands who comes in, so it needs 'enter'. Add it, or remove 'at'.");
        }

        if (direction.Who is null != (direction.LookAt ?? direction.Feels) is null)
        {
            yield return ("", "'who' needs 'lookAt' or 'feels', and both of them need 'who': who looks at whom, or who feels what. Add what is "
                + "missing, or remove the other.");
        }

        if (direction.Who is not null && direction.Who == direction.LookAt)
        {
            yield return (".lookAt", "Nobody can look at themselves. Name somebody else.");
        }

        IEnumerable<string> people = files.Cast.People.Keys;
        yield return (".enter", FindUnknown(direction.Enter, people, "person"));
        yield return (".leave", FindUnknown(direction.Leave, people, "person"));
        yield return (".who", FindUnknown(direction.Who, people, "person"));
        yield return (".lookAt", FindUnknown(direction.LookAt, people, "person"));
        yield return (".feels", FindUnknown(direction.Feels, files.Faces.Feelings.Keys, "feeling in faces.json with the name"));
        yield return (".changePlace", FindUnknown(direction.ChangePlace, files.Places.Places.Keys, "place"));
        yield return (".open", FindUnknown(direction.Open, FindJars(), "jar in cast.json with the name"));
        yield return (".seal", FindUnknown(direction.Seal, FindJars(), "jar in cast.json with the name"));
        yield return (".playSound", FindUnknown(direction.PlaySound, files.Sounds.Sounds.Keys, "sound"));
    }
}
