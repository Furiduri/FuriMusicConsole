using FuriMusicConsole.Core.DSP;

namespace FuriMusicConsole.Scripting;

public class SynthScriptContext
{
    public Sequencer Sequencer { get; }
    public Mixer Mixer { get; }
    public AdsrEnvelope Envelope { get; }

    public SynthScriptContext(Sequencer sequencer, Mixer mixer, AdsrEnvelope envelope)
    {
        Sequencer = sequencer;
        Mixer = mixer;
        Envelope = envelope;
    }

    public double Bpm
    {
        get => Sequencer.BPM;
        set => Sequencer.BPM = value;
    }

    public OscillatorType ActiveOscillatorType { get; set; } = OscillatorType.Sine;

    public void SetOscillatorType(OscillatorType type)
    {
        ActiveOscillatorType = type;
        for (int i = 0; i < Mixer.Voices.Count; i++)
        {
            var freq = Mixer.Voices[i].Frequency;
            IOscillator newOsc = type switch
            {
                OscillatorType.Sine => new SineOscillator { Frequency = freq },
                OscillatorType.Square => new SquareOscillator { Frequency = freq },
                OscillatorType.Triangle => new TriangleOscillator { Frequency = freq },
                OscillatorType.Sawtooth => new SawtoothOscillator { Frequency = freq },
                _ => new SineOscillator { Frequency = freq }
            };
            Mixer.Voices[i] = newOsc;
        }
    }

    public float AttackTime
    {
        get => Envelope.AttackTime;
        set => Envelope.AttackTime = value;
    }

    public float DecayTime
    {
        get => Envelope.DecayTime;
        set => Envelope.DecayTime = value;
    }

    public float SustainLevel
    {
        get => Envelope.SustainLevel;
        set => Envelope.SustainLevel = value;
    }

    public float ReleaseTime
    {
        get => Envelope.ReleaseTime;
        set => Envelope.ReleaseTime = value;
    }

    public void SetAdsr(float attack, float decay, float sustain, float release)
    {
        Envelope.AttackTime = attack;
        Envelope.DecayTime = decay;
        Envelope.SustainLevel = sustain;
        Envelope.ReleaseTime = release;
    }

    public void ClearSteps()
    {
        for (int i = 0; i < Sequencer.Steps.Length; i++)
        {
            Sequencer.Steps[i] = null;
        }
    }

    public void SetStep(int index, string? note)
    {
        if (index >= 0 && index < Sequencer.Steps.Length)
        {
            Sequencer.Steps[index] = note;
        }
    }
}
