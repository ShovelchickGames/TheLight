// 261205_code
// 261205_documentation

using static TheLight.Audio.SynthesisMath;

namespace TheLight.Audio;

/// <summary>
/// Robotic formant speech: the words are turned into speech sounds by <see cref="LetterToSound"/> and spoken by a
/// small source-and-filter synthesizer in the manner of the speech chips of the 1980s, so the words can be made out
/// but the voice is flat and mechanical.
/// </summary>
/// <remarks>
/// <para>
/// A voiced sound starts as the voice's wave at its pitch, which then passes through three resonant filters tuned to the
/// sound's first three formants, the resonances that make an "ee" differ from an "oo". A rushing sound (such as "s" or
/// "sh") is noise through a filter tuned to where that sound's hiss sits. A stop (such as "p" or "t") is a silence
/// followed by a short burst of noise. Between one sound and the next every setting glides, which is what carries a
/// vowel into its neighbours the way a mouth does.
/// </para>
/// <para>
/// The pitch is the voice's middle pitch, moved a little for each word by the voice's variance (so a line has a lilt
/// but no melody) and raised through the last word before a question mark. Like <see cref="BabbleSynthesizer"/>, it is
/// the same every time for the same text and voice, writes into a span the caller supplies, and does not allocate for a
/// line of up to 256 characters.
/// </para>
/// </remarks>
internal static class FormantSynthesizer
{
    // Every this many samples, the filters are tuned to where the glide has reached. Tuning is the costly part of a sample.
    private const int ControlInterval = 8;

    // The voice fades out over this long at the end of a line, so that it never ends on a click.
    private const float FadeOutSeconds = 0.01f;

    // The widths of the three vowel resonances and the hiss, in hertz.
    private const float FirstBandwidth = 60;
    private const float SecondBandwidth = 90;
    private const float ThirdBandwidth = 150;
    private const float HissBandwidth = 1000;

    // How much of each vowel resonance is heard, and how much louder than the plain filter output the sum and the hiss are made.
    private const float SecondWeight = 0.7f;
    private const float ThirdWeight = 0.4f;
    private const float VowelMakeUp = 2.5f;
    private const float HissMakeUp = 4f;

    // How much of the breath setting is let into the voiced sound.
    private const float BreathShare = 0.5f;

    // The most characters that are translated on the stack instead of in a new array.
    private const int StackLimit = 256;

    /// <summary>One speech sound's targets: where its formants sit, how much of it is voiced and hissed, and how long it takes.</summary>
    /// <param name="First">The first formant, in hertz.</param>
    /// <param name="Second">The second formant, in hertz.</param>
    /// <param name="Third">The third formant, in hertz.</param>
    /// <param name="Voicing">How much of the voice's wave is heard, from 0 to 1.</param>
    /// <param name="Hiss">How much noise is heard, from 0 to 1.</param>
    /// <param name="HissHertz">Where the noise's resonance sits, in hertz.</param>
    /// <param name="Loudness">How loud the voiced part is, from 0 to 1.</param>
    /// <param name="Length">How long it is, as a multiple of the voice's <see cref="VoiceProfile.SyllableSeconds"/>.</param>
    /// <param name="Glide">How long the settings take to reach these targets, in seconds. Short for the sounds that are sudden.</param>
    /// <param name="Closed">For a stop, the first part of it that is silent (a part of 1); 0 for any other sound.</param>
    internal readonly record struct Phone(float First, float Second, float Third, float Voicing, float Hiss, float HissHertz,
        float Loudness, float Length, float Glide, float Closed);

