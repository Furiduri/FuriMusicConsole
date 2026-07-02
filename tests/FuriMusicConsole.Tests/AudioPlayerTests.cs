using System;
using Xunit;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.CLI.Audio;
using NAudio.Wave;

namespace FuriMusicConsole.Tests;

public class AudioPlayerTests
{
    [Fact]
    public void AudioPlayer_InitializesWithCorrectWaveFormat()
    {
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var player = new AudioPlayer(sequencer, mixer, envelope);

        Assert.NotNull(player.WaveFormat);
        Assert.Equal(44100, player.WaveFormat.SampleRate);
        Assert.Equal(2, player.WaveFormat.Channels);
    }

    [Fact]
    public void AudioPlayer_OutputsSilenceWhenNotPlaying()
    {
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var player = new AudioPlayer(sequencer, mixer, envelope);

        // Player is initialized as paused/stopped, should output silence (0.0f)
        float[] buffer = new float[100];
        int read = player.Read(buffer, 0, buffer.Length);

        Assert.Equal(buffer.Length, read);
        foreach (var sample in buffer)
        {
            Assert.Equal(0.0f, sample);
        }
    }

    [Fact]
    public void AudioPlayer_TriggersNoteOnPlayback()
    {
        var sequencer = new Sequencer();
        sequencer.Steps[0] = "A4"; // 440 Hz
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope
        {
            AttackTime = 0.01f,
            DecayTime = 0.01f,
            SustainLevel = 1.0f,
            ReleaseTime = 0.01f
        };
        var player = new AudioPlayer(sequencer, mixer, envelope);

        player.Play();

        float[] buffer = new float[100];
        int read = player.Read(buffer, 0, buffer.Length);

        Assert.Equal(buffer.Length, read);
        // Since a note is playing, some samples should be non-zero
        bool hasNonZero = false;
        foreach (var sample in buffer)
        {
            if (Math.Abs(sample) > 0.0001f)
            {
                hasNonZero = true;
                break;
            }
        }
        Assert.True(hasNonZero, "Expected non-zero samples when note is playing.");
    }

    [Fact]
    public void AudioPlayer_VolumeScalingApplied()
    {
        var sequencer = new Sequencer();
        sequencer.Steps[0] = "A4";
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope
        {
            AttackTime = 0.0f,
            DecayTime = 0.0f,
            SustainLevel = 1.0f,
            ReleaseTime = 0.0f
        };
        
        var player1 = new AudioPlayer(sequencer, mixer, envelope);
        player1.Volume = 0.5f;
        player1.Play();

        var player2 = new AudioPlayer(sequencer, mixer, envelope);
        player2.Volume = 1.0f;
        player2.Play();

        float[] buffer1 = new float[100];
        float[] buffer2 = new float[100];

        // Reset mixer and make sure both produce identical notes but different volumes
        player1.Read(buffer1, 0, buffer1.Length);
        
        // Reset mixer for player 2
        mixer.Reset();
        player2.Read(buffer2, 0, buffer2.Length);

        // Find the first non-zero sample in both and verify ratio is close to 0.5
        bool checkedSample = false;
        for (int i = 0; i < buffer1.Length; i++)
        {
            if (Math.Abs(buffer2[i]) > 0.01f)
            {
                Assert.Equal(0.5f, Math.Abs(buffer1[i] / buffer2[i]), 2);
                checkedSample = true;
                break;
            }
        }
        Assert.True(checkedSample);
    }
}
