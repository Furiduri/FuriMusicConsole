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
}
