using System;
using Xunit;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.CLI.Audio;

namespace FuriMusicConsole.Tests;

public class SyncSlotSequencingTests
{
    [Fact]
    public void Players_Implement_IActivePlayer()
    {
        var samplePlayer = new SamplePlayer();
        var nestedPlayer = new NestedSequencerPlayer();

        Assert.True(samplePlayer is IActivePlayer, "SamplePlayer should implement IActivePlayer");
        Assert.True(nestedPlayer is IActivePlayer, "NestedSequencerPlayer should implement IActivePlayer");
    }

    [Fact]
    public void Mixer_TriggerSample_ReturnsPlayerOrNull()
    {
        var mixer = new Mixer();
        float[] buffer = new float[100];

        // Trigger up to the polyphony limit (16)
        for (int i = 0; i < 16; i++)
        {
            var player = mixer.TriggerSample(buffer, 1.0f, false, false);
            Assert.NotNull(player);
            Assert.True(player.IsActive);
        }

        // 17th should return null
        var extraPlayer = mixer.TriggerSample(buffer, 1.0f, false, false);
        Assert.Null(extraPlayer);
    }

    [Fact]
    public void Mixer_TriggerNested_ReturnsPlayerOrNull()
    {
        var mixer = new Mixer();
        var dslData = FuriMusicConsole.Core.DSL.DslParser.Parse("bpm 120");

        // Trigger up to the polyphony limit (8)
        for (int i = 0; i < 8; i++)
        {
            var player = mixer.TriggerNested(dslData, 120.0, 1.0f, false, false, (dir, pbpm, lvl) => { }, 1, $"Nested {i}");
            Assert.NotNull(player);
            Assert.True(player.IsActive);
        }

        // 9th should return null
        var extraPlayer = mixer.TriggerNested(dslData, 120.0, 1.0f, false, false, (dir, pbpm, lvl) => { }, 1, "Nested Extra");
        Assert.Null(extraPlayer);
    }

    [Fact]
    public void AudioPlayer_StepProgression_GatedDuringActivePlayer()
    {
        var sequencer = new Sequencer();
        sequencer.BPM = 120.0;
        sequencer.StepsPerBeat = 4;
        // Step 0 triggers a sample slot, Step 1 has a note "C4"
        sequencer.Steps[0] = "slot(0)";
        sequencer.Steps[1] = "C4";

        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var player = new AudioPlayer(sequencer, mixer, envelope);

        // Put a WAV sample in slot 0. Let's make it 88200 float values (1 second at 44.1kHz stereo, so 44100 frames)
        // With BPM=120, steps_per_beat=4, 1 step is (60 / 480) * 44100 = 5512.5 frames.
        // The sample has 44100 frames, which spans multiple steps, so it should gate progression.
        float[] wavBuffer = new float[88200];
        // fill with non-zero to make it valid or just zeros
        var slot = new SoundSlot(wavBuffer, 44100, 2);
        player.SetSlot(0, slot);

        player.Play();

        // Read samples to transition to Step 0 and trigger the slot
        float[] outBuffer = new float[200];
        player.Read(outBuffer, 0, outBuffer.Length);

        Assert.Equal(0, player.CurrentStepIndex);

        // Since the triggered player is active, even if we read more than a step's worth of samples, we should not progress.
        // A step is 5512.5 frames (11025 floats). Let's read 12000 floats.
        float[] largeBuffer = new float[12000];
        player.Read(largeBuffer, 0, largeBuffer.Length);

        // We should still be on Step 0!
        Assert.Equal(0, player.CurrentStepIndex);

        // Now, reset or let the sample finish. To finish, we can stop the sample or read enough samples.
        // We read 200 floats, then 12000 floats. Remaining = 88200 - 12200 = 76000 floats.
        float[] remainingBuffer = new float[76000];
        player.Read(remainingBuffer, 0, remainingBuffer.Length);

        // Now the sample is completed, the player is inactive.
        // The very next Read should progress the step sequencer because _stepSampleCounter is >= stepDuration and the active player is done.
        float[] finalBuffer = new float[2];
        player.Read(finalBuffer, 0, finalBuffer.Length);

        Assert.Equal(1, player.CurrentStepIndex);
    }
}
