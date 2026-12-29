// 261229_code
// 261229_documentation
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>Makes what makes each kind of sound.</summary>
internal static class Generators
{
    public static SoundGenerator Create(SoundKind kind)
    {
        return kind switch
        {
            SoundKind.Rain => new RainGenerator(),
            SoundKind.Wind => new WindGenerator(),
            SoundKind.Stream => new StreamGenerator(),
            SoundKind.Waves => new WavesGenerator(),
            SoundKind.Drops => new DropsGenerator(),
            SoundKind.Fire => new FireGenerator(),
            SoundKind.Buzz => new BuzzGenerator(),
            SoundKind.Motor => new MotorGenerator(),
            SoundKind.Thunder => new ThunderGenerator(),
            SoundKind.Blast => new BlastGenerator(),
            SoundKind.Rocket => new RocketGenerator(),
            SoundKind.Step => new StepGenerator(),
            SoundKind.Hit => new HitGenerator(),
            SoundKind.Swing => new SwingGenerator(),
            SoundKind.Magic => new MagicGenerator(),
            SoundKind.Reward => new RewardGenerator(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "There is no such kind of sound."),
        };
    }
}
