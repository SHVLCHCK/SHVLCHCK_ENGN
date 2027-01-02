// 270101_code
// 270101_documentation
using Shvlchck.Graphics;
using Shvlchck.Walk.Playing;
using Shvlchck.Walk.Results;

namespace Shvlchck.Walk.Walks;

/// <summary>Something that the person did, and what the game said about itself afterwards.</summary>
/// <param name="Action">What they did, such as the action <c>fireball</c>.</param>
/// <param name="Control">The key or button, or an empty text.</param>
/// <param name="State">What the game said.</param>
/// <param name="Sketch">What the window showed, made very small by <see cref="SmallPicture.Sketch"/>.</param>
internal sealed record Deed(string Action, string Control, StateNotes State, Image Sketch)
{
    public override string ToString()
    {
        return Control.Length > 0 ? $"{Action} ({Control})" : Action;
    }
}

/// <summary>What happened at one stop.</summary>
/// <param name="stop">The stop.</param>
internal sealed class Visit(Stop stop)
{
    public Stop Stop => stop;

    public List<Deed> Deeds { get; } = [];

    /// <summary>Writes down what the person just did, and what the game says and shows now.</summary>
    /// <param name="person">The person.</param>
    /// <param name="action">What they did.</param>
    /// <param name="control">The key or button, or an empty text.</param>
    public void WriteDown(Person person, string action, string control = "")
    {
        Image sketch = SmallPicture.Sketch(person.TakePicture(), stop.Name);
        Deeds.Add(new Deed(action, control, StateNotes.From(person.Look()), sketch));
    }

    /// <summary>The picture, or null when the person never came so far.</summary>
    public Image? Picture { get; set; }

    /// <summary>What went wrong, each as a sentence.</summary>
    public List<string> Problems { get; } = [];
}