    /// <summary>The targets of a speech sound.</summary>
    /// <param name="sound">The sound.</param>
    /// <returns>Its targets.</returns>
    internal static Phone PhoneOf(Phoneme sound)
    {
        static Phone Vowel(float first, float second, float third, float length = 1.6f) =>
            new(first, second, third, 1, 0, 3000, 1, length, 0.03f, 0);
        static Phone Hum(float first, float second, float third, float loudness, float length = 1) =>
            new(first, second, third, 1, 0, 3000, loudness, length, 0.03f, 0);
        static Phone Rush(float voicing, float hiss, float hertz, float length = 1.1f) =>
            new(300, 1500, 2500, voicing, hiss, hertz, voicing > 0 ? 0.6f : 0.1f, length, 0.01f, 0);
        static Phone Stop(float second, float voicing, float hertz) =>
            new(250, second, 2500, voicing, 0.5f, hertz, voicing > 0 ? 0.5f : 0.1f, 0.8f, 0.006f, 0.6f);

        return sound switch
        {
            Phoneme.AA => Vowel(730, 1090, 2440),
            Phoneme.AE => Vowel(660, 1720, 2410),
            Phoneme.AH => Vowel(640, 1190, 2390, 1.2f),
            Phoneme.EH => Vowel(530, 1840, 2480),
            Phoneme.IH => Vowel(390, 1990, 2550, 1.2f),
            Phoneme.IY => Vowel(270, 2290, 3010),
            Phoneme.OW => Vowel(570, 840, 2410),
            Phoneme.UH => Vowel(440, 1020, 2240, 1.2f),
            Phoneme.UW => Vowel(300, 870, 2240),
            Phoneme.ER => Vowel(490, 1350, 1690),
            Phoneme.M => Hum(250, 1100, 2200, 0.5f),
            Phoneme.N => Hum(250, 1700, 2600, 0.5f),
            Phoneme.NG => Hum(250, 2000, 2700, 0.5f),
            Phoneme.L => Hum(360, 1300, 2700, 0.8f, 0.9f),
            Phoneme.R => Hum(310, 1060, 1380, 0.8f, 0.9f),
            Phoneme.W => Hum(290, 610, 2150, 0.7f, 0.8f),
            Phoneme.Y => Hum(260, 2070, 3020, 0.7f, 0.7f),
            Phoneme.V => Rush(0.6f, 0.25f, 2500),
            Phoneme.Z => Rush(0.6f, 0.4f, 5500),
            Phoneme.ZH => Rush(0.6f, 0.35f, 3000),
            Phoneme.DH => Rush(0.5f, 0.2f, 3500, 0.8f),
            Phoneme.F => Rush(0, 0.35f, 4000),
            Phoneme.S => Rush(0, 0.6f, 6000),
            Phoneme.SH => Rush(0, 0.6f, 3000),
            Phoneme.TH => Rush(0, 0.2f, 4500),
            Phoneme.H => Rush(0, 0.3f, 1500, 0.8f),
            Phoneme.P => Stop(900, 0, 1500),
            Phoneme.B => Stop(900, 0.5f, 1500),
            Phoneme.T => Stop(1700, 0, 5000),
            Phoneme.D => Stop(1700, 0.5f, 5000),
            Phoneme.K => Stop(1800, 0, 2000),
            _ => Stop(1800, 0.5f, 2000),
        };
    }

    /// <summary>How many samples the speech of a text takes.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <returns>The number of samples <see cref="Render"/> writes for the same arguments.</returns>
    public static int SampleCount(ReadOnlySpan<char> text, VoiceProfile voice, int sampleRate)
    {
        Span<SpeechUnit> units = Room(text.Length, stackalloc SpeechUnit[LetterToSound.MostUnits(StackLimit)]);
        int count = LetterToSound.Translate(text, units);
        int total = 0;
        for (int i = 0; i < count; i++)
            total += SamplesFor(units[i], voice, sampleRate);
        return total;
    }

    /// <summary>Makes the speech of a text as 16-bit samples of one channel.</summary>
    /// <param name="text">The words.</param>
    /// <param name="voice">The voice that says them.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <param name="volume">The loudness to scale the voice's own by, from 0 to 1.</param>
    /// <param name="destination">Where the samples go; it must hold at least <see cref="SampleCount"/> of them.</param>
    /// <returns>The number of samples written, from the start of <paramref name="destination"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is too small.</exception>
    public static int Render(ReadOnlySpan<char> text, VoiceProfile voice, int sampleRate, float volume, Span<short> destination)
    {
        Span<SpeechUnit> units = Room(text.Length, stackalloc SpeechUnit[LetterToSound.MostUnits(StackLimit)]);
        int count = LetterToSound.Translate(text, units);
        int needed = 0;
        for (int i = 0; i < count; i++)
            needed += SamplesFor(units[i], voice, sampleRate);
        if (destination.Length < needed)
            throw new ArgumentException($"The speech needs {needed} samples but the buffer holds {destination.Length}.", nameof(destination));

        float level = Math.Clamp(volume, 0, 1) * Math.Clamp(voice.Volume, 0, 1);
        var state = new Voicing(sampleRate, voice);
        int position = 0;
        for (int i = 0; i < count; i++)
        {
            int length = SamplesFor(units[i], voice, sampleRate);
            state.Say(units[i], voice, sampleRate, level, destination.Slice(position, length), position);
            position += length;
        }

        // The last moments fade away.
        int fade = Math.Min(position, (int)(sampleRate * FadeOutSeconds));
        for (int i = 0; i < fade; i++)
            destination[position - fade + i] = (short)(destination[position - fade + i] * ((fade - i - 1f) / fade));
        return position;
    }

    /// <summary>Picks the stack room if the text fits it, or makes a new array.</summary>
    /// <param name="length">The text's length.</param>
    /// <param name="stack">Room on the stack for a text of up to <see cref="StackLimit"/> characters.</param>
    /// <returns>Room for the units of the text.</returns>
    private static Span<SpeechUnit> Room(int length, Span<SpeechUnit> stack) =>
        length <= StackLimit ? stack : new SpeechUnit[LetterToSound.MostUnits(length)];

