using System;
using System.Collections.Generic;
using System.Globalization;

namespace FuriMusicConsole.Core.DSL;

public class AdsrValues
{
    public float Attack { get; set; }
    public float Decay { get; set; }
    public float Sustain { get; set; }
    public float Release { get; set; }
}

public class DslParseResult
{
    public bool Success { get; set; }
    public double? Bpm { get; set; }
    public string? OscillatorType { get; set; }
    public float? Volume { get; set; }
    public AdsrValues? Adsr { get; set; }
    public bool ClearSteps { get; set; }
    public Dictionary<int, string?> StepUpdates { get; } = new();
    public List<string> Errors { get; } = new();
}

public static class DslParser
{
    private static readonly string[] PentatonicScale = new[]
    {
        "A3", "C4", "D4", "E4", "G4", "A4", "C5", "D5", "E5", "G5", "A5", "C6"
    };

    public static DslParseResult Parse(string content)
    {
        var result = new DslParseResult { Success = true };
        if (string.IsNullOrWhiteSpace(content))
        {
            return result;
        }

        var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();
            if (string.IsNullOrEmpty(trimmedLine))
            {
                continue;
            }

            try
            {
                var lowerLine = trimmedLine.ToLowerInvariant();

                if (lowerLine.StartsWith("bpm ", StringComparison.OrdinalIgnoreCase))
                {
                    var valStr = trimmedLine.Substring(4).Trim();
                    if (double.TryParse(valStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double bpm))
                    {
                        result.Bpm = bpm;
                    }
                    else
                    {
                        result.Errors.Add($"Invalid BPM value: '{trimmedLine}'");
                    }
                }
                else if (lowerLine.StartsWith("oscillator ", StringComparison.OrdinalIgnoreCase))
                {
                    var type = trimmedLine.Substring(11).Trim().ToLowerInvariant();
                    if (type == "sine" || type == "square" || type == "triangle" || type == "sawtooth")
                    {
                        result.OscillatorType = type;
                    }
                    else
                    {
                        result.Errors.Add($"Invalid oscillator type: '{trimmedLine}'");
                    }
                }
                else if (lowerLine.StartsWith("adsr ", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = trimmedLine.Substring(5).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 4 &&
                        float.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out float a) &&
                        float.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out float d) &&
                        float.TryParse(parts[2], NumberStyles.Any, CultureInfo.InvariantCulture, out float s) &&
                        float.TryParse(parts[3], NumberStyles.Any, CultureInfo.InvariantCulture, out float r))
                    {
                        result.Adsr = new AdsrValues { Attack = a, Decay = d, Sustain = s, Release = r };
                    }
                    else
                    {
                        result.Errors.Add($"Invalid ADSR parameters: '{trimmedLine}'");
                    }
                }
                else if (lowerLine.StartsWith("volume ", StringComparison.OrdinalIgnoreCase))
                {
                    var valStr = trimmedLine.Substring(7).Trim();
                    if (float.TryParse(valStr, NumberStyles.Any, CultureInfo.InvariantCulture, out float vol))
                    {
                        result.Volume = vol;
                    }
                    else
                    {
                        result.Errors.Add($"Invalid volume value: '{trimmedLine}'");
                    }
                }
                else if (lowerLine == "clear" || lowerLine == "cls")
                {
                    result.ClearSteps = true;
                }
                else if (lowerLine.StartsWith("step ", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = trimmedLine.Substring(5).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 2 && int.TryParse(parts[0], out int idx))
                    {
                        result.StepUpdates[idx] = parts[1];
                    }
                    else
                    {
                        result.Errors.Add($"Invalid step directive: '{trimmedLine}'");
                    }
                }
                else if (trimmedLine.Contains(":") && !trimmedLine.StartsWith("text:", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = trimmedLine.Split(new[] { ':' }, 2);
                    if (parts.Length == 2 && int.TryParse(parts[0].Trim(), out int idx))
                    {
                        result.StepUpdates[idx] = parts[1].Trim();
                    }
                    else
                    {
                        result.Errors.Add($"Invalid line format: '{trimmedLine}'");
                    }
                }
                else if (lowerLine.StartsWith("text:", StringComparison.OrdinalIgnoreCase))
                {
                    var rawText = trimmedLine.Substring(5);
                    if (rawText.StartsWith(" "))
                    {
                        rawText = rawText.Substring(1);
                    }

                    for (int i = 0; i < rawText.Length; i++)
                    {
                        char c = rawText[i];
                        int stepIdx = i % 16;
                        if (char.IsLetterOrDigit(c))
                        {
                            int asciiVal = (int)c;
                            int scaleIdx = asciiVal % 12;
                            result.StepUpdates[stepIdx] = PentatonicScale[scaleIdx];
                        }
                        else
                        {
                            result.StepUpdates[stepIdx] = null;
                        }
                    }
                }
                else if (lowerLine.StartsWith("mml ", StringComparison.OrdinalIgnoreCase))
                {
                    var mmlString = trimmedLine.Substring(4).Trim();
                    ParseMml(mmlString, result);
                }
                else
                {
                    result.Errors.Add($"Invalid line format: '{trimmedLine}'");
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Error parsing line '{trimmedLine}': {ex.Message}");
            }
        }

