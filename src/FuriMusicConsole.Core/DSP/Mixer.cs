using System;
using System.Collections.Generic;

namespace FuriMusicConsole.Core.DSP;

public class Mixer
{
    public float MasterVolume { get; set; } = 1.0f;
    public List<IOscillator> Voices { get; } = new();

    private double _currentTime = 0.0;

    public void Reset()
    {
        _currentTime = 0.0;
    }

    public void Read(float[] buffer, int offset, int count, double sampleRate)
    {
        double sampleIncrement = 1.0 / sampleRate;
        int frames = count / 2;

        for (int i = 0; i < frames; i++)
        {
            float sum = 0.0f;
            for (int v = 0; v < Voices.Count; v++)
            {
                sum += Voices[v].GenerateSample(_currentTime);
            }

            float finalSample = sum * MasterVolume;

            if (finalSample > 1.0f) finalSample = 1.0f;
            else if (finalSample < -1.0f) finalSample = -1.0f;

            int leftIndex = offset + i * 2;
            int rightIndex = offset + i * 2 + 1;

            if (leftIndex < buffer.Length) buffer[leftIndex] = finalSample;
            if (rightIndex < buffer.Length) buffer[rightIndex] = finalSample;

            _currentTime += sampleIncrement;
        }
    }
}
