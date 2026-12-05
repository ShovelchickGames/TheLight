// 261205_code
// 261205_documentation

namespace TheLight.Audio;

/// <summary>The shape of the wave that a babble voice is built from, before the vowel sounds are shaped from it.</summary>
internal enum VoiceWaveform
{
    /// <summary>A pure, soft tone.</summary>
    Sine,

    /// <summary>A gentle tone with a few odd harmonics, like a flute.</summary>
    Triangle,

    /// <summary>A hollow, buzzy tone, like a reed.</summary>
    Square,

    /// <summary>A bright, rough tone with every harmonic, like a growl.</summary>
    Sawtooth,
}

/// <summary>
/// How one speaker sounds when its words are babbled: each letter of a line becomes a short sound with a pitch,
/// a vowel colour and a length drawn from these numbers (see <see cref="BabbleSynthesizer"/>). The profiles are in
/// <c>AppData/Game/Voices.json</c>.
/// </summary>
/// <param name="BasePitchHertz">The middle pitch of the voice, in hertz. A low growl is near 90, a child's voice near 400.</param>
/// <param name="PitchVariance">How far a letter's pitch may stray from the middle, as a part of it (0.25 is a quarter up or down). 0 is a monotone.</param>
/// <param name="Waveform">The wave the voice is built from.</param>
/// <param name="SyllableSeconds">How long each letter sounds, in seconds. Shorter is a faster talker.</param>
/// <param name="WordGapSeconds">The silence for a space, in seconds.</param>
/// <param name="SentenceGapSeconds">The silence for a full stop, comma, colon, semicolon, exclamation or question mark, in seconds.</param>
/// <param name="VowelStrength">How much of the voice is coloured into a vowel, from 0 (the plain wave) to 1 (all vowel). Higher sounds more like speech and less like a beep.</param>
/// <param name="NoiseFraction">How much breath is mixed in, from 0 to 1. Consonants get this much more again, so higher sounds hoarse or whispery.</param>
/// <param name="Glide">How far the pitch bends within a letter, as a part of the pitch. Each letter bends up or down, so higher sounds more sing-song.</param>
/// <param name="Volume">How loud this voice is, from 0 to 1, before the overall volume in <see cref="VoiceSettings"/>.</param>
/// <param name="Seed">Changes which letter gets which pitch without changing the rest, so two voices with the same numbers do not sound the same.</param>
internal sealed record VoiceProfile(
    float BasePitchHertz,
    float PitchVariance,
    VoiceWaveform Waveform,
    float SyllableSeconds,
    float WordGapSeconds,
    float SentenceGapSeconds,
    float VowelStrength,
    float NoiseFraction,
    float Glide,
    float Volume,
    int Seed = 0)
{
    /// <summary>Checks that every number is in the range the synthesizer can use.</summary>
    /// <param name="name">The voice's name in the file, used in the error message.</param>
    /// <param name="file">The file the voice came from, used in the error message.</param>
    /// <returns>This profile.</returns>
    /// <exception cref="InvalidDataException">A number is outside its range.</exception>
    public VoiceProfile Validate(string name, string file)
    {
        void Check(bool fine, string setting, string range)
        {
            if (!fine)
                throw new InvalidDataException($"{file}: the voice \"{name}\" has a {setting} outside {range}.");
        }

        Check(BasePitchHertz is >= 40 and <= 2000, nameof(BasePitchHertz), "40 to 2000");
        Check(PitchVariance is >= 0 and <= 1, nameof(PitchVariance), "0 to 1");
        Check(SyllableSeconds is >= 0.02f and <= 1, nameof(SyllableSeconds), "0.02 to 1");
        Check(WordGapSeconds is >= 0 and <= 2, nameof(WordGapSeconds), "0 to 2");
        Check(SentenceGapSeconds is >= 0 and <= 2, nameof(SentenceGapSeconds), "0 to 2");
        Check(VowelStrength is >= 0 and <= 1, nameof(VowelStrength), "0 to 1");
        Check(NoiseFraction is >= 0 and <= 1, nameof(NoiseFraction), "0 to 1");
        Check(Glide is >= 0 and <= 1, nameof(Glide), "0 to 1");
        Check(Volume is >= 0 and <= 1, nameof(Volume), "0 to 1");
        return this;
    }
}

/// <summary>AppData/Game/Voices.json</summary>
/// <param name="SampleRate">How many samples a second the babble is made at. 22050 is plenty for speech and keeps the buffers small.</param>
/// <param name="Volume">The overall volume of all voices, from 0 to 1.</param>
/// <param name="CaptionLingerSeconds">How long a spoken line stays on the board after its sound ends.</param>
/// <param name="Voices">The voice profiles by name. A character names one in its <c>voice</c> setting.</param>
internal sealed record VoiceSettings(int SampleRate, float Volume, float CaptionLingerSeconds, Dictionary<string, VoiceProfile> Voices)
{
    /// <summary>Checks the sample rate and volume, and every voice.</summary>
    /// <param name="file">The file the settings came from, used in the error message.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A number is outside its range.</exception>
    public VoiceSettings Validate(string file)
    {
        if (SampleRate is < 8000 or > 48000)
            throw new InvalidDataException($"{file}: sampleRate must be 8000 to 48000.");
        if (Volume is < 0 or > 1)
            throw new InvalidDataException($"{file}: volume must be 0 to 1.");
        if (CaptionLingerSeconds is < 0 or > 30)
            throw new InvalidDataException($"{file}: captionLingerSeconds must be 0 to 30.");
        foreach ((string name, VoiceProfile voice) in Voices)
            voice.Validate(name, file);
        return this;
    }

    /// <summary>Finds a voice by name.</summary>
    /// <param name="name">The voice's name, as a character's <c>voice</c> setting gives it.</param>
    /// <param name="file">The file the settings came from, used in the error message.</param>
    /// <returns>The voice.</returns>
    /// <exception cref="InvalidDataException">There is no voice with that name.</exception>
    public VoiceProfile Find(string name, string file) => Voices.TryGetValue(name, out VoiceProfile? voice)
        ? voice
        : throw new InvalidDataException(
            $"A character names the voice \"{name}\", which {file} does not have. It has {string.Join(", ", Voices.Keys)}.");
}