        return result;
    }

    public static int GetNestingDepth(string dslContent, Func<int, string?> getSlotDsl, Func<string, string?> getFileContent, HashSet<string> visitedKeys)
    {
        if (string.IsNullOrWhiteSpace(dslContent)) return 1;

        var lines = dslContent.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        int maxSubDepth = 0;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            string? note = null;
            if (trimmed.StartsWith("step ", StringComparison.OrdinalIgnoreCase))
            {
                var parts = trimmed.Substring(5).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2)
                {
                    note = parts[1];
                }
            }
            else if (trimmed.Contains(":") && !trimmed.StartsWith("text:", StringComparison.OrdinalIgnoreCase))
            {
                var parts = trimmed.Split(new[] { ':' }, 2);
                if (parts.Length == 2 && int.TryParse(parts[0].Trim(), out _))
                {
                    note = parts[1].Trim();
                }
            }

            if (string.IsNullOrEmpty(note)) continue;

            if (note.StartsWith("slot(", StringComparison.OrdinalIgnoreCase))
            {
                int endIdx = note.IndexOf(')');
                if (endIdx > 5)
                {
                    var args = note.Substring(5, endIdx - 5).Split(',');
                    if (args.Length > 0 && int.TryParse(args[0].Trim(), out int slotIndex))
                    {
                        string slotKey = $"slot:{slotIndex}";
                        if (!visitedKeys.Contains(slotKey))
                        {
                            visitedKeys.Add(slotKey);
                            string? subDsl = getSlotDsl(slotIndex);
                            if (!string.IsNullOrEmpty(subDsl))
                            {
                                int depth = GetNestingDepth(subDsl, getSlotDsl, getFileContent, visitedKeys);
                                if (depth > maxSubDepth) maxSubDepth = depth;
                            }
                            visitedKeys.Remove(slotKey);
                        }
                    }
                }
            }
            else if (note.StartsWith("file(", StringComparison.OrdinalIgnoreCase))
            {
                int endIdx = note.IndexOf(')');
                if (endIdx > 5)
                {
                    var path = note.Substring(5, endIdx - 5).Trim();
                    string fileKey = $"file:{path.ToLowerInvariant()}";
                    if (!visitedKeys.Contains(fileKey))
                    {
                        visitedKeys.Add(fileKey);
                        string? subDsl = getFileContent(path);
                        if (!string.IsNullOrEmpty(subDsl))
                        {
                            int depth = GetNestingDepth(subDsl, getSlotDsl, getFileContent, visitedKeys);
                            if (depth > maxSubDepth) maxSubDepth = depth;
                        }
                        visitedKeys.Remove(fileKey);
                    }
                }
            }
        }

        return 1 + maxSubDepth;
    }

    private static void ParseMml(string mml, DslParseResult result)
    {
        int currentStep = 0;
        int octave = 4;
        int defaultLength = 4;

        int i = 0;
        int n = mml.Length;

        while (i < n)
        {
            char c = mml[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            char lowerC = char.ToLowerInvariant(c);

            // 1. Tempo: T<num>
            if (lowerC == 't')
            {
                i++;
                int start = i;
                while (i < n && char.IsDigit(mml[i])) i++;
                if (i > start && double.TryParse(mml.Substring(start, i - start), out double bpm))
                {
                    result.Bpm = bpm;
                }
                continue;
            }

            // 2. Octave: O<num>
            if (lowerC == 'o')
            {
                i++;
                int start = i;
                while (i < n && char.IsDigit(mml[i])) i++;
                if (i > start && int.TryParse(mml.Substring(start, i - start), out int oct))
                {
                    octave = Math.Clamp(oct, 0, 8);
                }
                continue;
            }

            // 3. Octave increment/decrement: > and <
            if (c == '>')
            {
                if (octave < 8) octave++;
                i++;
                continue;
            }
            if (c == '<')
            {
                if (octave > 0) octave--;
                i++;
                continue;
            }

            // 4. Default Length: L<num>
            if (lowerC == 'l')
            {
                i++;
                int start = i;
                while (i < n && char.IsDigit(mml[i])) i++;
                if (i > start && int.TryParse(mml.Substring(start, i - start), out int len))
                {
                    defaultLength = len;
                }
                continue;
            }

            // 5. Custom macro triggers: file(...) and slot(...)
            if (i + 5 < n && mml.Substring(i, 5).ToLowerInvariant() == "file(")
            {
                int startToken = i;
                int parenCount = 0;
                while (i < n)
                {
                    if (mml[i] == '(') parenCount++;
                    else if (mml[i] == ')')
                    {
                        parenCount--;
                        if (parenCount == 0)
                        {
                            i++; // consume ')'
                            break;
                        }
                    }
                    i++;
                }
                string macro = mml.Substring(startToken, i - startToken);

                // Parse duration
                int duration = GetMmlDuration(ref i, mml, defaultLength);

                result.StepUpdates[currentStep] = macro;
                currentStep += duration;
                continue;
            }

            if (i + 5 < n && mml.Substring(i, 5).ToLowerInvariant() == "slot(")
            {
                int startToken = i;
                int parenCount = 0;
                while (i < n)
                {
                    if (mml[i] == '(') parenCount++;
                    else if (mml[i] == ')')
                    {
                        parenCount--;
                        if (parenCount == 0)
                        {
                            i++; // consume ')'
                            break;
                        }
                    }
                    i++;
                }
                string macro = mml.Substring(startToken, i - startToken);

                // Parse duration
                int duration = GetMmlDuration(ref i, mml, defaultLength);

                result.StepUpdates[currentStep] = macro;
                currentStep += duration;
                continue;
            }

            // 6. Rest: R[num][.]
            if (lowerC == 'r')
            {
                i++;
                int duration = GetMmlDuration(ref i, mml, defaultLength);
                result.StepUpdates[currentStep] = null;
                currentStep += duration;
                continue;
            }

            // 7. Regular Notes: C, D, E, F, G, A, B
            if (lowerC >= 'a' && lowerC <= 'g')
            {
                string noteLetter = char.ToUpperInvariant(c).ToString();
                i++;

                // Accidental
                string accidental = "";
                if (i < n && (mml[i] == '#' || mml[i] == '+' || mml[i] == '-'))
                {
                    accidental = mml[i] == '-' ? "b" : (mml[i] == '+' ? "#" : mml[i].ToString());
                    i++;
                }

                // Explicit duration length
                int duration = GetMmlDuration(ref i, mml, defaultLength);

                string noteName = $"{noteLetter}{accidental}{octave}";
                result.StepUpdates[currentStep] = noteName;
                currentStep += duration;
                continue;
            }

            // 8. Tie: & (skip silently)
            if (c == '&')
            {
                i++;
                continue;
            }

            // Unrecognized character
            result.Errors.Add($"MML Parser: Unrecognized character '{c}' at index {i}");
            i++;
        }
    }

    private static int GetMmlDuration(ref int index, string mml, int defaultLength)
    {
        int n = mml.Length;
        int length = defaultLength;

        // Parse explicit length
        int start = index;
        while (index < n && char.IsDigit(mml[index])) index++;
        if (index > start && int.TryParse(mml.Substring(start, index - start), out int parsedLen))
        {
            length = parsedLen;
        }

        // 1 step is sixteenth note, so standard base duration in steps is:
        double durationSteps = Math.Max(1.0, 16.0 / length);

        // Check for dot '.'
        if (index < n && mml[index] == '.')
        {
            durationSteps *= 1.5;
            index++;
        }

        return (int)Math.Round(durationSteps);
    }
}

