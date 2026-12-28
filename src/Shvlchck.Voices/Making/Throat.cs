// 261227_code
// 261227_documentation
namespace Shvlchck.Voices.Making;

/// <summary>The filters that turn a buzz into vowels, and noise into sounds such as s.</summary>
internal struct Throat
{
    private const float FirstBandwidth = 60;
    private const float SecondBandwidth = 90;
    private const float ThirdBandwidth = 150;
    private const float FourthBandwidth = 200;
    private const float FifthBandwidth = 300;
    private const float HissBandwidth = 1000;

    /// <summary>These two hardly change from one sound to another. They make a voice bright.</summary>
    private const float FourthHertz = 3300;
    private const float FifthHertz = 3750;

    private const float SecondShare = 0.7f;
    private const float ThirdShare = 0.4f;
    private const float FourthShare = 0.2f;
    private const float FifthShare = 0.1f;

    private const float VowelGain = 0.5f;
    private const float HissGain = 1.5f;

    private readonly float scale;
    private readonly int samplesPerSecond;
    private Resonance first;
    private Resonance second;
    private Resonance third;
    private Resonance fourth;
    private Resonance fifth;
    private Resonance hiss;

    /// <param name="scale">The size of the throat. A higher number is a smaller person.</param>
    /// <param name="samplesPerSecond">The sample rate.</param>
    public Throat(float scale, int samplesPerSecond)
    {
        this.scale = scale;
        this.samplesPerSecond = samplesPerSecond;
        fourth.Tune(FourthHertz * scale, FourthBandwidth, samplesPerSecond);
        fifth.Tune(FifthHertz * scale, FifthBandwidth, samplesPerSecond);
    }

    /// <summary>Moves the mouth.</summary>
    public void Tune(in MouthPosition mouth)
    {
        first.Tune(mouth.First * scale, FirstBandwidth, samplesPerSecond);
        second.Tune(mouth.Second * scale, SecondBandwidth, samplesPerSecond);
        third.Tune(mouth.Third * scale, ThirdBandwidth, samplesPerSecond);
        hiss.Tune(mouth.HissHertz, HissBandwidth, samplesPerSecond);
    }

    public float GetVowel(float source)
    {
        return VowelGain * (first.Next(source) + SecondShare * second.Next(source) + ThirdShare * third.Next(source)
            + FourthShare * fourth.Next(source) + FifthShare * fifth.Next(source));
    }

    public float GetHiss(float noise, float amount)
    {
        return HissGain * amount * hiss.Next(noise);
    }
}
