using System;
using System.IO;
using Xunit;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Core.IO;

namespace FuriMusicConsole.Tests;

public class DspTests
{
    #region Oscillator Tests

    [Theory]
    [InlineData(440f)]
    [InlineData(220f)]
    [InlineData(880f)]
    public void Oscillators_OutputWithinBounds(float frequency)
    {
        IOscillator[] oscillators = new IOscillator[]
        {
            new SineOscillator { Frequency = frequency },
            new SquareOscillator { Frequency = frequency },
            new TriangleOscillator { Frequency = frequency },
            new SawtoothOscillator { Frequency = frequency }
        };

        foreach (var osc in oscillators)
        {
            for (int i = 0; i < 1000; i++)
            {
                double time = i / 44100.0;
                float sample = osc.GenerateSample(time);
                Assert.True(sample >= -1.01f && sample <= 1.01f, 
                    $"Oscillator {osc.GetType().Name} output {sample} at time {time} is out of bounds [-1.0, 1.0]");
            }
        }
    }

    [Fact]
    public void SineOscillator_MathematicalMatch()
    {
        var sine = new SineOscillator { Frequency = 440f };
        
        // Scenario 1: First sample (time = 0.0, phase = 0)
        float sampleZero = sine.GenerateSample(0.0);
        Assert.Equal(0.0f, sampleZero, 5);

        // Sample at phase = pi/2
        // time = (pi/2) / (2 * pi * f) = 1 / (4 * f) = 1 / (4 * 440) = 1 / 1760
        double timeQuarter = 1.0 / (4.0 * 440.0);
        float sampleQuarter = sine.GenerateSample(timeQuarter);
        Assert.Equal(1.0f, sampleQuarter, 5);
    }

    [Fact]
    public void SquareOscillator_MathematicalMatch()
    {
        var square = new SquareOscillator { Frequency = 440f };
        
        // First half cycle: phase in [0, pi) -> output 1.0
        Assert.Equal(1.0f, square.GenerateSample(0.0), 5);
        Assert.Equal(1.0f, square.GenerateSample(0.0005), 5);

        // Second half cycle: phase in [pi, 2pi) -> output -1.0
        // half period at 440 Hz is 1 / 880 = 0.001136...
        Assert.Equal(-1.0f, square.GenerateSample(0.0012), 5);
    }

    [Fact]
    public void SawtoothOscillator_MathematicalMatch()
    {
        var saw = new SawtoothOscillator { Frequency = 440f };
        
        // time = 0 -> phase = 0 -> output -1.0
        Assert.Equal(-1.0f, saw.GenerateSample(0.0), 5);

        // time = 1 / (2 * f) -> phase = pi -> output 0.0
        Assert.Equal(0.0f, saw.GenerateSample(1.0 / (2.0 * 440.0)), 5);

        // time = 0.999 / f -> phase close to 2pi -> output close to 1.0
        Assert.Equal(0.998f, saw.GenerateSample(0.999 / 440.0), 3);
    }

    [Fact]
    public void TriangleOscillator_MathematicalMatch()
    {
        var tri = new TriangleOscillator { Frequency = 440f };
        
        // time = 0 -> phase = 0 -> output 1.0
        Assert.Equal(1.0f, tri.GenerateSample(0.0), 5);

        // time = 1 / (4 * f) -> phase = pi/2 -> output 0.0
        Assert.Equal(0.0f, tri.GenerateSample(1.0 / (4.0 * 440.0)), 5);

        // time = 1 / (2 * f) -> phase = pi -> output -1.0
        Assert.Equal(-1.0f, tri.GenerateSample(1.0 / (2.0 * 440.0)), 5);
    }

    #endregion

    #region ADSR Envelope Tests

    [Fact]
    public void AdsrEnvelope_StateTransitions()
    {
        // Scenario 2: Attack=0.1s, Decay=0.1s, Sustain=0.5, Release=0.2s
        var adsr = new AdsrEnvelope
        {
            AttackTime = 0.1f,
            DecayTime = 0.1f,
            SustainLevel = 0.5f,
            ReleaseTime = 0.2f
        };

        // Gate On (isTriggered = true)
        // Attack phase
        Assert.Equal(0.0f, adsr.GetEnvelopeLevel(0.0, 0.0, true), 5);
        Assert.Equal(0.5f, adsr.GetEnvelopeLevel(0.05, 0.0, true), 5);
        Assert.Equal(1.0f, adsr.GetEnvelopeLevel(0.1, 0.0, true), 5);

        // Decay phase
        Assert.Equal(0.75f, adsr.GetEnvelopeLevel(0.15, 0.0, true), 5);
        Assert.Equal(0.5f, adsr.GetEnvelopeLevel(0.2, 0.0, true), 5);

        // Sustain phase
        Assert.Equal(0.5f, adsr.GetEnvelopeLevel(0.3, 0.0, true), 5);

        // Gate Off (isTriggered = false)
        // Released at t = 0.3s
        // timeSinceRelease = 0.05s -> level should be 0.5 * (1 - 0.05/0.2) = 0.375
        Assert.Equal(0.375f, adsr.GetEnvelopeLevel(0.35, 0.05, false), 5);
        // timeSinceRelease = 0.2s -> level should be 0.0
        Assert.Equal(0.0f, adsr.GetEnvelopeLevel(0.5, 0.2, false), 5);
    }

    #endregion

    #region Mixer Tests