    /// <summary>How many samples a unit takes.</summary>
    /// <param name="unit">The unit.</param>
    /// <param name="voice">The voice that says it.</param>
    /// <param name="sampleRate">Samples a second.</param>
    /// <returns>Its length in samples.</returns>
    private static int SamplesFor(SpeechUnit unit, VoiceProfile voice, int sampleRate) => (int)MathF.Round(sampleRate * unit.Kind switch
    {
        UnitKind.Sound => voice.SyllableSeconds * PhoneOf(unit.Phoneme).Length,
        UnitKind.WordGap => voice.WordGapSeconds,
        _ => voice.SentenceGapSeconds,
    });

    /// <summary>The synthesizer's moving parts: the filters, the wave's place, the noise, and where every setting has glided to.</summary>
    private struct Voicing
    {
        private Resonator _first, _second, _third, _hiss;
        private float _firstHertz = 500, _secondHertz = 1500, _thirdHertz = 2500, _hissHertz = 3000;
        private float _voicing, _hissAmount, _loudness, _phase;
        private uint _noise;

        /// <summary>Starts silent.</summary>
        /// <param name="sampleRate">Samples a second.</param>
        /// <param name="voice">The voice, whose seed starts the noise.</param>
        public Voicing(int sampleRate, VoiceProfile voice)
        {
            _noise = Hash(voice.Seed, 0, 0) | 1;
            _first = new Resonator(_firstHertz, FirstBandwidth, sampleRate);
            _second = new Resonator(_secondHertz, SecondBandwidth, sampleRate);
            _third = new Resonator(_thirdHertz, ThirdBandwidth, sampleRate);
            _hiss = new Resonator(_hissHertz, HissBandwidth, sampleRate);
        }

        /// <summary>Speaks one unit.</summary>
        /// <param name="unit">The sound or pause.</param>
        /// <param name="voice">The voice.</param>
        /// <param name="sampleRate">Samples a second.</param>
        /// <param name="level">The loudness, from 0 to 1.</param>
        /// <param name="destination">Where the unit's samples go; its length is the unit's length.</param>
        /// <param name="start">The place of the unit's first sample in the whole line, to time the filter tuning.</param>
        public void Say(SpeechUnit unit, VoiceProfile voice, int sampleRate, float level, Span<short> destination, int start)
        {
            // A pause keeps the formants where they were and lets everything fall silent.
            bool sound = unit.Kind == UnitKind.Sound;
            Phone target = sound ? PhoneOf(unit.Phoneme) : new Phone(_firstHertz, _secondHertz, _thirdHertz, 0, 0, _hissHertz, 0, 0, 0.01f, 0);
            float step = 1 - MathF.Exp(-1 / (MathF.Max(target.Glide, 0.001f) * sampleRate));
            float scale = voice.FormantScale;
            // Each word has its own pitch, within the voice's variance, and a word before a question mark rises.
            float pitch = voice.BasePitchHertz * (1 + voice.PitchVariance * UnitFrom(Hash(voice.Seed, unit.Word, 7) & 0xFFFF));
            if (unit.Question)
                pitch *= 1 + voice.Glide * unit.WordProgress;
            float pitchStep = pitch / sampleRate;
            int closed = (int)(target.Closed * destination.Length);
            for (int i = 0; i < destination.Length; i++)
            {
                bool silent = i < closed;
                _firstHertz += (target.First - _firstHertz) * step;
                _secondHertz += (target.Second - _secondHertz) * step;
                _thirdHertz += (target.Third - _thirdHertz) * step;
                _hissHertz += (target.HissHertz - _hissHertz) * step;
                _voicing += ((silent ? 0 : target.Voicing) - _voicing) * step;
                _hissAmount += ((silent ? 0 : target.Hiss) - _hissAmount) * step;
                _loudness += ((silent ? 0 : target.Loudness) - _loudness) * step;
                if ((start + i) % ControlInterval == 0)
                {
                    _first.Tune(_firstHertz * scale, FirstBandwidth, sampleRate);
                    _second.Tune(_secondHertz * scale, SecondBandwidth, sampleRate);
                    _third.Tune(_thirdHertz * scale, ThirdBandwidth, sampleRate);
                    _hiss.Tune(_hissHertz, HissBandwidth, sampleRate);
                }

                _phase += pitchStep;
                _phase -= MathF.Floor(_phase);
                _noise = NextNoise(_noise);
                float breath = NoiseFrom(_noise) * voice.NoiseFraction * BreathShare;
                float source = (Wave(voice.Waveform, _phase) * _voicing + breath) * _loudness;
                float vowel = VowelMakeUp * (_first.Next(source) + SecondWeight * _second.Next(source) + ThirdWeight * _third.Next(source));
                _noise = NextNoise(_noise);
                float hiss = HissMakeUp * _hissAmount * _hiss.Next(NoiseFrom(_noise));
                destination[i] = (short)MathF.Round(MathF.Tanh(vowel + hiss) * level * short.MaxValue);
            }
        }
    }
}
