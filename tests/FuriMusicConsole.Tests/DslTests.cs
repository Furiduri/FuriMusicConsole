using System;
using System.Collections.Generic;
using FuriMusicConsole.Core.DSL;
using FuriMusicConsole.Core.DSP;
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
    [Fact]
    public void GetNestingDepth_SimpleDsl_ReturnsOne()
    {
        var dsl = "bpm 120\nstep 0 A4";
        int depth = DslParser.GetNestingDepth(dsl, _ => null, _ => null, new HashSet<string>());
        Assert.Equal(1, depth);
    }

    [Fact]
    public void GetNestingDepth_TwoLevels_ReturnsTwo()
    {
        var parentDsl = "step 0 slot(1)";
        var childDsl = "step 0 A4";

        int depth = DslParser.GetNestingDepth(
            parentDsl,
            idx => idx == 1 ? childDsl : null,
            _ => null,
            new HashSet<string>()
        );

        Assert.Equal(2, depth);
    }

    [Fact]
    public void GetNestingDepth_ThreeLevels_ReturnsThree()
    {
        var dsl1 = "step 0 slot(2)";
        var dsl2 = "step 0 file(child.txt)";
        var dsl3 = "step 0 A4";

        int depth = DslParser.GetNestingDepth(
            dsl1,
            idx => idx == 2 ? dsl2 : null,
            path => path == "child.txt" ? dsl3 : null,
            new HashSet<string>()
        );

        Assert.Equal(3, depth);
    }

    [Fact]
    public void GetNestingDepth_FourLevels_ReturnsFour()
    {
        var dsl1 = "step 0 slot(2)";
        var dsl2 = "step 0 slot(3)";
        var dsl3 = "step 0 slot(4)";
        var dsl4 = "step 0 A4";

        int depth = DslParser.GetNestingDepth(
            dsl1,
            idx => {
                if (idx == 2) return dsl2;
                if (idx == 3) return dsl3;
                if (idx == 4) return dsl4;
                return null;
            },
            _ => null,
            new HashSet<string>()
        );

        Assert.Equal(4, depth);
    }

    [Fact]
    public void GetNestingDepth_CircularDependency_BreaksCycleAndDoesNotInfiniteLoop()
    {
        var dsl1 = "step 0 slot(1)";
        var dsl2 = "step 0 slot(0)";

        int depth = DslParser.GetNestingDepth(
            dsl1,
            idx => {
                if (idx == 1) return dsl2;
                if (idx == 0) return dsl1;
                return null;
            },
            _ => null,
            new HashSet<string>()
        );

        // Circular loop detected, should stop traversing
        Assert.True(depth <= 3);
    }

    [Fact]
    public void Parse_BTxtAndCTxt_Succeeds()
    {
        string bPath = "../../../B.txt";
        string cPath = "../../../C.txt";
        if (System.IO.File.Exists(bPath) && System.IO.File.Exists(cPath))
        {
            var resultB = DslParser.Parse(System.IO.File.ReadAllText(bPath));
            var resultC = DslParser.Parse(System.IO.File.ReadAllText(cPath));
            Assert.True(resultB.Success);
            Assert.Empty(resultB.Errors);
            Assert.True(resultC.Success);
            Assert.Empty(resultC.Errors);
        }
    }

    [Fact]
    public void Play_B_ProducesAudio()
    {
        string bPath = "../../../B.txt";
        if (System.IO.File.Exists(bPath))
        {
            var parsed = DslParser.Parse(System.IO.File.ReadAllText(bPath));
            Assert.True(parsed.Success);
            
            var player = new NestedSequencerPlayer();
            player.Trigger(parsed, 120.0, 1.0f, false, false, (_, _, _) => {}, 1, "B.txt");
            Assert.True(player.IsActive);
            
            float[] buffer = new float[2048];
            player.Read(buffer, 0, buffer.Length, 44100.0);
            
            bool hasAudio = false;
            foreach (float s in buffer)
            {
                if (Math.Abs(s) > 0.0001f)
                {
                    hasAudio = true;
                    break;
                }
            }
            Assert.True(hasAudio, "B.txt should produce non-zero audio samples!");
        }
    }

    [Fact]
    public void Play_C_ProducesAudio()
    {
        string cPath = "../../../C.txt";
        if (System.IO.File.Exists(cPath))
        {
            var parsed = DslParser.Parse(System.IO.File.ReadAllText(cPath));
            Assert.True(parsed.Success);
            
            var player = new NestedSequencerPlayer();
            player.Trigger(parsed, 69.0, 1.0f, false, false, (_, _, _) => {}, 1, "C.txt");
            Assert.True(player.IsActive);
            
            float[] buffer = new float[2048];
            int loopCount = 0;
            bool hasAudio = false;
            float maxSampleVal = 0.0f;
            while (player.IsActive && loopCount < 1000)
            {
                player.Read(buffer, 0, buffer.Length, 44100.0);
                foreach (float s in buffer)
                {
                    float absS = Math.Abs(s);
                    if (absS > maxSampleVal)
                    {
                        maxSampleVal = absS;
                    }
                    if (absS > 0.0001f)
                    {
                        hasAudio = true;
                    }
                }
                loopCount++;
            }
            Assert.True(hasAudio, "C.txt should produce non-zero audio samples!");
            Assert.True(maxSampleVal > 0.1f, $"Max sample value generated was too quiet: {maxSampleVal}");
        }
    }

    [Fact]
    public void Test_C_Parsing_Details()
    {
        string cPath = "../../../C.txt";
        if (System.IO.File.Exists(cPath))
        {
            var parsed = DslParser.Parse(System.IO.File.ReadAllText(cPath));
            Assert.True(parsed.Success);
            foreach (var kvp in parsed.StepUpdates)
            {
                if (kvp.Value != null)
                {
                    if (!kvp.Value.StartsWith("slot(") && !kvp.Value.StartsWith("file("))
                    {
                        int midiNote = FuriMusicConsole.Core.Theory.NoteConverter.ParseNoteName(kvp.Value);
                        Assert.True(midiNote >= 0 && midiNote <= 127);
                    }
                }
            }
        }
    }

    [Fact]
    public void Parse_MmlDirective_Succeeds()
    {
        var input = "bpm 120\nmml o4 l4 c d e f g r a b";
        var result = DslParser.Parse(input);
        Assert.True(result.Success);
        Assert.Equal(120.0, result.Bpm);
        Assert.Equal("C4", result.StepUpdates[0]);
        Assert.Equal("D4", result.StepUpdates[4]);
        Assert.Equal("E4", result.StepUpdates[8]);
        Assert.Equal("F4", result.StepUpdates[12]);
        Assert.Equal("G4", result.StepUpdates[16]);
        Assert.Null(result.StepUpdates[20]);
        Assert.Equal("A4", result.StepUpdates[24]);
        Assert.Equal("B4", result.StepUpdates[28]);
    }

    [Fact]
    public void Parse_MmlDirective_SupportsNesting()
    {
        var input = "mml o4 l4 c file(B.txt) g";
        var result = DslParser.Parse(input);
        Assert.True(result.Success);
        Assert.Equal("C4", result.StepUpdates[0]);
        Assert.Equal("file(B.txt)", result.StepUpdates[4]);
        Assert.Equal("G4", result.StepUpdates[8]);
    }

    [Fact]
    public void Play_C2_ProducesAudio()
    {
        string c2Path = "../../../C2.txt";
        if (System.IO.File.Exists(c2Path))
        {
            var parsed = DslParser.Parse(System.IO.File.ReadAllText(c2Path));
            Assert.True(parsed.Success);
            Assert.Empty(parsed.Errors);
            
            var player = new NestedSequencerPlayer();
            player.Trigger(parsed, 69.0, 1.0f, false, false, (_, _, _) => {}, 1, "C2.txt");
            Assert.True(player.IsActive);
            
            float[] buffer = new float[2048];
            player.Read(buffer, 0, buffer.Length, 44100.0);
            
            bool hasAudio = false;
            foreach (float s in buffer)
            {
                if (Math.Abs(s) > 0.0001f)
                {
                    hasAudio = true;
                    break;
                }
            }
            Assert.True(hasAudio, "C2.txt should produce non-zero audio samples!");
        }
    }

    [Fact]
    public void Parse_MmlFlatAndTie_Succeeds()
    {
        var input = "mml o4 l4 c- & d";
        var result = DslParser.Parse(input);
        Assert.True(result.Success);
        Assert.Equal("Cb4", result.StepUpdates[0]);
        Assert.Equal("D4", result.StepUpdates[4]);
    }
}
