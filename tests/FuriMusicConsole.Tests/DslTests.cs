using System;
using System.Collections.Generic;
using FuriMusicConsole.Core.DSL;
using Xunit;

namespace FuriMusicConsole.Tests;

public class DslTests
{
    [Fact]
    public void Parse_BpmDirective_CaseInsensitive()
    {
        var inputLower = "bpm 135";
        var inputUpper = "BPM 142.5";

        var resultLower = DslParser.Parse(inputLower);
        var resultUpper = DslParser.Parse(inputUpper);

        Assert.True(resultLower.Success);
        Assert.Equal(135.0, resultLower.Bpm);
        Assert.True(resultUpper.Success);
        Assert.Equal(142.5, resultUpper.Bpm);
    }

    [Fact]
    public void Parse_OscillatorDirective_CaseInsensitive()
    {
        var input1 = "oscillator sine";
        var input2 = "OSCILLATOR Sawtooth";

        var result1 = DslParser.Parse(input1);
        var result2 = DslParser.Parse(input2);

        Assert.True(result1.Success);
        Assert.Equal("sine", result1.OscillatorType);
        Assert.True(result2.Success);
        Assert.Equal("sawtooth", result2.OscillatorType);
    }

    [Fact]
    public void Parse_AdsrDirective_CaseInsensitive()
    {
        var input = "ADSR 0.1 0.2 0.8 0.4";

        var result = DslParser.Parse(input);

        Assert.True(result.Success);
        Assert.NotNull(result.Adsr);
        Assert.Equal(0.1f, result.Adsr.Attack);
        Assert.Equal(0.2f, result.Adsr.Decay);
        Assert.Equal(0.8f, result.Adsr.Sustain);
        Assert.Equal(0.4f, result.Adsr.Release);
    }

    [Fact]
    public void Parse_VolumeDirective_CaseInsensitive()
    {
        var input = "volume 0.75";

        var result = DslParser.Parse(input);

        Assert.True(result.Success);
        Assert.Equal(0.75f, result.Volume);
    }

    [Fact]
    public void Parse_ClearDirectives_CaseInsensitive()
    {
        var resultClear = DslParser.Parse("clear");
        var resultCls = DslParser.Parse("CLS");

        Assert.True(resultClear.Success);
        Assert.True(resultClear.ClearSteps);
        Assert.True(resultCls.Success);
        Assert.True(resultCls.ClearSteps);
    }

    [Fact]
    public void Parse_StepDirectives_CaseInsensitive()
    {
        var input = "step 3 A4\nSTEP 7 C#5";

        var result = DslParser.Parse(input);

        Assert.True(result.Success);
        Assert.Equal(2, result.StepUpdates.Count);
        Assert.Equal("A4", result.StepUpdates[3]);
        Assert.Equal("C#5", result.StepUpdates[7]);
    }

    [Fact]
    public void Parse_InvalidFormatting_SafelyIgnored()
    {
        // Legacy C# or random lines should be captured as errors but not crash the parser
        var input = "var x = 12;\nrandom garbage\nbpm 120";

        var result = DslParser.Parse(input);

        Assert.True(result.Success); // parser as a whole succeeds because it ignores invalid lines
        Assert.Equal(120.0, result.Bpm);
        Assert.Equal(2, result.Errors.Count);
        Assert.Contains("var x = 12;", result.Errors[0]);
        Assert.Contains("random garbage", result.Errors[1]);
    }

    [Fact]
    public void Parse_TextSoundMacro_ValidMapping()
    {
        // 'A' is ASCII 65. 65 % 12 = 5. Index 5 is A4.
        // 'b' is ASCII 98. 98 % 12 = 2. Index 2 is D4.
        // 'c' is ASCII 99. 99 % 12 = 3. Index 3 is E4.
        var input = "text: Abc";

        var result = DslParser.Parse(input);

        Assert.True(result.Success);
        Assert.Equal(3, result.StepUpdates.Count);
        Assert.Equal("A4", result.StepUpdates[0]);
        Assert.Equal("D4", result.StepUpdates[1]);
        Assert.Equal("E4", result.StepUpdates[2]);
    }

    [Fact]
    public void Parse_TextSoundMacro_NonAlphanumericAsRest()
    {
        // 'A' (ASCII 65 % 12 = 5 -> A4)
        // ' ' (space, non-alphanumeric -> rest, step cleared/null)
        // 'B' (ASCII 66 % 12 = 6 -> C5)
        var input = "text: A B";

        var result = DslParser.Parse(input);

        Assert.True(result.Success);
        Assert.Equal(3, result.StepUpdates.Count);
        Assert.Equal("A4", result.StepUpdates[0]);
        Assert.Null(result.StepUpdates[1]);
        Assert.Equal("C5", result.StepUpdates[2]);
    }

    [Fact]
    public void Parse_TextSoundMacro_LongStringModuloWrapping()
    {
        // 'A' (ASCII 65 % 12 = 5 -> A4) at index 0
        // 'Q' (ASCII 81 % 12 = 9 -> G5) at index 16.
        // Index 16 wraps to 16 % 16 = 0, which should overwrite the note at step 0 from A4 to G5.
        var input = "text: ABCDEFGHIJKLMNOPQ";

        var result = DslParser.Parse(input);

        Assert.True(result.Success);
        // Step 0 must have the overwritten note 'G5'
        Assert.Equal("G5", result.StepUpdates[0]);
    }
}
