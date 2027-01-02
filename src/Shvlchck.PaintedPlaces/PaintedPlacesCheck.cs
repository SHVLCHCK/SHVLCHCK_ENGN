// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>Finds what does not fit together in a file with painted places, with the names that lead to it in the file.</summary>
/// <param name="file">The file.</param>
/// <param name="sizes">The sizes of all pictures that the file names.</param>
internal sealed class PaintedPlacesCheck(PaintedPlacesFile file, IReadOnlyDictionary<string, (int Width, int Height)> sizes)
{
    private readonly IReadOnlyDictionary<string, PaintedThing> things = file.Things ?? new Dictionary<string, PaintedThing>();
    private readonly IReadOnlyDictionary<string, AirStream> air = file.Air ?? new Dictionary<string, AirStream>();

    public IEnumerable<(string Path, string Message)> FindMistakes()
    {
        IEnumerable<(string Path, string Message)> mistakes = file.Pictures.SelectMany(picture => CheckPicture(picture.Key, picture.Value))
            .Concat(things.SelectMany(thing => CheckThing(thing.Key, thing.Value)))
            .Concat(file.Places.SelectMany(place => CheckPlace(place.Key, place.Value)));
        return file.Places.Count == 0 ? mistakes.Append(("places", "There is no place. Add at least one.")) : mistakes;
    }

    private static IEnumerable<(string Path, string Message)> CheckPicture(string name, PaintedPicture picture)
    {
        if (picture.Layers.Count is 0 or > PaintedPicture.MostLayers)
        {
            yield return (
                $"pictures.{name}.layers",
                $"The picture '{name}' has {picture.Layers.Count} layers, but it needs from 1 to {PaintedPicture.MostLayers}.");
        }
    }

    private IEnumerable<(string Path, string Message)> CheckThing(string name, PaintedThing thing)
    {
        string path = $"things.{name}";

        if (!file.Pictures.TryGetValue(thing.Picture, out PaintedPicture? picture))
        {
            yield return ($"{path}.picture", SayMissing("picture", thing.Picture, file.Pictures.Keys));
        }
        else if (thing.Layer >= picture.Layers.Count)
        {
            yield return ($"{path}.layer", SayWrongLayer($"The thing '{name}'", thing.Layer, thing.Picture, picture));
        }

        if (thing.Frames is not IReadOnlyList<PicturePart> frames)
        {
            yield break;
        }

        if (frames.Count == 0)
        {
            yield return ($"{path}.frames", $"The thing '{name}' has no frames. Add one, or leave out 'frames' for the whole file.");
        }

        if (frames.Count > 1 && thing.SecondsPerFrame is null)
        {
            yield return ($"{path}.frames", $"The thing '{name}' has several frames. Say with 'secondsPerFrame' how long each one shows.");
        }

        (int width, int height) = sizes[thing.File];

        for (int index = 0; index < frames.Count; index++)
        {
            PicturePart part = frames[index];

            if (part.X + part.Width > width || part.Y + part.Height > height)
            {
                yield return ($"{path}.frames[{index}]", $"This part is not inside '{thing.File}', which is {width} pixels wide and {height} high.");
            }
            else if (part.Width != frames[0].Width || part.Height != frames[0].Height)
            {
                yield return ($"{path}.frames[{index}]", "This part has another size than the first one. Give all of them the same size.");
            }
        }
    }

    private IEnumerable<(string Path, string Message)> CheckPlace(string name, PaintedPlace place)
    {
        string path = $"places.{name}";

        if (!file.Lights.ContainsKey(place.Light))
        {
            yield return ($"{path}.light", SayMissing("light", place.Light, file.Lights.Keys));
        }

        if (place.Arrival is { Burst: not null, From: null })
        {
            yield return ($"{path}.arrival", "Something flies up, but 'from' does not say where. Add it.");
        }

        foreach ((string Path, string Message) mistake in CheckInstead(path, place.Instead ?? []))
        {
            yield return mistake;
        }

        if (!file.Pictures.TryGetValue(place.Picture, out PaintedPicture? picture))
        {
            yield return ($"{path}.picture", SayMissing("picture", place.Picture, file.Pictures.Keys));
            yield break;
        }

        foreach ((string Path, string Message) mistake in CheckThings(name, place).Concat(CheckAir(name, place, picture)))
        {
            yield return mistake;
        }
    }

    private IEnumerable<(string Path, string Message)> CheckInstead(string path, IReadOnlyList<PlaceInstead> others)
    {
        for (int index = 0; index < others.Count; index++)
        {
            if (!file.Places.ContainsKey(others[index].Place))
            {
                yield return ($"{path}.instead[{index}].place", SayMissing("place", others[index].Place, file.Places.Keys));
            }

            if (others[index].Needs.Count == 0)
            {
                yield return ($"{path}.instead[{index}].needs", "Without a fact, this place would always show. Name at least one.");
            }
        }
    }

    private IEnumerable<(string Path, string Message)> CheckThings(string name, PaintedPlace place)
    {
        IReadOnlyList<ThingInPlace> uses = place.Things ?? [];

        for (int index = 0; index < uses.Count; index++)
        {
            string path = $"places.{name}.things[{index}].thing";
            string thing = uses[index].Thing;

            if (!things.TryGetValue(thing, out PaintedThing? painted))
            {
                yield return (path, SayMissing("thing", thing, things.Keys));
            }
            else if (painted.Picture != place.Picture)
            {
                yield return (path, $"The thing '{thing}' belongs to the picture '{painted.Picture}', but this place has '{place.Picture}'.");
            }
            else if (uses.Take(index).Any(use => use.Thing == thing))
            {
                yield return (path, $"The thing '{thing}' is there twice. Add another thing with the same file.");
            }
        }
    }

    private IEnumerable<(string Path, string Message)> CheckAir(string name, PaintedPlace place, PaintedPicture picture)
    {
        IReadOnlyList<string> names = place.Air ?? [];

        for (int index = 0; index < names.Count; index++)
        {
            if (!air.TryGetValue(names[index], out AirStream? stream))
            {
                yield return ($"places.{name}.air[{index}]", SayMissing("air", names[index], air.Keys));
            }
            else if (stream.Layer >= picture.Layers.Count)
            {
                yield return ($"places.{name}.air[{index}]", SayWrongLayer($"The air '{names[index]}'", stream.Layer.Value, place.Picture, picture));
            }
        }
    }

    private static string SayMissing(string kind, string name, IEnumerable<string> names)
    {
        string known = string.Join(", ", names);
        return known.Length == 0
            ? $"There is no {kind} '{name}', and the file has none at all. Add it."
            : $"There is no {kind} '{name}'. Add it, or use one of these: {known}.";
    }

    private static string SayWrongLayer(string what, int layer, string name, PaintedPicture picture)
    {
        return $"{what} is on the layer {layer}, but the last one of the picture '{name}' is {picture.Layers.Count - 1}.";
    }
}
