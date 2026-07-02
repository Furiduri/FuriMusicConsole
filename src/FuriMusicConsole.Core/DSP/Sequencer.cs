using System;
using System.Collections.Generic;

namespace FuriMusicConsole.Core.DSP;

public class Sequencer
{
    public double BPM { get; set; } = 120.0;
    public int StepsPerBeat { get; set; } = 4;
    public double SampleRate { get; set; } = 44100.0;

    // Steps array stores note names (e.g. "C4", "D#4") or null/empty for rests
    public string?[] Steps { get; } = new string?[16];

    public double GetStepDurationInSamples()
    {
        return (60.0 / (BPM * StepsPerBeat)) * SampleRate;
    }
}
