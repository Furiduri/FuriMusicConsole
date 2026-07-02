using System;

namespace FuriMusicConsole.Core.DSP;

public enum SoundSlotType
{
    Empty,
    Dsl,
    Wav
}

public class SoundSlot
{
    public SoundSlotType Type { get; }
    public string? DslContent { get; }
    public float[]? WavBuffer { get; } // Stereo 44.1kHz IEEE float samples
    public int SampleRate { get; }
    public int Channels { get; }

    public SoundSlot()
    {
        Type = SoundSlotType.Empty;
    }

    public SoundSlot(string dslContent)
    {
        Type = SoundSlotType.Dsl;
        DslContent = dslContent ?? throw new ArgumentNullException(nameof(dslContent));
    }

    public SoundSlot(float[] wavBuffer, int sampleRate, int channels)
    {
        Type = SoundSlotType.Wav;
        WavBuffer = wavBuffer ?? throw new ArgumentNullException(nameof(wavBuffer));
        SampleRate = sampleRate;
        Channels = channels;
    }
}
