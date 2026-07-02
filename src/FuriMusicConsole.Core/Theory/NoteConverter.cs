using System;
using System.Text.RegularExpressions;

namespace FuriMusicConsole.Core.Theory;

public static class NoteConverter
{
    private static readonly Regex NoteRegex = new Regex(@"^([A-Ga-g])(#|b)?(-?\d+)$", RegexOptions.Compiled);

    public static double NoteToFrequency(int note)
    {
        if (note < 0 || note > 127)
        {
            throw new ArgumentOutOfRangeException(nameof(note), "MIDI note must be between 0 and 127.");
        }
        return 440.0 * Math.Pow(2.0, (note - 69.0) / 12.0);
    }

    public static int ParseNoteName(string? noteName)
    {
        if (noteName == null)
        {
            throw new FormatException("Note name cannot be null.");
        }

        var match = NoteRegex.Match(noteName.Trim());
        if (!match.Success)
        {
            throw new FormatException($"Invalid note name format: '{noteName}'");
        }

        string letter = match.Groups[1].Value.ToUpperInvariant();
        string accidental = match.Groups[2].Value;
        string octaveStr = match.Groups[3].Value;

        if (!int.TryParse(octaveStr, out int octave))
        {
            throw new FormatException($"Invalid octave number: '{octaveStr}'");
        }

        int offset = letter switch
        {
            "C" => 0,
            "D" => 2,
            "E" => 4,
            "F" => 5,
            "G" => 7,
            "A" => 9,
            "B" => 11,
            _ => throw new FormatException($"Invalid note letter: '{letter}'")
        };

        if (accidental == "#")
        {
            offset += 1;
        }
        else if (accidental == "b")
        {
            offset -= 1;
        }

        int note = (octave + 1) * 12 + offset;

        if (note < 0 || note > 127)
        {
            throw new FormatException($"MIDI note {note} (from '{noteName}') is out of range [0, 127].");
        }

        return note;
    }

    public static int[] GenerateScale(int rootNote, string scaleType)
    {
        if (rootNote < 0 || rootNote > 127)
        {
            throw new ArgumentOutOfRangeException(nameof(rootNote), "Root MIDI note must be between 0 and 127.");
        }
        if (scaleType == null)
        {
            throw new ArgumentException("Scale type cannot be null.", nameof(scaleType));
        }

        int[] intervals = scaleType.ToLowerInvariant() switch
        {
            "major" => new[] { 0, 2, 4, 5, 7, 9, 11, 12 },
            "natural minor" => new[] { 0, 2, 3, 5, 7, 8, 10, 12 },
            _ => throw new ArgumentException($"Unsupported scale type: '{scaleType}'", nameof(scaleType))
        };

        int[] result = new int[intervals.Length];
        for (int i = 0; i < intervals.Length; i++)
        {
            result[i] = rootNote + intervals[i];
        }
        return result;
    }

    public static int[] GenerateChord(int rootNote, string chordType)
    {
        if (rootNote < 0 || rootNote > 127)
        {
            throw new ArgumentOutOfRangeException(nameof(rootNote), "Root MIDI note must be between 0 and 127.");
        }
        if (chordType == null)
        {
            throw new ArgumentException("Chord type cannot be null.", nameof(chordType));
        }

        int[] intervals = chordType.ToLowerInvariant() switch
        {
            "major triad" => new[] { 0, 4, 7 },
            "minor triad" => new[] { 0, 3, 7 },
            _ => throw new ArgumentException($"Unsupported chord type: '{chordType}'", nameof(chordType))
        };

        int[] result = new int[intervals.Length];
        for (int i = 0; i < intervals.Length; i++)
        {
            result[i] = rootNote + intervals[i];
        }
        return result;
    }
}
