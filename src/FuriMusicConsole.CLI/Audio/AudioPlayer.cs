using NAudio.Wave;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Core.Theory;
using System;

namespace FuriMusicConsole.CLI.Audio;

public class AudioPlayer : ISampleProvider
{
    public static string? LastTriggeredFile { get; set; }
    private readonly Sequencer _sequencer;
    private readonly Mixer _mixer;
    private readonly AdsrEnvelope _envelope;
    private bool _isPlaying;
    private bool _noteIsTriggered;
    private double _stepSampleCounter;
    private int _currentStepIndex;
    private double _noteTriggerTime;
    private double _noteReleaseTime;
    private const int FadeOutSamples = 220;
    private int _fadeOutRemaining;
    private IActivePlayer? _activeTriggeredPlayer;

    private readonly SoundSlot[] _slots = new SoundSlot[16];

    public SoundSlot GetSlot(int index)
    {
        if (index < 0 || index >= _slots.Length) return new SoundSlot();
        return System.Threading.Volatile.Read(ref _slots[index]);
    }

    public void SetSlot(int index, SoundSlot slot)
    {
        if (index < 0 || index >= _slots.Length) return;
        System.Threading.Volatile.Write(ref _slots[index], slot);
    }

    public WaveFormat WaveFormat { get; }
    private float _volume = 1.0f;
    private double _currentSampleTime;
    private readonly float[] _frameBuffer = new float[2];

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

        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i] = new SoundSlot();
        }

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
        _activeTriggeredPlayer = null;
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
            bool isPlayerActive = _activeTriggeredPlayer != null && _activeTriggeredPlayer.IsActive;

            if (_stepSampleCounter >= stepDuration)
            {
                if (isPlayerActive)
                {
                    _stepSampleCounter = stepDuration;
                }
                else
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

                    var (start, end) = GetLoopBoundaries();
                    int nextStep = _currentStepIndex + 1;
                    if (nextStep < start || nextStep >= end)
                    {
                        _currentStepIndex = start;
                    }
                    else
                    {
                        _currentStepIndex = nextStep;
                    }

                    string? note = _sequencer.Steps[_currentStepIndex];
                    if (!string.IsNullOrEmpty(note))
                    {
                        if (note.Equals("r", StringComparison.OrdinalIgnoreCase))
                        {
                            if (_noteIsTriggered)
                            {
                                _noteReleaseTime = _currentSampleTime;
                                _noteIsTriggered = false;
                            }
                        }
                        else if (note.StartsWith("slot(", StringComparison.OrdinalIgnoreCase) || note.StartsWith("file(", StringComparison.OrdinalIgnoreCase))
                        {
                            _activeTriggeredPlayer = TriggerNested(note, _sequencer.BPM, 1);
                            _noteIsTriggered = false;
                        }
                        else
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
            }

            // Get envelope level
            float env = _envelope.GetEnvelopeLevel(
                _currentSampleTime - _noteTriggerTime,
                _currentSampleTime - _noteReleaseTime,
                _noteIsTriggered
            );

            // Read 1 frame from mixer, passing the master voice envelope
            _mixer.Read(_frameBuffer, 0, 2, sampleRate, env);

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
            else if (!_isPlaying)
            {
                fadeGain = 0.0f;
            }

            // Write to buffer with volume and fade gain (envelope is already applied to master voices)
            buffer[offset + i * 2] = _frameBuffer[0] * _volume * fadeGain;
            buffer[offset + i * 2 + 1] = _frameBuffer[1] * _volume * fadeGain;

            // Increment counters
            _stepSampleCounter += 1.0;
            _currentSampleTime += sampleDuration;
        }

        return count;
    }

    public IActivePlayer? TriggerNested(string directive, double parentBpm, int currentNestingLevel)
    {
        if (currentNestingLevel >= 3)
        {
            return null;
        }

        bool isSlot = directive.StartsWith("slot(", StringComparison.OrdinalIgnoreCase);
        bool isFile = directive.StartsWith("file(", StringComparison.OrdinalIgnoreCase);

        int startIdx = 5;
        int endIdx = directive.LastIndexOf(')');
        if (endIdx <= startIdx) return null;

        string inner = directive.Substring(startIdx, endIdx - startIdx);
        var parts = inner.Split(',');

        string target = parts[0].Trim();
        float speed = 1.0f;
        bool reverse = false;
        bool highPass = false;

        for (int i = 1; i < parts.Length; i++)
        {
            string modifier = parts[i].Trim().ToLowerInvariant();
            if (modifier == "reverse" || modifier == "rev")
            {
                reverse = true;
            }
            else if (modifier == "highpass" || modifier == "hp" || modifier == "hpf")
            {
                highPass = true;
            }
            else if (modifier == "pitchup" || modifier == "up")
            {
                speed = 1.5f;
            }
            else if (modifier == "pitchdown" || modifier == "down")
            {
                speed = 0.5f;
            }
            else if (modifier.StartsWith("speed:", StringComparison.Ordinal) || modifier.StartsWith("speed=", StringComparison.Ordinal))
            {
                if (float.TryParse(modifier.Substring(6), out float s)) speed = s;
            }
        }

        if (isSlot)
        {
            if (int.TryParse(target, out int slotIdx))
            {
                var slot = GetSlot(slotIdx);
                return TriggerSlot(slot, parentBpm, speed, reverse, highPass, currentNestingLevel, $"Slot {slotIdx}");
            }
        }
        else if (isFile)
        {
            try
            {
                string resolvedPath = Path.Combine(Directory.GetCurrentDirectory(), target);
                if (!File.Exists(resolvedPath))
                {
                    resolvedPath = target;
                }

                if (File.Exists(resolvedPath))
                {
                    string ext = Path.GetExtension(resolvedPath).ToLowerInvariant();
                    string fileName = Path.GetFileName(resolvedPath);
                    if (ext == ".wav")
                    {
                        var wavBytes = File.ReadAllBytes(resolvedPath);
                        var samples = FuriMusicConsole.Core.IO.WavImporter.Import(wavBytes);
                        var slot = new SoundSlot(samples, 44100, 2);
                        return TriggerSlot(slot, parentBpm, speed, reverse, highPass, currentNestingLevel, fileName);
                    }
                    else
                    {
                        string dslText = File.ReadAllText(resolvedPath);
                        var slot = new SoundSlot(dslText);
                        return TriggerSlot(slot, parentBpm, speed, reverse, highPass, currentNestingLevel, fileName);
                    }
                }
            }
            catch
            {
                // Ignore in real-time loop
            }
        }
        return null;
    }

    private IActivePlayer? TriggerSlot(SoundSlot slot, double parentBpm, float speed, bool reverse, bool highPass, int currentNestingLevel, string identifier)
    {
        LastTriggeredFile = identifier;
        if (slot.Type == SoundSlotType.Wav && slot.WavBuffer != null)
        {
            return _mixer.TriggerSample(slot.WavBuffer, speed, reverse, highPass);
        }
        else if (slot.Type == SoundSlotType.Dsl && slot.DslContent != null)
        {
            var parsed = FuriMusicConsole.Core.DSL.DslParser.Parse(slot.DslContent);
            if (parsed.Success)
            {
                string adsrStr = parsed.Adsr != null ? $"A:{parsed.Adsr.Attack:F2} D:{parsed.Adsr.Decay:F2} S:{parsed.Adsr.Sustain:F2} R:{parsed.Adsr.Release:F2}" : "Default";
                string oscStr = parsed.OscillatorType ?? "sine";
                LastTriggeredFile = $"{identifier} ({oscStr}, {adsrStr})";
                return _mixer.TriggerNested(parsed, parentBpm, speed, reverse, highPass, (dir, pbpm, lvl) => TriggerNested(dir, pbpm, lvl), currentNestingLevel + 1, identifier);
            }
        }
        return null;
    }

    public string ActiveTimelineName
    {
        get
        {
            for (int i = _mixer.NestedPlayers.Length - 1; i >= 0; i--)
            {
                var player = _mixer.NestedPlayers[i];
                if (player.IsActive && !string.IsNullOrEmpty(player.Identifier))
                {
                    return player.Identifier;
                }
            }
            return "Master";
        }
    }

    public string? ActiveNestedNote
    {
        get
        {
            for (int i = _mixer.NestedPlayers.Length - 1; i >= 0; i--)
            {
                var player = _mixer.NestedPlayers[i];
                if (player.IsActive)
                {
                    return player.LastNote;
                }
            }
            return null;
        }
    }

    public int ActiveTimelineStepIndex
    {
        get
        {
            for (int i = _mixer.NestedPlayers.Length - 1; i >= 0; i--)
            {
                var player = _mixer.NestedPlayers[i];
                if (player.IsActive)
                {
                    return player.CurrentStepIndex;
                }
            }
            return _currentStepIndex;
        }
    }

    public string?[] GetActiveTimelineSteps()
    {
        for (int i = _mixer.NestedPlayers.Length - 1; i >= 0; i--)
        {
            var player = _mixer.NestedPlayers[i];
            if (player.IsActive)
            {
                return player.GetStepsArray();
            }
        }
        return _sequencer.Steps;
    }

    private (int start, int end) GetLoopBoundaries()
    {
        int lastActiveIndex = -1;
        for (int i = 0; i < _sequencer.Steps.Length; i++)
        {
            if (!string.IsNullOrEmpty(_sequencer.Steps[i]))
            {
                lastActiveIndex = i;
            }
        }
        int start = 0;
        int end = Math.Max(16, lastActiveIndex + 1);
        return (start, end);
    }
}

