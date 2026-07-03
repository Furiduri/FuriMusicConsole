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

    [Fact]
    public void GetLoopBoundaries_CalculatesCorrectly()
    {
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var player = new AudioPlayer(sequencer, mixer, envelope);

        // Access the private/internal method GetLoopBoundaries via reflection
        var method = typeof(AudioPlayer).GetMethod("GetLoopBoundaries", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(method);

        // Case 1: Empty pattern (all steps null or empty)
        var resultEmpty = ((int start, int end))method.Invoke(player, null)!;
        Assert.Equal((0, 16), resultEmpty);

        // Case 2: Note at step index 5 (less than 16)
        sequencer.Steps[5] = "A4";
        var result5 = ((int start, int end))method.Invoke(player, null)!;
        Assert.Equal((0, 16), result5);

        // Case 3: Note at step index 20 (greater than 16)
        sequencer.Resize(24);
        sequencer.Steps[20] = "C5";
        var result20 = ((int start, int end))method.Invoke(player, null)!;
        Assert.Equal((0, 21), result20);
    }


    [Fact]
    public void AudioPlayer_RestNote_TriggersEnvelopeRelease()
    {
        var sequencer = new Sequencer();
        sequencer.Steps[0] = "A4";
        sequencer.Steps[1] = "r"; // Rest
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope
        {
            AttackTime = 0.0f,
            DecayTime = 0.0f,
            SustainLevel = 1.0f,
            ReleaseTime = 0.5f
        };
        var player = new AudioPlayer(sequencer, mixer, envelope);

        player.Play();

        // Use a tiny buffer or step-by-step reads to trigger step 0 then step 1
        // We can check if step index progresses and note triggers release.
        // Step duration is sequencer.GetStepDurationInSamples()
        int stepSamples = (int)sequencer.GetStepDurationInSamples();
        float[] buffer = new float[stepSamples * 4];
        
        // Read to play step 0
        player.Read(buffer, 0, stepSamples * 2);
        
        // At this point, a note is triggered.
        // Let's verify _noteIsTriggered field via reflection
        var triggeredField = typeof(AudioPlayer).GetField("_noteIsTriggered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(triggeredField);
        Assert.True((bool)triggeredField.GetValue(player)!);

        // Read to transition to step 1 ("r")
        player.Read(buffer, stepSamples * 2, stepSamples * 2);

        // Now, _noteIsTriggered should be false because of the rest note "r"
        Assert.False((bool)triggeredField.GetValue(player)!);

        // Let's verify release time is set
        var releaseTimeField = typeof(AudioPlayer).GetField("_noteReleaseTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(releaseTimeField);
        double releaseTime = (double)releaseTimeField.GetValue(player)!;
        Assert.True(releaseTime > 0.0);
    }
}

