// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.InventoryViews;

/// <summary>What a player can do on an <see cref="InventoryPage"/>, apart from carrying things from square to square.</summary>
[JsonConverter(typeof(DataEnumConverter<InventoryCommand>))]
public enum InventoryCommand
{
    /// <summary>Uses a thing. The game says what that means, such as putting it on or eating it.</summary>
    Use,

    /// <summary>Sends everything in a square to the other grid, such as from a bag into a chest.</summary>
    Send,

    /// <summary>Puts half of what is in a square into an empty one.</summary>
    Halve,

    /// <summary>Puts everything together and in order, in every grid that is open and accepts all things.</summary>
    Sort,

    /// <summary>Lays a thing on the ground.</summary>
    PutDown,

    /// <summary>Leaves the page.</summary>
    Close,
}
