// 270101_code
// 270101_documentation
namespace Shvlchck.Races;

/// <summary>Where a race is between its countdown and its end.</summary>
public enum RaceState
{
    /// <summary>The cars stand and wait for the start.</summary>
    Countdown,

    /// <summary>The cars drive. Some may be at the finish already.</summary>
    Running,

    /// <summary>All cars are at the finish, or the time after the winner is over. The places do not change anymore.</summary>
    Over,
}
