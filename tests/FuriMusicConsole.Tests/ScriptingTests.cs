using System;
using System.Threading.Tasks;
using Xunit;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Scripting;

namespace FuriMusicConsole.Tests;

public class ScriptingTests
{
    [Fact]
    public async Task ExecuteAsync_UpdatesGlobalsSuccessfully()
    {
        // Arrange
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var context = new SynthScriptContext(sequencer, mixer, envelope);
        var engine = new ScriptEngine(context);

        // Act
        var script = "Bpm = 140; SetOscillatorType(OscillatorType.Sawtooth); SetAdsr(0.2f, 0.3f, 0.4f, 0.5f); SetStep(0, \"C4\");";
        var result = await engine.ExecuteAsync(script);

        // Assert
        Assert.True(result.Success);
        Assert.Null(result.Exception);
        Assert.Empty(result.Errors);

        Assert.Equal(140.0, sequencer.BPM);
        Assert.Equal(OscillatorType.Sawtooth, context.ActiveOscillatorType);
        Assert.Equal(0.2f, envelope.AttackTime);
        Assert.Equal(0.3f, envelope.DecayTime);
        Assert.Equal(0.4f, envelope.SustainLevel);
        Assert.Equal(0.5f, envelope.ReleaseTime);
        Assert.Equal("C4", sequencer.Steps[0]);
    }

    [Fact]
    public async Task ExecuteAsync_InvalidSyntax_ReturnsFailureAndErrors()
    {
        // Arrange
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var context = new SynthScriptContext(sequencer, mixer, envelope);
        var engine = new ScriptEngine(context);

        // Act
        var script = "Bpm = invalid_syntax;";
        var result = await engine.ExecuteAsync(script);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Exception);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public async Task ExecuteAsync_RuntimeException_ReturnsFailureAndException()
    {
        // Arrange
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var context = new SynthScriptContext(sequencer, mixer, envelope);
        var engine = new ScriptEngine(context);

        // Act
        var script = "string s = null; int len = s.Length;";
        var result = await engine.ExecuteAsync(script);

        // Assert
        Assert.False(result.Success);
        Assert.NotNull(result.Exception);
        Assert.IsType<NullReferenceException>(result.Exception);
    }

    [Fact]
    public async Task SetOscillatorType_UpdatesMixerVoices()
    {
        // Arrange
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        mixer.Voices.Add(new SineOscillator { Frequency = 440f });
        mixer.Voices.Add(new TriangleOscillator { Frequency = 220f });
        var envelope = new AdsrEnvelope();
        var context = new SynthScriptContext(sequencer, mixer, envelope);
        var engine = new ScriptEngine(context);

        // Act
        var script = "SetOscillatorType(OscillatorType.Square);";
        var result = await engine.ExecuteAsync(script);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(2, mixer.Voices.Count);
        Assert.IsType<SquareOscillator>(mixer.Voices[0]);
        Assert.Equal(440f, mixer.Voices[0].Frequency);
        Assert.IsType<SquareOscillator>(mixer.Voices[1]);
        Assert.Equal(220f, mixer.Voices[1].Frequency);
    }

    [Fact]
    public void Warmup_DoesNotThrow()
    {
        // Arrange
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var context = new SynthScriptContext(sequencer, mixer, envelope);
        var engine = new ScriptEngine(context);

        // Act & Assert
        var exception = Record.Exception(() => engine.Warmup());
        Assert.Null(exception);
    }
}
