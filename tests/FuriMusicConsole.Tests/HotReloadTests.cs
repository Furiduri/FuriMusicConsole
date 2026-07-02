using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Xunit;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Scripting;

namespace FuriMusicConsole.Tests;

public class HotReloadTests
{
    [Fact]
    public void CollectibleAssemblyLoadContext_LoadsAndUnloadsCleanly()
    {
        // Arrange
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var context = new SynthScriptContext(sequencer, mixer, envelope);
        var engine = new ScriptEngine(context);

        // We run compilation and execution in a separate non-inlinable method to ensure
        // all references to the loaded assembly are popped from the stack/registers.
        var (alcWeakRef, result) = ExecuteInCollectibleContext(engine);

        // Assert compilation succeeded
        Assert.True(result.Success);

        // Unload to clear the strong reference inside the engine
        engine.UnloadCurrentAlc();

        // Act - Force GC to collect the unloaded assembly load context
        for (int i = 0; i < 10 && alcWeakRef.IsAlive; i++)
        {
            GC.Collect(2, GCCollectionMode.Forced, blocking: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true);
        }

        // Assert that the AssemblyLoadContext has been garbage collected
        Assert.False(alcWeakRef.IsAlive, "The collectible assembly load context was not unloaded/collected.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private (WeakReference alcWeakRef, ScriptResult result) ExecuteInCollectibleContext(ScriptEngine engine)
    {
        string code = @"
using FuriMusicConsole.Scripting;

public class LiveTrack
{
    public void Run(SynthScriptContext context)
    {
        context.Bpm = 180;
        context.SetStep(0, ""C4"");
    }
}
";
        var result = engine.LoadAndRunTrack(code, out var alcWeakRef);
        return (alcWeakRef!, result);
    }

    [Fact]
    public void HotReload_UpdatesSequencerStepValuesDynamically()
    {
        // Arrange
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var context = new SynthScriptContext(sequencer, mixer, envelope);
        var engine = new ScriptEngine(context);

        string code1 = @"
using FuriMusicConsole.Scripting;

public class LiveTrack
{
    public void Run(SynthScriptContext context)
    {
        context.Bpm = 110;
        context.SetStep(1, ""E4"");
    }
}
";

        string code2 = @"
using FuriMusicConsole.Scripting;

public class LiveTrack
{
    public void Run(SynthScriptContext context)
    {
        context.Bpm = 150;
        context.SetStep(1, ""G4"");
    }
}
";

        // Act 1 - Load first version
        var result1 = engine.LoadAndRunTrack(code1, out _);

        // Assert 1
        Assert.True(result1.Success);
        Assert.Equal(110.0, sequencer.BPM);
        Assert.Equal("E4", sequencer.Steps[1]);

        // Act 2 - Hot reload with second version
        var result2 = engine.LoadAndRunTrack(code2, out _);

        // Assert 2
        Assert.True(result2.Success);
        Assert.Equal(150.0, sequencer.BPM);
        Assert.Equal("G4", sequencer.Steps[1]);
    }
}
