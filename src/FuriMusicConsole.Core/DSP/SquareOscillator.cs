using System;

namespace FuriMusicConsole.Core.DSP;

public class SquareOscillator : IOscillator
{
    public float Frequency { get; set; }

    public float GenerateSample(double time)
    {
        double phase = (2.0 * Math.PI * Frequency * time) % (2.0 * Math.PI);
        if (phase < 0) phase += 2.0 * Math.PI;
        return phase < Math.PI ? 1.0f : -1.0f;
    }
}
