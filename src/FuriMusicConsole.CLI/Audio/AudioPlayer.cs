using NAudio.Wave;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Core.Theory;
using System;

namespace FuriMusicConsole.CLI.Audio;

public class AudioPlayer : ISampleProvider
{
    private readonly Sequencer _sequencer;
    private readonly Mixer _mixer;
    private readonly AdsrEnvelope _envelope;
    private bool _isPlaying;
    private double _stepSampleCounter;
    private int _currentStepIndex;
    private double _noteTriggerTime;
    private double _noteReleaseTime;
    private bool _noteIsTriggered;
    private double _currentSampleTime;
    private float _volume = 1.0f;
    private readonly float[] _frameBuffer = new float[2];

    // Fade-out ramp to avoid click/pop on pause (~5ms at 44.1kHz)
    private const int FadeOutSamples = 220;
    private int _fadeOutRemaining;

    public WaveFormat WaveFormat { get; }

    public float Volume
    {
        get => _volume;
        set => _volume = Math.Clamp(value, 0.0f, 1.0f);
    }

    public bool IsPlaying => _isPlaying;
    public int CurrentStepIndex => _currentStepIndex;

    public AudioPlayer(Sequencer sequencer, Mixer mixer, AdsrEnvelope envelope)
    {
        _sequencer = sequencer ?? throw new ArgumentNullException(nameof(sequencer));
        _mixer = mixer ?? throw new ArgumentNullException(nameof(mixer));
        _envelope = envelope ?? throw new ArgumentNullException(nameof(envelope));
        
        // Use 44.1kHz stereo format
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
        
        // Initialize default voice if mixer is empty
        if (_mixer.Voices.Count == 0)
        {
            _mixer.Voices.Add(new SineOscillator { Frequency = 0f });
        }
        
        Reset();
    }

    public void Play()
    {
        _fadeOutRemaining = 0;
        _isPlaying = true;
    }

    public void Pause()
    {
        // Don't cut immediately — signal the fade-out ramp
        _fadeOutRemaining = FadeOutSamples;
    }

    public void Stop()
    {
        _isPlaying = false;
        _fadeOutRemaining = 0;
        Reset();
    }

    public void Reset()
    {
        _currentStepIndex = -1;
        _stepSampleCounter = double.MaxValue;
        _noteTriggerTime = 0.0;
        _noteReleaseTime = 0.0;
        _noteIsTriggered = false;
        _currentSampleTime = 0.0;
        _mixer.Reset();
    }

    public int Read(float[] buffer, int offset, int count)
    {
        // Fully paused and fade-out complete — output silence
        if (!_isPlaying && _fadeOutRemaining <= 0)
        {
            Array.Clear(buffer, offset, count);
            return count;
        }

        int frames = count / 2;
        double sampleRate = WaveFormat.SampleRate;
        double sampleDuration = 1.0 / sampleRate;

        for (int i = 0; i < frames; i++)
        {
            // Check step progression
            double stepDuration = _sequencer.GetStepDurationInSamples();
            if (_stepSampleCounter >= stepDuration)
            {
                if (_stepSampleCounter == double.MaxValue)
                {
                    _stepSampleCounter = 0.0;
                }
                else
                {
                    _stepSampleCounter -= stepDuration;
                    if (_stepSampleCounter < 0) _stepSampleCounter = 0;
                }

                _currentStepIndex = (_currentStepIndex + 1) % _sequencer.Steps.Length;
                
                string? note = _sequencer.Steps[_currentStepIndex];
                if (!string.IsNullOrEmpty(note))
                {
                    try
                    {
                        int midiNote = NoteConverter.ParseNoteName(note);
                        double freq = NoteConverter.NoteToFrequency(midiNote);
                        
                        foreach (var voice in _mixer.Voices)
                        {
                            voice.Frequency = (float)freq;
                        }
                        
                        _noteTriggerTime = _currentSampleTime;
                        _noteIsTriggered = true;
                    }
                    catch
                    {
                        // Silence on parse error
                        _noteIsTriggered = false;
                    }
                }
                else
                {
                    if (_noteIsTriggered)
                    {
                        _noteReleaseTime = _currentSampleTime;
                        _noteIsTriggered = false;
                    }
                }
            }

            // Get envelope level
            float env = _envelope.GetEnvelopeLevel(
                _currentSampleTime - _noteTriggerTime,
                _currentSampleTime - _noteReleaseTime,
                _noteIsTriggered
            );

            // Read 1 frame from mixer
            _mixer.Read(_frameBuffer, 0, 2, sampleRate);

            // Calculate fade-out gain (linear ramp 1.0 → 0.0)
            float fadeGain = 1.0f;
            if (_fadeOutRemaining > 0)
            {
                fadeGain = (float)_fadeOutRemaining / FadeOutSamples;
                _fadeOutRemaining--;
                if (_fadeOutRemaining <= 0)
                {
                    _isPlaying = false;
                }
            }

            // Write to buffer with volume, envelope, and fade gain
            buffer[offset + i * 2] = _frameBuffer[0] * env * _volume * fadeGain;
            buffer[offset + i * 2 + 1] = _frameBuffer[1] * env * _volume * fadeGain;

            // Increment counters
            _stepSampleCounter += 1.0;
            _currentSampleTime += sampleDuration;
        }

        return count;
    }
}
