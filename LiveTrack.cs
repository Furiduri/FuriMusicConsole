using FuriMusicConsole.Scripting;
using FuriMusicConsole.Core.DSP;

public class LiveTrack
{
    public void Run(SynthScriptContext context)
    {
        // Setup tempo and synthesizer timbre
        context.Bpm = 124;
        context.SetOscillatorType(OscillatorType.Triangle); // Deep, clean bass waveform
        context.SetAdsr(0.03f, 0.08f, 0.6f, 0.15f); // Smooth attack and quick release
        
        // Clean any old steps
        context.ClearSteps();

        // Seven Nation Army (The White Stripes) Bassline
        context.SetStep(0, "E3");
        context.SetStep(3, "E3");
        context.SetStep(5, "G3");
        context.SetStep(7, "E3");
        context.SetStep(9, "D3");
        context.SetStep(11, "C3");
        context.SetStep(13, "B2");
    }
}
