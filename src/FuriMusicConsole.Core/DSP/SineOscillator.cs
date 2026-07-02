using System;

namespace FuriMusicConsole.Core.DSP;

public class SineOscillator : IOscillator
{
    public float Frequency { get; set; }

    public float GenerateSample(double time)
    {
        double phase = (2.0 * Math.PI * Frequency * time) % (2.0 * Math.PI);
        if (phase < 0) phase += 2.0 * Math.PI;
        return (float)Math.Sin(phase);
    }
}
