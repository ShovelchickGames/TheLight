// 261205_code
// 261205_documentation

using TheLight.Audio;
using TheLight.Data;
using Xunit;

namespace TheLight.Tests;

/// <summary>Tests of the robotic formant speech: the spelling rules, the sound, and the choice of engine by voice.</summary>
public class FormantSpeechTests
{
    private const int Rate = 22050;

    private static readonly VoiceProfile Robot = new(110, 0.1f, VoiceWaveform.Sawtooth, 0.08f, 0.07f, 0.2f, 0, 0.05f, 0.25f, 1,
        Seed: 2, Engine: VoiceEngine.Formant);

    /// <summary>Spells out the sounds of a text, with a hyphen for each pause between words and a bar for each mark.</summary>
    /// <param name="text">The words.</param>
    /// <returns>The sounds, such as "K AE T".</returns>
    private static string Sounds(string text)
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(text.Length)];
        int count = LetterToSound.Translate(text, units);
        return string.Join(' ', units.Take(count).Select(unit => unit.Kind switch
        {
            UnitKind.WordGap => "-",
            UnitKind.SentenceGap => "|",
            _ => unit.Phoneme.ToString(),
        }));
    }

    /// <summary>Renders a text into a fresh buffer.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice, or the test robot.</param>
    /// <param name="volume">The overall volume.</param>
    /// <returns>The samples.</returns>
    private static short[] Say(string text, VoiceProfile? voice = null, float volume = 1)
    {
        voice ??= Robot;
        var samples = new short[VoiceSynthesizer.SampleCount(text, voice, Rate)];
        Assert.Equal(samples.Length, VoiceSynthesizer.Render(text, voice, Rate, volume, samples));
        return samples;
    }

    /// <summary>The loudest sample, ignoring its sign.</summary>
    /// <param name="samples">The samples.</param>
    /// <returns>The largest absolute value.</returns>
    private static int Peak(short[] samples) => samples.Length == 0 ? 0 : samples.Max(sample => Math.Abs((int)sample));

    /// <summary>Plain spellings give their sounds.</summary>
    [Theory]
    [InlineData("cat", "K AE T")]
    [InlineData("ship", "SH IH P")]
    [InlineData("chin", "T SH IH N")]
    [InlineData("phone", "F OW N")]
    [InlineData("sing", "S IH NG")]
    [InlineData("night", "N AA IY T")]
    [InlineData("knight", "N AA IY T")]
    [InlineData("rock", "R AA K")]
    [InlineData("moon", "M UW N")]
    [InlineData("gem", "D ZH EH M")]
    [InlineData("hello", "H EH L OW")]
    public void SpellingRules(string text, string expected) => Assert.Equal(expected, Sounds(text));

    /// <summary>A silent final e makes the vowel before it say its name.</summary>
    [Theory]
    [InlineData("make", "M EH IY K")]
    [InlineData("bite", "B AA IY T")]
    [InlineData("hope", "H OW P")]
    [InlineData("cute", "K Y UW T")]
    public void MagicE(string text, string expected) => Assert.Equal(expected, Sounds(text));

    /// <summary>Common words that spelling gets wrong are spoken from a small list, in any case.</summary>
    [Fact]
    public void CommonWordsAreSpecial()
    {
        Assert.Equal("DH AH", Sounds("the"));
        Assert.Equal("DH AH", Sounds("THE"));
        Assert.Equal("Y UW", Sounds("You"));
    }

    /// <summary>Words are separated by a gap, marks are a longer one, and digits and quotation marks are silent.</summary>
    [Fact]
    public void PausesAndSilentMarks()
    {
        Assert.Equal("N OW - G OW |", Sounds("no go."));
        Assert.Equal("", Sounds("42 \"\"").Replace("-", "").Trim());
        Assert.Equal("", Sounds(""));
    }

    /// <summary>The word before a question mark is marked as rising, with its progress from 0 to 1.</summary>
    [Fact]
    public void QuestionRises()
    {
        var units = new SpeechUnit[LetterToSound.MostUnits(10)];
        int count = LetterToSound.Translate("go home?", units);
        Assert.False(units[0].Question);
        SpeechUnit last = units[count - 2];
        Assert.True(last.Question);
        Assert.Equal(1, last.WordProgress);
        Assert.Equal(0, units.First(unit => unit.Question).WordProgress);
        Assert.Equal(1, units[count - 2].Word - units[0].Word);
    }

    /// <summary>The longest text a letter can make never needs more room than <see cref="LetterToSound.MostUnits"/> gives.</summary>
    [Fact]
    public void RoomIsEnough()
    {
        string text = "Xxqq ox, qu! phight wrong thigh? " + new string('x', 60);
        var units = new SpeechUnit[LetterToSound.MostUnits(text.Length)];
        Assert.InRange(LetterToSound.Translate(text, units), 1, units.Length);
    }

    /// <summary>The same words in the same voice always make the same sound.</summary>
    [Fact]
    public void Reproducible() => Assert.Equal(Say("Brains. We want brains."), Say("Brains. We want brains."));

    /// <summary>Speech sounds, and pauses are silent once their glide has died away.</summary>
    [Fact]
    public void SpeechSoundsAndPausesAreQuiet()
    {
        Assert.True(Peak(Say("hello there")) > 2000);
        short[] pause = Say("a.");
        int speech = (int)MathF.Round(Rate * Robot.SyllableSeconds * 1.6f);
        Assert.True(Peak(pause[(speech + 3000)..]) < 50, "the pause is not quiet");
    }

    /// <summary>The length is the sounds' times plus the gaps' times.</summary>
    [Fact]
    public void LengthIsSoundsPlusGaps()
    {
        // The vowel AE (1.6) and the stop T (0.8), a space, and a stop mark.
        int expected = (int)MathF.Round(Rate * Robot.SyllableSeconds * 1.6f) + (int)MathF.Round(Rate * Robot.SyllableSeconds * 0.8f)
            + (int)MathF.Round(Rate * Robot.WordGapSeconds) + (int)MathF.Round(Rate * Robot.SentenceGapSeconds);
        Assert.Equal(expected, VoiceSynthesizer.SampleCount("at .", Robot, Rate));
    }

    /// <summary>Speech never goes past the voice's volume and ends quietly.</summary>
    [Fact]
    public void NeverLouderThanTheVolumeAndEndsQuietly()
    {
        VoiceProfile quiet = Robot with { Volume = 0.5f, NoiseFraction = 1 };
        short[] samples = Say("She sells sea shells by the sea shore", quiet);
        Assert.True(Peak(samples) <= 0.5f * short.MaxValue + 1);
        Assert.Equal(0, samples[^1]);
        Assert.Equal(0, Peak(Say("Hello", quiet, volume: 0)));
    }

    /// <summary>The words, the seed, the throat size and the question mark each change the sound.</summary>
    [Fact]
    public void WordsSeedThroatAndQuestionChangeTheSound()
    {
        Assert.NotEqual(Say("hello"), Say("hollow"));
        Assert.NotEqual(Say("hello"), Say("hello", Robot with { Seed = 9 }));
        Assert.NotEqual(Say("hello"), Say("hello", Robot with { FormantScale = 0.7f }));
        Assert.NotEqual(Say("hello?")[..4000], Say("hello.")[..4000]);
    }

    /// <summary>A very long text is also handled, and a buffer too small is refused.</summary>
    [Fact]
    public void LongTextsAndSmallBuffers()
    {
        string long300 = string.Join(' ', Enumerable.Repeat("robots speak", 40));
        Assert.True(long300.Length > 256);
        Assert.True(Peak(Say(long300)) > 0);
        Assert.Throws<ArgumentException>(() => VoiceSynthesizer.Render("hello", Robot, Rate, 1, new short[10]));
    }

    /// <summary>The engine a voice names decides which synthesizer makes its sound.</summary>
    [Fact]
    public void EngineChoosesTheSynthesizer()
    {
        VoiceProfile babble = Robot with { Engine = VoiceEngine.Babble };
        Assert.Equal(BabbleSynthesizer.SampleCount("hello", babble, Rate), VoiceSynthesizer.SampleCount("hello", babble, Rate));
        Assert.Equal(FormantSynthesizer.SampleCount("hello", Robot, Rate), VoiceSynthesizer.SampleCount("hello", Robot, Rate));
        Assert.NotEqual(Say("hello", babble), Say("hello"));
    }

    /// <summary>The throat size must be in range, and the game has a voice that speaks with formants.</summary>
    [Fact]
    public void ProfileAndDataAreValid()
    {
        Assert.Throws<InvalidDataException>(() => (Robot with { FormantScale = 3 }).Validate("Robot", "Voices.json"));
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        VoiceSettings voices = data.Load<VoiceSettings>("Game/Voices.json").Validate("Game/Voices.json");
        Assert.Contains(voices.Voices.Values, voice => voice.Engine == VoiceEngine.Formant);
        Assert.Contains(voices.Voices.Values, voice => voice.Engine == VoiceEngine.Babble);
    }
}
