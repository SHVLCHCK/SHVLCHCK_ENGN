// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.Placeholders;
using Shvlchck.SoundMaking;

namespace Shvlchck.Games.Spaces.Effects;

/// <summary>Plays effects from the library of SFXEDTR between two blocks.</summary>
internal sealed class EffectsSpace : ISpace
{
    private const int EffectLayer = BlockPainter.BlockLayer + 1;

    private readonly SpaceTools tools;
    private readonly EffectsFile file;
    private readonly Effect[] effects;
    private readonly EffectPlayer player;
    private readonly EffectSounds sounds;
    private readonly EffectFeel feel = new();
    private readonly WorldEffects evening;
    private readonly Camera camera;
    private float secondsUntilNext;

    public EffectsSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(EffectsFile.FileName, EffectsFile.Format);

        if (file.Effects.Count == 0 || file.ViewTiles.Count != 2)
        {
            throw DataMistake.In(EffectsFile.FileName, "There must be at least one effect, and 'viewTiles' needs two numbers.");
        }

        player = new EffectPlayer(tools.Graphics, ParticleView.Flat);
        sounds = new EffectSounds(tools.Data, tools.Mixer);
        effects = [.. file.Effects.Select(shown => Effect.Load(tools.Data, shown.File))];

        foreach (Effect effect in effects)
        {
            player.Prepare(effect);
        }

        evening = new WorldEffects { LightColor = file.Evening };
        camera = new Camera
        {
            // The ground is a little above the lower edge, where the help is written.
            Target = new Vector3(0f, (file.ViewTiles[1] / 2f) - 2f, 0f),
            ViewHeight = file.ViewTiles[1],
            MinimumViewWidth = file.ViewTiles[0],
        };
        Play();
    }

    /// <summary>The number of the effect that is played.</summary>
    public int Chosen { get; private set; }

    public bool IsCalm => player.IsCalm;

    /// <summary>How many effects are seen now.</summary>
    public int PlayingCount => player.EffectCount;

    public string TopText => file.TopText.Fill(("effect", effects[Chosen].Name), ("calm", IsCalm ? file.CalmText : file.FullText));

    public string HelpText => file.HelpText;

    private Vector2 LeftFeet => new(-file.TilesApart / 2f, 0f);

    public void Step(InputState input)
    {
        float seconds = 1f / tools.StepsPerSecond;
        int way = (input.WasPressed("move-right") ? 1 : 0) - (input.WasPressed("move-left") ? 1 : 0);
        player.IsCalm ^= input.WasPressed("change");

        if (way != 0 || input.WasPressed("use"))
        {
            Chosen = (Chosen + way + effects.Length) % effects.Length;
            Play();
        }

        player.Step(seconds);

        // An effect never shakes the view or plays a sound itself. It only wishes for it.
        feel.Step(seconds, player.Wishes);
        sounds.Play(player.Wishes);
        PlayAgainAfterTheEnd(seconds);
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.Clear(blocks.Look.Outside);
        frame.UseCamera(camera);
        feel.Show(frame, blend, evening);
        frame.UseEffects(evening);

        float width = file.ViewTiles[0] * 2f;
        blocks.DrawGround(frame, new Vector2(-width / 2f, -file.ViewTiles[1]), new Vector2(width, file.ViewTiles[1]), blocks.Look.Wall);
        blocks.DrawBlock(frame, LeftFeet, Vector2.One, blocks.Look.Player, Vector2.UnitX);
        blocks.DrawBlock(frame, -LeftFeet, Vector2.One, blocks.Look.Enemy, -Vector2.UnitX);
        player.Draw(frame, blend, EffectLayer);
    }

    public void ReportState(GameState state)
    {
        state.Add("chosen", Chosen);
        state.Add("effect", effects[Chosen].Name);
        state.Add("isCalm", IsCalm);
        state.Add("playingCount", PlayingCount);
    }

    private void Play()
    {
        ShownEffect shown = file.Effects[Chosen];
        Vector3 up = new(0f, shown.TilesUp, 0f);

        // What the one before left would only confuse.
        player.Clear();
        feel.Clear();
        PlayingEffect playing = player.Start(effects[Chosen], shown.GoesAcross == true ? new Vector3(LeftFeet, 0f) + up : up);
        playing.Adjust(shown.Size);

        if (shown.GoesAcross == true)
        {
            playing.ReachTo(new Vector3(-LeftFeet, 0f) + up);
        }

        secondsUntilNext = file.SecondsBetween;
    }

    /// <summary>A fire goes on by itself. A blast begins again after a moment.</summary>
    private void PlayAgainAfterTheEnd(float seconds)
    {
        secondsUntilNext = PlayingCount > 0 ? file.SecondsBetween : secondsUntilNext - seconds;

        if (secondsUntilNext <= 0f)
        {
            Play();
        }
    }
}