    [Fact]
    public void Mixer_CombinesAndAttenuatesAndClamps()
    {
        var mixer = new Mixer
        {
            MasterVolume = 0.8f
        };

        // Scenario 3 Part 1: Channel 1 and 2 output 0.5 each (Sum = 1.0). Scaled = 0.8.
        var osc1 = new ConstantOscillator { Value = 0.5f };
        var osc2 = new ConstantOscillator { Value = 0.5f };
        mixer.Voices.Add(osc1);
        mixer.Voices.Add(osc2);

        float[] buffer = new float[10];
        mixer.Read(buffer, 0, buffer.Length, 44100.0);

        // Check that all samples in the buffer are exactly 0.8
        for (int i = 0; i < buffer.Length; i++)
        {
            Assert.Equal(0.8f, buffer[i], 5);
        }

        // Scenario 3 Part 2: Channel 1 and 2 output 0.9 each (Sum = 1.8). Scaled = 1.44 -> Clamped to 1.0.
        osc1.Value = 0.9f;
        osc2.Value = 0.9f;

        mixer.Read(buffer, 0, buffer.Length, 44100.0);
        for (int i = 0; i < buffer.Length; i++)
        {
            Assert.Equal(1.0f, buffer[i], 5);
        }

        // Test negative clipping
        osc1.Value = -0.9f;
        osc2.Value = -0.9f;

        mixer.Read(buffer, 0, buffer.Length, 44100.0);
        for (int i = 0; i < buffer.Length; i++)
        {
            Assert.Equal(-1.0f, buffer[i], 5);
        }
    }

    private class ConstantOscillator : IOscillator
    {
        public float Frequency { get; set; }
        public float Value { get; set; }
        public float GenerateSample(double time) => Value;
    }

    #endregion

    #region Sequencer Tests

    [Fact]
    public void Sequencer_StepDurationCalculation()
    {
        // REQ-DSP-11: step_samples = (60 / (BPM * steps_per_beat)) * sample_rate
        var seq = new Sequencer
        {
            BPM = 120.0,
            StepsPerBeat = 4,
            SampleRate = 44100.0
        };

        // Expected: (60 / 480) * 44100 = 0.125 * 44100 = 5512.5 samples
        double expected = 5512.5;
        double actual = seq.GetStepDurationInSamples();
        Assert.Equal(expected, actual, 5);
    }

    #endregion

    #region WAV Exporter Tests

    [Fact]
    public void WavExporter_GeneratesValidHeaderAndByteSize()
    {
        // Scenario 1: 5-second stereo 16-bit WAV at 44.1kHz
        // Expected size = 44100 * 5 * 2 * 2 + 44 = 882044 bytes
        int sampleRate = 44100;
        int durationSeconds = 5;
        int channels = 2;
        int bytesPerSample = 2;
        int expectedSize = sampleRate * durationSeconds * channels * bytesPerSample + 44;

        float[] silence = new float[sampleRate * durationSeconds * channels]; // all zeros

        string tempFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.wav");
        try
        {
            WavExporter.ExportRaw(tempFile, silence, WavBitDepth.Bits16);

            Assert.True(File.Exists(tempFile));
            var info = new FileInfo(tempFile);
            Assert.Equal(expectedSize, info.Length);

            byte[] bytes = File.ReadAllBytes(tempFile);
            
            // Check RIFF header
            Assert.Equal((byte)'R', bytes[0]);
            Assert.Equal((byte)'I', bytes[1]);
            Assert.Equal((byte)'F', bytes[2]);
            Assert.Equal((byte)'F', bytes[3]);

            // Check WAVE format
            Assert.Equal((byte)'W', bytes[8]);
            Assert.Equal((byte)'A', bytes[9]);
            Assert.Equal((byte)'V', bytes[10]);
            Assert.Equal((byte)'E', bytes[11]);

            // Check bits per sample at offset 34 is 16
            ushort bitsPerSample = BitConverter.ToUInt16(bytes, 34);
            Assert.Equal(16, bitsPerSample);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void WavExporter_SampleValueMappingValidation()
    {
        // Scenario 2: Peak sample 1.0 (L) and -1.0 (R)
        float[] samples = new float[] { 1.0f, -1.0f };

        // Test 16-bit PCM (mapping to 32767 and -32768)
        string tempFile16 = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.wav");
        try
        {
            WavExporter.ExportRaw(tempFile16, samples, WavBitDepth.Bits16);
            byte[] bytes = File.ReadAllBytes(tempFile16);
            
            // Data starts at offset 44 (header is 44 bytes)
            short left = BitConverter.ToInt16(bytes, 44);
            short right = BitConverter.ToInt16(bytes, 46);

            Assert.Equal(32767, left);
            Assert.Equal(-32768, right);
        }
        finally
        {
            if (File.Exists(tempFile16)) File.Delete(tempFile16);
        }

        // Test 32-bit Float (mapping to 1.0f and -1.0f)
        string tempFile32 = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.wav");
        try
        {
            WavExporter.ExportRaw(tempFile32, samples, WavBitDepth.Bits32Float);
            byte[] bytes = File.ReadAllBytes(tempFile32);

            // AudioFormat field at offset 20 should be 3 (IEEE Float)
            ushort audioFormat = BitConverter.ToUInt16(bytes, 20);
            Assert.Equal(3, audioFormat);

            // Data starts at offset 44 (header is 44 bytes)
            float left = BitConverter.ToSingle(bytes, 44);
            float right = BitConverter.ToSingle(bytes, 48);

            Assert.Equal(1.0f, left, 5);
            Assert.Equal(-1.0f, right, 5);
        }
        finally
        {
            if (File.Exists(tempFile32)) File.Delete(tempFile32);
        }
    }

    #endregion
}
