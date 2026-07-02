using System;

namespace FuriMusicConsole.Core.DSP;

public class SawtoothOscillator : IOscillator
{
    public float Frequency { get; set; }

    public float GenerateSample(double time)
    {
        double phase = (2.0 * Math.PI * Frequency * time) % (2.0 * Math.PI);
        if (phase < 0) phase += 2.0 * Math.PI;
        return (float)(2.0 * (phase / (2.0 * Math.PI)) - 1.0);
    }
}
