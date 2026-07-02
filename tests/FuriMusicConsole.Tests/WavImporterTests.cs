using System;
using System.IO;
using FuriMusicConsole.Core.IO;
using Xunit;

namespace FuriMusicConsole.Tests;

public class WavImporterTests
{
    private byte[] CreateMockWav(ushort channels, uint sampleRate, ushort bitsPerSample, bool isFloat, int numSamples)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(new char[] { 'R', 'I', 'F', 'F' });
        writer.Write(0); // overall size
        writer.Write(new char[] { 'W', 'A', 'V', 'E' });
        writer.Write(new char[] { 'f', 'm', 't', ' ' });
        writer.Write(16); // subchunk size
        writer.Write((ushort)(isFloat ? 3 : 1)); // audio format
        writer.Write(channels);
        writer.Write(sampleRate);
        writer.Write((uint)(sampleRate * channels * (bitsPerSample / 8))); // byte rate
        writer.Write((ushort)(channels * (bitsPerSample / 8))); // block align
        writer.Write(bitsPerSample);
        writer.Write(new char[] { 'd', 'a', 't', 'a' });
        writer.Write(numSamples * channels * (bitsPerSample / 8)); // data chunk size

        for (int i = 0; i < numSamples * channels; i++)
        {
            if (isFloat)
            {
                writer.Write(0.0f);
            }
            else if (bitsPerSample == 16)
            {
                writer.Write((short)0);
            }
            else if (bitsPerSample == 8)
            {
                writer.Write((byte)128);
            }
        }

        long fileLength = ms.Length;
        ms.Position = 4;
        writer.Write((uint)(fileLength - 8));
        ms.Position = 0;
        return ms.ToArray();
    }

    [Fact]
    public void Import_Mono16BitPcm_ResamplesToStereo44100Float()
    {
        var wavBytes = CreateMockWav(1, 22050, 16, false, 22050); // 1 second at 22.05kHz mono
        var buffer = WavImporter.Import(wavBytes);

        Assert.NotNull(buffer);
        // Resampled from 22.05kHz mono to 44.1kHz stereo should double the frame count to ~44100, and stereo means double the floats
        Assert.True(buffer.Length > 80000 && buffer.Length < 90000);
    }

    [Fact]
    public void Import_StereoFloat32Bit_ResamplesCorrectly()
    {
        var wavBytes = CreateMockWav(2, 44100, 32, true, 44100); // 1 second at 44.1kHz stereo float
        var buffer = WavImporter.Import(wavBytes);

        Assert.NotNull(buffer);
        Assert.Equal(88200, buffer.Length); // 44100 frames * 2 channels
    }
}
