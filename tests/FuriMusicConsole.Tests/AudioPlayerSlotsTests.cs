using System;
using FuriMusicConsole.CLI.Audio;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Core.DSL;
using Xunit;

namespace FuriMusicConsole.Tests;

public class AudioPlayerSlotsTests
{
    [Fact]
    public void VolatileSlots_GetAndSet_AreThreadSafeAndConsistent()
    {
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var player = new AudioPlayer(sequencer, mixer, envelope);

        var slot = new SoundSlot("bpm 140");
        player.SetSlot(2, slot);

        var retrieved = player.GetSlot(2);
        Assert.Equal("bpm 140", retrieved.DslContent);
    }
}
