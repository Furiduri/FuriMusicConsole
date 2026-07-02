using System;
using System.IO;

namespace FuriMusicConsole.Core.IO;

public static class WavImporter
{
    public static float[] Import(byte[] fileData)
    {
        using var ms = new MemoryStream(fileData);
        using var reader = new BinaryReader(ms);

        if (reader.ReadUInt32() != 0x46464952) // "RIFF"
            throw new InvalidDataException("Invalid WAV: missing RIFF header");

        reader.ReadUInt32(); // ChunkSize

        if (reader.ReadUInt32() != 0x45564157) // "WAVE"
            throw new InvalidDataException("Invalid WAV: missing WAVE format");

        int channels = 0;
        int sampleRate = 0;
        int bitsPerSample = 0;
        int audioFormat = 0;
        float[]? rawSamples = null;

        while (ms.Position < ms.Length)
        {
            if (ms.Position + 8 > ms.Length)
                break;

            uint chunkId = reader.ReadUInt32();
            uint chunkSize = reader.ReadUInt32();

            if (chunkId == 0x20746d66) // "fmt "
            {
                audioFormat = reader.ReadUInt16();
                channels = reader.ReadUInt16();
                sampleRate = (int)reader.ReadUInt32();
                reader.ReadUInt32(); // ByteRate
                reader.ReadUInt16(); // BlockAlign
                bitsPerSample = reader.ReadUInt16();

                // Skip any remaining bytes in the fmt chunk
                if (chunkSize > 16)
                {
                    reader.ReadBytes((int)(chunkSize - 16));
                }
            }
            else if (chunkId == 0x61746164) // "data"
            {
                if (channels == 0 || sampleRate == 0)
                    throw new InvalidDataException("Invalid WAV: data chunk appeared before fmt chunk");

                byte[] dataBytes = reader.ReadBytes((int)chunkSize);
                rawSamples = ConvertToFloat(dataBytes, audioFormat, bitsPerSample);
            }
            else
            {
                // Skip chunk
                if (ms.Position + chunkSize <= ms.Length)
                {
                    ms.Position += chunkSize;
                }
                else
                {
                    break;
                }
            }
        }

        if (rawSamples == null)
            throw new InvalidDataException("Invalid WAV: missing data chunk");

        return ResampleAndNormalize(rawSamples, channels, sampleRate);
    }

    private static float[] ConvertToFloat(byte[] bytes, int audioFormat, int bitsPerSample)
    {
        int bytesPerSample = bitsPerSample / 8;
        int sampleCount = bytes.Length / bytesPerSample;
        float[] samples = new float[sampleCount];

        if (audioFormat == 1) // PCM
        {
            if (bitsPerSample == 8)
            {
                for (int i = 0; i < sampleCount; i++)
                {
                    samples[i] = (bytes[i] - 128f) / 128f;
                }
            }
            else if (bitsPerSample == 16)
            {
                for (int i = 0; i < sampleCount; i++)
                {
                    short val = BitConverter.ToInt16(bytes, i * 2);
                    samples[i] = val / 32768f;
                }
            }
            else if (bitsPerSample == 24)
            {
                for (int i = 0; i < sampleCount; i++)
                {
                    int idx = i * 3;
                    int val = (bytes[idx] | (bytes[idx + 1] << 8) | (bytes[idx + 2] << 16));
                    if ((val & 0x800000) != 0) // sign extend
                    {
                        val |= unchecked((int)0xFF000000);
                    }
                    samples[i] = val / 8388608f;
                }
            }
            else if (bitsPerSample == 32)
            {
                for (int i = 0; i < sampleCount; i++)
                {
                    int val = BitConverter.ToInt32(bytes, i * 4);
                    samples[i] = val / 2147483648f;
                }
            }
            else
            {
                throw new NotSupportedException($"Unsupported bits per sample: {bitsPerSample}");
            }
        }
        else if (audioFormat == 3) // IEEE Float
        {
            if (bitsPerSample == 32)
            {
                for (int i = 0; i < sampleCount; i++)
                {
                    samples[i] = BitConverter.ToSingle(bytes, i * 4);
                }
            }
            else
            {
                throw new NotSupportedException($"Unsupported bits per sample for float format: {bitsPerSample}");
            }
        }
        else
        {
            throw new NotSupportedException($"Unsupported audio format: {audioFormat}");
        }

        return samples;
    }

    private static float[] ResampleAndNormalize(float[] inputBuffer, int inputChannels, int inputSampleRate, int targetChannels = 2, int targetSampleRate = 44100)
    {
        // First, convert input channels to target channels (mono -> stereo, or stereo -> stereo, etc.)
        float[] stereoBuffer;
        if (inputChannels == 1)
        {
            // Mono to stereo
            stereoBuffer = new float[inputBuffer.Length * 2];
            for (int i = 0; i < inputBuffer.Length; i++)
            {
                stereoBuffer[i * 2] = inputBuffer[i];
                stereoBuffer[i * 2 + 1] = inputBuffer[i];
            }
        }
        else if (inputChannels == 2)
        {
            stereoBuffer = inputBuffer;
        }
        else
        {
            // More channels, take first two
            stereoBuffer = new float[(inputBuffer.Length / inputChannels) * 2];
            for (int i = 0; i < inputBuffer.Length / inputChannels; i++)
            {
                stereoBuffer[i * 2] = inputBuffer[i * inputChannels];
                stereoBuffer[i * 2 + 1] = inputBuffer[i * inputChannels + 1];
            }
        }

        if (inputSampleRate == targetSampleRate)
        {
            return stereoBuffer;
        }

        // Resample using linear interpolation
        double ratio = (double)inputSampleRate / targetSampleRate;
        int inputFrames = stereoBuffer.Length / 2;
        int targetFrames = (int)Math.Round(inputFrames / ratio);
        float[] outputBuffer = new float[targetFrames * 2];

        for (int i = 0; i < targetFrames; i++)
        {
            double inputIndex = i * ratio;
            int index1 = (int)Math.Floor(inputIndex);
            int index2 = index1 + 1;
            float t = (float)(inputIndex - index1);

            if (index1 >= inputFrames) index1 = inputFrames - 1;
            if (index2 >= inputFrames) index2 = inputFrames - 1;

            // Left channel
            float left1 = stereoBuffer[index1 * 2];
            float left2 = stereoBuffer[index2 * 2];
            outputBuffer[i * 2] = left1 + (left2 - left1) * t;

            // Right channel
            float right1 = stereoBuffer[index1 * 2 + 1];
            float right2 = stereoBuffer[index2 * 2 + 1];
            outputBuffer[i * 2 + 1] = right1 + (right2 - right1) * t;
        }

        return outputBuffer;
    }
}
