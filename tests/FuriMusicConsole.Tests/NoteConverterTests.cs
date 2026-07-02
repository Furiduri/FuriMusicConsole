using System;
using Xunit;
using FuriMusicConsole.Core.Theory;

namespace FuriMusicConsole.Tests;

public class NoteConverterTests
{
    [Theory]
    [InlineData(69, 440.0)]
    [InlineData(60, 261.626)]
    [InlineData(0, 8.176)]
    [InlineData(127, 12543.854)]
    public void NoteToFrequency_ValidMidiNotes_ReturnsCorrectFrequency(int note, double expectedFrequency)
    {
        double actual = NoteConverter.NoteToFrequency(note);
        Assert.Equal(expectedFrequency, actual, 3); // 3 decimal places tolerance
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(128)]
    [InlineData(-999)]
    [InlineData(999)]
    public void NoteToFrequency_OutOfRangeMidiNotes_ThrowsArgumentOutOfRangeException(int note)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NoteConverter.NoteToFrequency(note));
    }

    [Theory]
    [InlineData("C4", 60)]
    [InlineData("c4", 60)]
    [InlineData("A#4", 70)]
    [InlineData("a#4", 70)]
    [InlineData("Gb3", 54)]
    [InlineData("C-1", 0)]
    [InlineData("G9", 127)]
    [InlineData("F#9", 126)]
    public void ParseNoteName_ValidNoteNames_ReturnsCorrectMidiNote(string noteName, int expectedNote)
    {
        int actual = NoteConverter.ParseNoteName(noteName);
        Assert.Equal(expectedNote, actual);
    }

    [Theory]
    [InlineData("H4")]
    [InlineData("C-2")]
    [InlineData("A9")]
    [InlineData("G#9")]
    [InlineData("C")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ParseNoteName_InvalidOrOutOfBoundsNotes_ThrowsFormatException(string? noteName)
    {
        Assert.Throws<FormatException>(() => NoteConverter.ParseNoteName(noteName));
    }

    [Fact]
    public void GenerateScale_MajorScale_ReturnsCorrectMidiNotes()
    {
        int[] expected = { 60, 62, 64, 65, 67, 69, 71, 72 };
        int[] actual = NoteConverter.GenerateScale(60, "Major");
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GenerateScale_NaturalMinorScale_ReturnsCorrectMidiNotes()
    {
        int[] expected = { 60, 62, 63, 65, 67, 68, 70, 72 };
        int[] actual = NoteConverter.GenerateScale(60, "Natural Minor");
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("major")]
    [InlineData("MAJOR")]
    [InlineData("natural minor")]
    [InlineData("Natural Minor")]
    public void GenerateScale_CaseInsensitiveScaleTypes_ReturnsCorrectNotes(string scaleType)
    {
        int[] actual = NoteConverter.GenerateScale(60, scaleType);
        Assert.NotEmpty(actual);
    }

    [Fact]
    public void GenerateScale_InvalidScaleType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => NoteConverter.GenerateScale(60, "Harmonic Minor"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(128)]
    public void GenerateScale_MidiNoteOutOfRange_ThrowsArgumentOutOfRangeException(int rootNote)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NoteConverter.GenerateScale(rootNote, "Major"));
    }

    [Fact]
    public void GenerateChord_MajorTriad_ReturnsCorrectMidiNotes()
    {
        int[] expected = { 60, 64, 67 };
        int[] actual = NoteConverter.GenerateChord(60, "Major Triad");
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GenerateChord_MinorTriad_ReturnsCorrectMidiNotes()
    {
        int[] expected = { 60, 63, 67 };
        int[] actual = NoteConverter.GenerateChord(60, "Minor Triad");
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("major triad")]
    [InlineData("MAJOR TRIAD")]
    [InlineData("minor triad")]
    [InlineData("Minor Triad")]
    public void GenerateChord_CaseInsensitiveChordTypes_ReturnsCorrectNotes(string chordType)
    {
        int[] actual = NoteConverter.GenerateChord(60, chordType);
        Assert.NotEmpty(actual);
    }

    [Fact]
    public void GenerateChord_InvalidChordType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => NoteConverter.GenerateChord(60, "Suspended4"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(128)]
    public void GenerateChord_MidiNoteOutOfRange_ThrowsArgumentOutOfRangeException(int rootNote)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NoteConverter.GenerateChord(rootNote, "Major Triad"));
    }
}
