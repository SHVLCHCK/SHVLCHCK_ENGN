// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Figures that play an effect as a game does, because it says little by itself. Each round is one swing, one spell or the like.</summary>
internal interface IEffectScene
{
    /// <summary>Whether the round is over, and nothing flies any more.</summary>
    bool IsOver { get; }

    /// <summary>Whether the effect can be seen well for the first time, for a picture that stands still.</summary>
    bool HasGoodMoment { get; }

    /// <summary>How far the figures are from each other, or null when all of them are in the middle.</summary>
    float? Width { get; }

    /// <summary>Takes an effect.</summary>
    /// <param name="shown">The file of the effect.</param>
    /// <param name="effect">The same, ready to be played.</param>
    /// <param name="style">Its style.</param>
    void SetUp(EffectFile shown, Effect effect, ArtStyle style);

    /// <summary>Begins a round.</summary>
    /// <param name="usedPlayer">What plays the effects.</param>
    /// <param name="usedChance">The number for chance.</param>
    /// <param name="usedMiddle">The spot on the ground in the middle: to the right and up the picture, or the height of the ground.</param>
    void Restart(EffectPlayer usedPlayer, int usedChance, Vector2 usedMiddle);

    /// <summary>Goes on, before the effects do.</summary>
    /// <param name="stepSeconds">The length of the step, or 0 while the figures are frozen.</param>
    void Step(float stepSeconds);

    /// <summary>Draws the figures and what belongs to them.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="backdrops">What draws simple shapes.</param>
    /// <param name="layer">The layer in a flat world.</param>
    void Draw(Frame frame, Backdrops backdrops, int layer);
}
