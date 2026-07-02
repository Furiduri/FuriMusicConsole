using System;
using System.Collections.Generic;

namespace FuriMusicConsole.Core.DSP;

public class Sequencer
{
    public double BPM { get; set; } = 120.0;
    public int StepsPerBeat { get; set; } = 4;
    public double SampleRate { get; set; } = 44100.0;

    private string?[] _steps = new string?[16];
    public string?[] Steps => _steps;

    public void Resize(int newSize)
    {
        if (newSize > _steps.Length)
        {
            Array.Resize(ref _steps, newSize);
        }
    }

    public double GetStepDurationInSamples()
    {
        return (60.0 / (BPM * StepsPerBeat)) * SampleRate;
    }
}
