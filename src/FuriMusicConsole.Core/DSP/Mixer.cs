using System;
using System.Collections.Generic;
using FuriMusicConsole.Core.DSL;

namespace FuriMusicConsole.Core.DSP;

public class Mixer
{
    public float MasterVolume { get; set; } = 1.0f;
    public List<IOscillator> Voices { get; } = new();

    public SamplePlayer[] SamplePlayers { get; } = new SamplePlayer[16];
    public NestedSequencerPlayer[] NestedPlayers { get; } = new NestedSequencerPlayer[8];

    private double _currentTime = 0.0;

    public Mixer()
    {
        for (int i = 0; i < SamplePlayers.Length; i++)
        {
            SamplePlayers[i] = new SamplePlayer();
        }
        for (int i = 0; i < NestedPlayers.Length; i++)
        {
            NestedPlayers[i] = new NestedSequencerPlayer();
        }
    }

    public void Reset()
    {
        _currentTime = 0.0;
        for (int i = 0; i < SamplePlayers.Length; i++)
        {
            SamplePlayers[i].Reset();
        }
        for (int i = 0; i < NestedPlayers.Length; i++)
        {
            NestedPlayers[i].Reset();
        }
        for (int i = 0; i < Voices.Count; i++)
        {
            Voices[i].Frequency = 0f;
        }
    }

    public SamplePlayer? TriggerSample(float[] wavBuffer, float speed, bool reverse, bool highPass)
    {
        for (int i = 0; i < SamplePlayers.Length; i++)
        {
            if (!SamplePlayers[i].IsActive)
            {
                SamplePlayers[i].Trigger(wavBuffer, speed, reverse, highPass);
                return SamplePlayers[i];
            }
        }
        return null;
    }

    public NestedSequencerPlayer? TriggerNested(DslParseResult dslData, double parentBpm, float speed, bool reverse, bool highPass, TriggerNestedDelegate triggerNested, int nestingLevel, string identifier)
    {
        for (int i = 0; i < NestedPlayers.Length; i++)
        {
            if (!NestedPlayers[i].IsActive)
            {
                NestedPlayers[i].Trigger(dslData, parentBpm, speed, reverse, highPass, triggerNested, nestingLevel, identifier);
                return NestedPlayers[i];
            }
        }
        return null;
    }

    public void Read(float[] buffer, int offset, int count, double sampleRate, float masterEnvelope = 1.0f)
    {
        double sampleIncrement = 1.0 / sampleRate;
        int frames = count / 2;

        // Clear target buffer segment first to write mixed signals
        for (int i = 0; i < count; i++)
        {
            buffer[offset + i] = 0f;
        }

        for (int i = 0; i < frames; i++)
        {
            float sum = 0.0f;
            for (int v = 0; v < Voices.Count; v++)
            {
                sum += Voices[v].GenerateSample(_currentTime);
            }

            int leftIndex = offset + i * 2;
            int rightIndex = offset + i * 2 + 1;

            float envSum = sum * masterEnvelope;

            if (leftIndex < buffer.Length) buffer[leftIndex] = envSum;
            if (rightIndex < buffer.Length) buffer[rightIndex] = envSum;

            _currentTime += sampleIncrement;
        }

        // Add dynamic sample players
        for (int i = 0; i < SamplePlayers.Length; i++)
        {
            if (SamplePlayers[i].IsActive)
            {
                SamplePlayers[i].Read(buffer, offset, count);
            }
        }

        // Add dynamic nested sequencer players
        for (int i = 0; i < NestedPlayers.Length; i++)
        {
            if (NestedPlayers[i].IsActive)
            {
                NestedPlayers[i].Read(buffer, offset, count, sampleRate);
            }
        }

        // Apply Master Volume and Hard Limiting clip detection
        for (int i = 0; i < count; i++)
        {
            float val = buffer[offset + i] * MasterVolume;
            if (val > 1.0f) val = 1.0f;
            else if (val < -1.0f) val = -1.0f;
            buffer[offset + i] = val;
        }
    }
}

