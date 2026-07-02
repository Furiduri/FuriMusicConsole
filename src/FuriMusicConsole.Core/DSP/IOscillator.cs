namespace FuriMusicConsole.Core.DSP;

public interface IOscillator
{
    float Frequency { get; set; }
    float GenerateSample(double time);
}
