using System;
using FuriMusicConsole.Core.DSL;
using FuriMusicConsole.Core.Theory;

namespace FuriMusicConsole.Core.DSP;

public delegate void TriggerNestedDelegate(string stepDirective, double parentBpm, int nestingLevel);

public class NestedSequencerPlayer : IActivePlayer
{
    private bool _isActive;
    private DslParseResult? _dslData;
    private double _stepSampleCounter;
    private int _currentStepIndex;
    private double _noteTriggerTime;
    private double _noteReleaseTime;
    private bool _noteIsTriggered;
    private double _currentSampleTime;

    private readonly SineOscillator _sine = new();
    private readonly SquareOscillator _square = new();
    private readonly TriangleOscillator _triangle = new();
    private readonly SawtoothOscillator _sawtooth = new();
    private readonly AdsrEnvelope _envelope = new();

    private IOscillator? _activeVoice;

    private float _speedMultiplier = 1.0f;
    private bool _reverse;
    private bool _highPass;
    private bool _sequenceFinished;

    private TriggerNestedDelegate? _triggerNested;
    private int _nestingLevel;

    private int _sequenceLength = 16;
    private double _normalizedBpm = 120.0;

    public string? LastNote { get; private set; }
    public string? Identifier { get; private set; }
    public int CurrentStepIndex => _currentStepIndex;

    public string?[] GetStepsArray()
    {
        var steps = new string?[_sequenceLength];
        if (_dslData != null)
        {
            foreach (var kvp in _dslData.StepUpdates)
            {
                if (kvp.Key >= 0 && kvp.Key < _sequenceLength)
                {
                    steps[kvp.Key] = kvp.Value;
                }
            }
        }
        return steps;
    }

    public bool IsActive => _isActive;

    public void Trigger(
        DslParseResult dslData,
        double parentBpm,
        float speedMultiplier,
        bool reverse,
        bool highPass,
        TriggerNestedDelegate triggerNested,
        int nestingLevel,
        string identifier)
    {
        Identifier = identifier;
        _dslData = dslData;
        _speedMultiplier = speedMultiplier > 0.0f ? speedMultiplier : 1.0f;
        _reverse = reverse;
        _highPass = highPass;
        _triggerNested = triggerNested;
        _nestingLevel = nestingLevel;
        _isActive = true;

        _sequenceLength = 16;
        if (dslData.StepUpdates.Count > 0)
        {
            foreach (var key in dslData.StepUpdates.Keys)
            {
                if (key >= _sequenceLength)
                {
                    _sequenceLength = key + 1;
                }
            }
        }

        double nestedBpm = dslData.Bpm ?? 120.0;
        if (nestedBpm <= 0.0) nestedBpm = parentBpm;

        double rawM = _sequenceLength * (parentBpm / nestedBpm);
        double roundedM = Math.Max(1.0, Math.Round(rawM));
        _normalizedBpm = parentBpm * (_sequenceLength / roundedM);
        LastNote = null;

        _currentStepIndex = _reverse ? _sequenceLength : -1;
        _stepSampleCounter = double.MaxValue;
        _noteTriggerTime = 0.0;
        _noteReleaseTime = 0.0;
        _noteIsTriggered = false;
        _currentSampleTime = 0.0;
        _sequenceFinished = false;

        string type = dslData.OscillatorType?.ToLowerInvariant() ?? "sine";
        _activeVoice = type switch
        {
            "sine" => _sine,
            "square" => _square,
            "triangle" => _triangle,
            "sawtooth" => _sawtooth,
            _ => _sine
        };
        _activeVoice.Frequency = 0f;

        if (dslData.Adsr != null)
        {
            _envelope.AttackTime = dslData.Adsr.Attack;
            _envelope.DecayTime = dslData.Adsr.Decay;
            _envelope.SustainLevel = dslData.Adsr.Sustain;
            _envelope.ReleaseTime = dslData.Adsr.Release;
        }
        else
        {
            _envelope.AttackTime = 0.1f;
            _envelope.DecayTime = 0.2f;
            _envelope.SustainLevel = 0.8f;
            _envelope.ReleaseTime = 0.3f;
        }
    }

    public void Read(float[] buffer, int offset, int count, double sampleRate)
    {
        if (!_isActive || _dslData == null || _activeVoice == null) return;

        int frames = count / 2;
        double sampleDuration = 1.0 / sampleRate;

        double bpm = _normalizedBpm;
        bpm *= _speedMultiplier;

        double stepDuration = (60.0 / (bpm * 4.0)) * sampleRate;

        for (int i = 0; i < frames; i++)
        {
            if (!_isActive) break;

            if (!_sequenceFinished && _stepSampleCounter >= stepDuration)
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

                if (_reverse)
                {
                    _currentStepIndex--;
                    if (_currentStepIndex < 0)
                    {
                        _sequenceFinished = true;
                    }
                }
                else
                {
                    _currentStepIndex++;
                    if (_currentStepIndex >= _sequenceLength)
                    {
                        _sequenceFinished = true;
                    }
                }

                if (!_sequenceFinished)
                {
                    _dslData.StepUpdates.TryGetValue(_currentStepIndex, out string? note);
                    if (!string.IsNullOrEmpty(note))
                    {
                        if (note.StartsWith("slot(", StringComparison.OrdinalIgnoreCase) || note.StartsWith("file(", StringComparison.OrdinalIgnoreCase))
                        {
                            _triggerNested?.Invoke(note, _normalizedBpm, _nestingLevel);
                        }
                        else
                        {
                            try
                            {
                                int midiNote = NoteConverter.ParseNoteName(note);
                                double freq = NoteConverter.NoteToFrequency(midiNote);
                                _activeVoice.Frequency = (float)freq;
                                _noteTriggerTime = _currentSampleTime;
                                _noteIsTriggered = true;
                                LastNote = note;
                            }
                            catch
                            {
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
                        LastNote = "-";
                    }
                }
            }

            if (_sequenceFinished)
            {
                if (_noteIsTriggered)
                {
                    _noteReleaseTime = _currentSampleTime;
                    _noteIsTriggered = false;
                }
            }

            float env = _envelope.GetEnvelopeLevel(
                _currentSampleTime - _noteTriggerTime,
                _currentSampleTime - _noteReleaseTime,
                _noteIsTriggered
            );

            if (_sequenceFinished && env <= 0.001f)
            {
                _isActive = false;
                break;
            }

            float voiceSample = _activeVoice.GenerateSample(_currentSampleTime);
            float finalSample = voiceSample * env * (_dslData.Volume ?? 1.0f);

            if (_highPass)
            {
                ApplyHpf(ref finalSample);
            }

            int leftIdx = offset + i * 2;
            int rightIdx = offset + i * 2 + 1;
            if (leftIdx < buffer.Length) buffer[leftIdx] += finalSample;
            if (rightIdx < buffer.Length) buffer[rightIdx] += finalSample;

            _stepSampleCounter += 1.0;
            _currentSampleTime += sampleDuration;
        }
    }

    private float _lastInput;
    private float _lastOutput;
    private const float HpfCoeff = 0.85f;
    private void ApplyHpf(ref float val)
    {
        float newVal = val - _lastInput + HpfCoeff * _lastOutput;
        _lastInput = val;
        _lastOutput = newVal;
        val = newVal;
    }

    public void Reset()
    {
        _isActive = false;
        _dslData = null;
        _activeVoice = null;
        _triggerNested = null;
        _lastInput = 0f;
        _lastOutput = 0f;
        Identifier = null;
    }
}
