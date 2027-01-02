// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.PaintedPlaces;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.Story.PaintedPlaces;

/// <summary>A walk through a hill by day and by night and a room with rain behind its window. The engine shows the places.</summary>
internal sealed class TourSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly TourFile file;
    private readonly PaintedPlaceSet places;
    private readonly PlacePainter painter;
    private readonly HashSet<string> facts = new(StringComparer.Ordinal);

    /// <summary>The place to which the player went, which can look different because of a fact.</summary>
    private string wanted;
    private string words;
    private float placeBefore;
    private float facing = 1f;

    public TourSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(TourFile.FileName, TourFile.Format);
        places = PaintedPlaceSet.Load(tools.Data, TourFile.PlacesFileName);
        ThrowIfWrong();
        painter = new PlacePainter(places, tools.Graphics);
        Show = new PlaceShow(places, tools.StepsPerSecond);
        (wanted, words) = (file.Stops[0].Place, file.Stops[0].Words);
        Show.GoTo(wanted);
    }

    /// <summary>What can be seen now.</summary>
    public PlaceShow Show { get; }

    /// <summary>Where the block stands, in pixels from the middle of the view.</summary>
    public float Place { get; private set; }

    /// <summary>The thing beside the block that it can use.</summary>
    public string? NearThing => Show.FindThingNear(
        Place, file.Person.Reach, name => file.Things.TryGetValue(name, out UsedThing? thing) && thing.IsFarAway != true);

    public string TopText => NearThing is string thing
        ? file.NearText.Fill(("words", words), ("thing", thing.Replace('-', ' ')))
        : file.TopText.Fill(("words", words));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        string? used = input.WasPressed("press") ? Show.FindThing(input.MousePosition, input.ScreenSize)
            : input.WasPressed("use") ? NearThing
            : null;

        if (used is not null && file.Things.TryGetValue(used, out UsedThing? thing))
        {
            Use(thing);
        }
        else if (input.WasPressed("change"))
        {
            GoToNextStop();
        }

        Show.IsDimmed ^= input.WasPressed("next-attack");
        Show.IsCalm ^= input.WasPressed("walk-slowly");
        Walk(input.GetStrength("move-right") - input.GetStrength("move-left"));

        // The view goes a little toward the block, and the layers move against each other.
        Show.Step(Place / file.Person.MostAside);
    }

    public void Draw(Frame frame, float blend)
    {
        painter.Draw(frame, Show, blend);

        // The engine draws the place, and the game draws who is in it. The same light falls on both.
        Vector2 feet = Show.FindFeet(float.Lerp(placeBefore, Place, blend), blend);
        Vector2 size = new(file.Person.Width, file.Person.Height);
        Vector2 middle = feet + new Vector2(0f, size.Y / 2f);
        BlocksLook look = tools.Blocks.Look;
        Vector2 mark = new(size.X * look.MarkShare, size.X * look.LineTiles);
        tools.Blocks.DrawTurned(frame, middle, size, turn: 0f, look.Player, PlacePainter.PeopleLayer);
        tools.Blocks.DrawTurned(
            frame, middle + new Vector2(facing * (size.X - mark.X) / 2f, size.Y / 4f), mark, turn: 0f, look.Mark, PlacePainter.PeopleLayer + 1);
    }

    public void ReportState(GameState state)
    {
        state.Add("place", Show.Name);
        state.Add("goal", Show.Goal);
        state.Add("things", string.Join(", ", Show.Things));
        state.Add("near", NearThing);
        state.Add("player", Place);
        state.Add("facts", string.Join(", ", facts.Order(StringComparer.Ordinal)));
        state.Add("isDimmed", Show.IsDimmed);
        state.Add("isCalm", Show.IsCalm);
    }

    public void Dispose()
    {
        painter.Dispose();
    }

    private void Walk(float way)
    {
        facing = way == 0f ? facing : MathF.Sign(way);
        float pixels = way * file.Person.PixelsPerSecond / tools.StepsPerSecond;
        placeBefore = Place;
        Place = Math.Clamp(Place + pixels, -file.Person.MostAside, file.Person.MostAside);
    }

    private void Use(UsedThing thing)
    {
        words = thing.Words;

        if (thing.Changes is string fact && !facts.Remove(fact))
        {
            facts.Add(fact);
        }

        if (thing.LeadsTo is string goal)
        {
            words = file.Stops.FirstOrDefault(stop => stop.Place == goal)?.Words ?? words;
            wanted = goal;
        }

        Show.GoTo(places.FindShown(wanted, facts));
    }

    private void GoToNextStop()
    {
        int next = (file.Stops.Select(stop => stop.Place).ToList().IndexOf(wanted) + 1) % file.Stops.Count;
        (wanted, words) = (file.Stops[next].Place, file.Stops[next].Words);
        Show.GoTo(places.FindShown(wanted, facts));
    }

    private void ThrowIfWrong()
    {
        IEnumerable<string> named = file.Stops.Select(stop => stop.Place).Concat(file.Things.Values.Select(thing => thing.LeadsTo).OfType<string>());

        if (file.Stops.Count == 0 || named.Except(places.Names).FirstOrDefault() is not null)
        {
            throw DataMistake.In(
                TourFile.FileName, $"'stops' needs at least one place, and every place there and in 'leadsTo' has to be one of these: {string.Join(", ", places.Names)}.");
        }
    }
}
