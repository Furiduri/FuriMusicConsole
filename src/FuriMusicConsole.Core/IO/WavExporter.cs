using System;
using System.IO;
using FuriMusicConsole.Core.DSP;

namespace FuriMusicConsole.Core.IO;

public enum WavBitDepth
{
    Bits16,
    Bits24,
    Bits32Float
}

public static class WavExporter
{
    public static void Export(string filePath, Mixer mixer, double durationSeconds, WavBitDepth bitDepth)
    {
        const int sampleRate = 44100;
        int totalSamples = (int)(durationSeconds * sampleRate * 2); // 2 channels
        float[] buffer = new float[totalSamples];

        mixer.Reset();
        mixer.Read(buffer, 0, totalSamples, sampleRate);

        ExportRaw(filePath, buffer, bitDepth);
    }

    public static void Export(string filePath, Action<float[], int, int> sampleReader, double durationSeconds, WavBitDepth bitDepth)
    {
        const int sampleRate = 44100;
        int totalSamples = (int)(durationSeconds * sampleRate * 2); // 2 channels
        float[] buffer = new float[totalSamples];

        sampleReader(buffer, 0, totalSamples);

        ExportRaw(filePath, buffer, bitDepth);
    }

    public static void ExportRaw(string filePath, float[] stereoSamples, WavBitDepth bitDepth)
    {
        const int sampleRate = 44100;
        const ushort channels = 2;

        int bitsPerSample = bitDepth switch
        {
            WavBitDepth.Bits16 => 16,
            WavBitDepth.Bits24 => 24,
            WavBitDepth.Bits32Float => 32,
            _ => throw new ArgumentOutOfRangeException(nameof(bitDepth))
        };

        int bytesPerSample = bitsPerSample / 8;
        int dataSize = stereoSamples.Length * bytesPerSample;
        int fileSize = 44 + dataSize;

        using var stream = File.Create(filePath);
        using var writer = new BinaryWriter(stream);

        // RIFF Header
        writer.Write(new char[] { 'R', 'I', 'F', 'F' });
        writer.Write(fileSize - 8);
        writer.Write(new char[] { 'W', 'A', 'V', 'E' });

        // fmt Subchunk
        writer.Write(new char[] { 'f', 'm', 't', ' ' });
        writer.Write(16); // Subchunk1Size

        ushort audioFormat = (ushort)(bitDepth == WavBitDepth.Bits32Float ? 3 : 1);
        writer.Write(audioFormat);
        writer.Write(channels);
        writer.Write(sampleRate);

        int byteRate = sampleRate * channels * bytesPerSample;
        writer.Write(byteRate);

        ushort blockAlign = (ushort)(channels * bytesPerSample);
        writer.Write(blockAlign);
        writer.Write((ushort)bitsPerSample);

        // data Subchunk
        writer.Write(new char[] { 'd', 'a', 't', 'a' });
        writer.Write(dataSize);

        // Write sample data
        foreach (var sample in stereoSamples)
        {
            if (bitDepth == WavBitDepth.Bits16)
            {
                short val;
                if (sample >= 0)
                {
                    val = (short)Math.Clamp(sample * 32767.0, 0.0, 32767.0);
                }
                else
                {
                    val = (short)Math.Clamp(sample * 32768.0, -32768.0, 0.0);
                }
                writer.Write(val);
            }
            else if (bitDepth == WavBitDepth.Bits24)
            {
                int val;
                if (sample >= 0)
                {
                    val = (int)Math.Clamp(sample * 8388607.0, 0.0, 8388607.0);
                }
                else
                {
                    val = (int)Math.Clamp(sample * 8388608.0, -8388608.0, 0.0);
                }
                writer.Write((byte)(val & 0xFF));
                writer.Write((byte)((val >> 8) & 0xFF));
                writer.Write((byte)((val >> 16) & 0xFF));
            }
            else if (bitDepth == WavBitDepth.Bits32Float)
            {
                writer.Write((float)sample);
            }
        }
    }
}
