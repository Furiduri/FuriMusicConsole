using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Core.DSL;
using FuriMusicConsole.Scripting;
using FuriMusicConsole.CLI.Audio;
using FuriMusicConsole.CLI.Web;
using NAudio.Wave;
using Spectre.Console;

namespace FuriMusicConsole.CLI;

public class Program
{
    private static bool _appRunning = true;
    private static string _lastStatusMessage = "Welcome to Furi Music Console Synthesizer!";
    private static bool _lastStatusSuccess = true;
    private static readonly object _statusLock = new();
    private static int _headlessFrames = 0;

    private static void SetStatus(string message, bool success)
    {
        lock (_statusLock)
        {
            _lastStatusMessage = message;
            _lastStatusSuccess = success;
        }
    }

    public static async Task Main(string[] args)
    {
        // 1. Initialize DSP engine objects
        var sequencer = new Sequencer();
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope
        {
            AttackTime = 0.05f,
            DecayTime = 0.1f,
            SustainLevel = 0.6f,
            ReleaseTime = 0.2f
        };

        // Populate a default sequence so it's not silent
        sequencer.Steps[0] = "C3";
        sequencer.Steps[4] = "D#3";
        sequencer.Steps[8] = "G3";
        sequencer.Steps[12] = "A#3";

        // Find the live.txt path
        string liveTrackPath = "live.txt";
        if (!File.Exists(liveTrackPath))
        {
            var dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                var testPath = Path.Combine(dir, "live.txt");
                if (File.Exists(testPath))
                {
                    liveTrackPath = testPath;
                    break;
                }
                dir = Path.GetDirectoryName(dir);
            }
        }

        // Create the AudioPlayer
        var audioPlayer = new AudioPlayer(sequencer, mixer, envelope);

        // Initialize WebGuiServer
        var webServer = new WebGuiServer(5080, sequencer, mixer, envelope, audioPlayer, liveTrackPath);
        webServer.Start();

        // Parse initial live.txt if it exists
        if (File.Exists(liveTrackPath))
        {
            try
            {
                var initialContent = File.ReadAllText(liveTrackPath);
                var result = DslParser.Parse(initialContent);
                if (result.Success)
                {
                    if (result.Bpm.HasValue) sequencer.BPM = result.Bpm.Value;
                    if (result.Volume.HasValue) audioPlayer.Volume = result.Volume.Value;
                    if (!string.IsNullOrEmpty(result.OscillatorType))
                    {
                        var type = result.OscillatorType;
                        IOscillator newVoice = type switch
                        {
                            "sine" => new SineOscillator(),
                            "square" => new SquareOscillator(),
                            "triangle" => new TriangleOscillator(),
                            "sawtooth" => new SawtoothOscillator(),
                            _ => throw new ArgumentException($"Invalid oscillator type: {type}")
                        };
                        float currentFreq = 0f;
                        if (mixer.Voices.Count > 0)
                        {
                            currentFreq = mixer.Voices[0].Frequency;
                        }
                        newVoice.Frequency = currentFreq;
                        if (mixer.Voices.Count > 0)
                        {
                            mixer.Voices[0] = newVoice;
                        }
                        else
                        {
                            mixer.Voices.Add(newVoice);
                        }
                    }
                    if (result.Adsr != null)
                    {
                        envelope.AttackTime = result.Adsr.Attack;
                        envelope.DecayTime = result.Adsr.Decay;
                        envelope.SustainLevel = result.Adsr.Sustain;
                        envelope.ReleaseTime = result.Adsr.Release;
                    }
                    if (result.ClearSteps)
                    {
                        Array.Clear(sequencer.Steps, 0, sequencer.Steps.Length);
                    }
                    foreach (var kvp in result.StepUpdates)
                    {
                        if (kvp.Key >= 0 && kvp.Key < sequencer.Steps.Length)
                        {
                            sequencer.Steps[kvp.Key] = kvp.Value;
                        }
                    }

                    SetStatus("Initial live.txt loaded successfully.", true);
                }
                else
                {
                    var errors = string.Join('\n', result.Errors);
                    SetStatus($"[red]Initial Load Failed:[/] {errors}", false);
                }
            }
            catch (Exception ex)
            {
                SetStatus($"[red]Failed to read initial live.txt:[/] {ex.Message}", false);
            }
        }
        else
        {
            SetStatus($"[yellow]live.txt not found at:[/] {liveTrackPath}", false);
        }

        // Setup the File Watcher
        var watcher = new LiveTrackWatcher(liveTrackPath, (content) =>
        {
            if (string.IsNullOrEmpty(content))
            {
                SetStatus("[red]Error:[/] Could not read live.txt after multiple attempts.", false);
                return;
            }

            // Prevent feedback loops by comparing hash
            string currentHash = WebGuiServer.ComputeHash(content);
            if (currentHash == webServer.LastWriteHash)
            {
                return;
            }

            Task.Run(() =>
            {
                var result = DslParser.Parse(content);
                if (result.Success)
                {
                    if (result.Bpm.HasValue) sequencer.BPM = result.Bpm.Value;
                    if (result.Volume.HasValue) audioPlayer.Volume = result.Volume.Value;
                    if (!string.IsNullOrEmpty(result.OscillatorType))
                    {
                        var type = result.OscillatorType;
                        IOscillator newVoice = type switch
                        {
                            "sine" => new SineOscillator(),
                            "square" => new SquareOscillator(),
                            "triangle" => new TriangleOscillator(),
                            "sawtooth" => new SawtoothOscillator(),
                            _ => throw new ArgumentException($"Invalid oscillator type: {type}")
                        };
                        float currentFreq = 0f;
                        if (mixer.Voices.Count > 0)
                        {
                            currentFreq = mixer.Voices[0].Frequency;
                        }
                        newVoice.Frequency = currentFreq;
                        if (mixer.Voices.Count > 0)
                        {
                            mixer.Voices[0] = newVoice;
                        }
                        else
                        {
                            mixer.Voices.Add(newVoice);
                        }
                    }
                    if (result.Adsr != null)
                    {
                        envelope.AttackTime = result.Adsr.Attack;
                        envelope.DecayTime = result.Adsr.Decay;
                        envelope.SustainLevel = result.Adsr.Sustain;
                        envelope.ReleaseTime = result.Adsr.Release;
                    }
                    if (result.ClearSteps)
                    {
                        Array.Clear(sequencer.Steps, 0, sequencer.Steps.Length);
                    }
                    foreach (var kvp in result.StepUpdates)
                    {
                        if (kvp.Key >= 0 && kvp.Key < sequencer.Steps.Length)
                        {
                            sequencer.Steps[kvp.Key] = kvp.Value;
                        }
                    }

                    SetStatus($"[green]Hot-reload successful at {DateTime.Now:HH:mm:ss}[/]", true);
                    webServer.BroadcastState();
                }
                else
                {
                    var errors = string.Join('\n', result.Errors);
                    SetStatus($"[red]Hot-reload failed:[/] {errors}", false);
                }
            });
        });

        watcher.Start();

        // Default playback is playing
        audioPlayer.Play();

        // 2. Initialize NAudio output
        IWavePlayer? outputDevice = null;
        bool isSilentFallback = false;
        string initErrorMessage = string.Empty;

        try
        {
            // WASAPI is preferred for low latency
            outputDevice = new WasapiOut(NAudio.CoreAudioApi.AudioClientShareMode.Shared, 60);
            outputDevice.Init(audioPlayer);
            outputDevice.Play();
        }
        catch (Exception ex)
        {
            initErrorMessage = $"WASAPI Out initialization failed: {ex.Message}";
            try
            {
                // Fallback to WaveOutEvent
                outputDevice = new WaveOutEvent { DesiredLatency = 80 };
                outputDevice.Init(audioPlayer);
                outputDevice.Play();
            }
            catch (Exception ex2)
            {
                isSilentFallback = true;
                initErrorMessage += $"\nWaveOutEvent fallback also failed: {ex2.Message}. Falling back to silent driver.";
            }
        }

        // 3. Start silent fallback driver if needed
        Task? silentDriverTask = null;
        if (isSilentFallback || outputDevice == null)
        {
            silentDriverTask = Task.Run(() =>
            {
                var dummyBuffer = new float[1024];
                while (_appRunning)
                {
                    if (audioPlayer.IsPlaying)
                    {
                        audioPlayer.Read(dummyBuffer, 0, dummyBuffer.Length);
                    }
                    Thread.Sleep(11);
                }
            });
        }

        int lastStepIndex = -1;

        // Non-blocking 10 FPS Loop
        while (_appRunning)
        {
            // Sync step progression to Web SSE clients when step advances
            int currentStep = audioPlayer.CurrentStepIndex;
            if (currentStep != lastStepIndex)
            {
                lastStepIndex = currentStep;
                webServer.BroadcastState();
            }

            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }

            // Header Panel
            AnsiConsole.Write(
                new Panel(
                    new Align(
                        new Markup("[bold yellow]FURI MUSIC CONSOLE SYNTHESIZER[/] - Live Web GUI & DSL Parser"),
                        HorizontalAlignment.Center
                    )
                ).Expand().BorderColor(Color.Yellow)
            );

            // Print warning if silent fallback was activated
            if (isSilentFallback || outputDevice == null)
            {
                AnsiConsole.Write(
                    new Panel(
                        new Markup($"[bold red]WARNING: Silent Audio Driver Fallback Active![/]\n[grey]{Markup.Escape(initErrorMessage)}[/]")
                    ).Expand().BorderColor(Color.Red)
                );
            }

            // Grid for status / parameters & step visualizer
            var grid = new Grid();
            grid.AddColumn(new GridColumn().Width(35));
            grid.AddColumn(new GridColumn());

            // Build status panel content
            var statusTable = new Table().Border(TableBorder.None).HideHeaders();
            statusTable.AddColumn("Name");
            statusTable.AddColumn("Value");

            statusTable.AddRow("[bold cyan]BPM[/]", $"{sequencer.BPM:F1}");
            
            string activeOscType = "sine";
            if (mixer.Voices.Count > 0)
            {
                activeOscType = mixer.Voices[0].GetType().Name.Replace("Oscillator", "").ToLowerInvariant();
            }
            statusTable.AddRow("[bold cyan]Oscillator[/]", activeOscType);
            statusTable.AddRow("[bold cyan]Master Volume[/]", $"{audioPlayer.Volume * 100:F0}%");
            statusTable.AddRow("[bold cyan]State[/]", audioPlayer.IsPlaying ? "[green]Playing[/]" : "[red]Paused/Stopped[/]");
            statusTable.AddRow("[bold magenta]ADSR Envelope[/]", "");
            statusTable.AddRow("  Attack", $"{envelope.AttackTime:F2}s");
            statusTable.AddRow("  Decay", $"{envelope.DecayTime:F2}s");
            statusTable.AddRow("  Sustain", $"{envelope.SustainLevel:F2}");
            statusTable.AddRow("  Release", $"{envelope.ReleaseTime:F2}s");

            var statusPanel = new Panel(statusTable)
                .Header("[bold green]Synthesizer State[/]")
                .BorderColor(Color.Green)
                .Expand();

            // Build sequencer panel content
            var sequencerTable = new Table().Border(TableBorder.Square);
            sequencerTable.AddColumn("[bold blue]Step[/]");
            sequencerTable.AddColumn("[bold blue]Note[/]");
            sequencerTable.AddColumn("[bold blue]Step[/]");
            sequencerTable.AddColumn("[bold blue]Note[/]");

            for (int step = 0; step < 8; step++)
            {
                string note1 = sequencer.Steps[step] ?? "-";
                string note2 = sequencer.Steps[step + 8] ?? "-";

                string stepLabel1 = step == currentStep ? $"[bold green]>{step:D2}<[/]" : $"{step:D2}";
                string stepLabel2 = (step + 8) == currentStep ? $"[bold green]>{(step + 8):D2}<[/]" : $"{(step + 8):D2}";

                string noteVal1 = step == currentStep && !string.IsNullOrEmpty(sequencer.Steps[step]) ? $"[bold green]{note1}[/]" : note1;
                string noteVal2 = (step + 8) == currentStep && !string.IsNullOrEmpty(sequencer.Steps[step + 8]) ? $"[bold green]{note2}[/]" : note2;

                sequencerTable.AddRow(stepLabel1, noteVal1, stepLabel2, noteVal2);
            }

            var sequencerPanel = new Panel(sequencerTable)
                .Header("[bold blue]Sequencer Pattern[/]")
                .BorderColor(Color.Blue)
                .Expand();

            grid.AddRow(statusPanel, sequencerPanel);
            AnsiConsole.Write(grid);

            // Step timeline visualizer
            var timeline = new Table().Border(TableBorder.None);
            for (int s = 0; s < 16; s++)
            {
                timeline.AddColumn(new TableColumn(s.ToString("D2")));
            }
            string[] timelineRow = new string[16];
            for (int s = 0; s < 16; s++)
            {
                if (s == currentStep)
                {
                    timelineRow[s] = "[bold green]●[/]";
                }
                else
                {
                    timelineRow[s] = !string.IsNullOrEmpty(sequencer.Steps[s]) ? "[blue]■[/]" : "[grey]·[/]";
                }
            }
            timeline.AddRow(timelineRow);
            
            AnsiConsole.Write(
                new Panel(timeline)
                    .Header("[bold yellow]Timeline[/]")
                    .BorderColor(Color.Yellow)
                    .Expand()
            );

            // Last message panel
            string currentStatusMsg;
            bool currentStatusSuccess;
            lock (_statusLock)
            {
                currentStatusMsg = _lastStatusMessage;
                currentStatusSuccess = _lastStatusSuccess;
            }
            var statusColor = currentStatusSuccess ? Color.Green : Color.Red;
            AnsiConsole.Write(
                new Panel(new Markup(currentStatusMsg))
                    .Header("[bold]Terminal Status[/]")
                    .BorderColor(statusColor)
                    .Expand()
            );

            AnsiConsole.MarkupLine("[grey]Controls: [[Space]] Toggle Play/Pause | [[S]] Stop | [[Q]] Quit[/]");
            AnsiConsole.MarkupLine($"[grey]Watching file: {Path.GetFileName(liveTrackPath)} for updates.[/]");

            // Poll keyboard inputs (non-blocking)
            if (!Console.IsInputRedirected)
            {
                while (Console.KeyAvailable)
                {
                    var keyInfo = Console.ReadKey(true);
                    if (keyInfo.Key == ConsoleKey.Spacebar)
                    {
                        if (audioPlayer.IsPlaying)
                        {
                            audioPlayer.Pause();
                            SetStatus("Playback paused.", true);
                        }
                        else
                        {
                            audioPlayer.Play();
                            SetStatus("Playback resumed.", true);
                        }
                    }
                    else if (keyInfo.Key == ConsoleKey.S)
                    {
                        audioPlayer.Stop();
                        SetStatus("Playback stopped & sequencer reset.", true);
                    }
                    else if (keyInfo.Key == ConsoleKey.Q)
                    {
                        _appRunning = false;
                    }
                }
            }
            else
            {
                // Headless mode: exit after 10 frames (1 second) to prevent background task lock
                _headlessFrames++;
                if (_headlessFrames >= 10)
                {
                    _appRunning = false;
                }
            }

            // 10 FPS Loop delay
            await Task.Delay(100);
        }

        // Cleanup
        webServer.Stop();
        watcher.Stop();

        if (outputDevice != null)
        {
            outputDevice.Stop();
            outputDevice.Dispose();
        }

        _appRunning = false;
        if (silentDriverTask != null)
        {
            await silentDriverTask;
        }
    }
}

public class LiveTrackWatcher
{
    private readonly string _filePath;
    private readonly Action<string> _onChanged;
    private FileSystemWatcher? _watcher;
    private Timer? _debounceTimer;
    private readonly object _lock = new();

    public LiveTrackWatcher(string filePath, Action<string> onChanged)
    {
        _filePath = Path.GetFullPath(filePath);
        _onChanged = onChanged;
    }

    public void Start()
    {
        var directory = Path.GetDirectoryName(_filePath);
        var fileName = Path.GetFileName(_filePath);

        if (directory == null || !Directory.Exists(directory)) return;

        _watcher = new FileSystemWatcher(directory, fileName)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size
        };

        _watcher.Changed += OnWatcherEvent;
        _watcher.Created += OnWatcherEvent;
        _watcher.EnableRaisingEvents = true;
    }

    private void OnWatcherEvent(object sender, FileSystemEventArgs e)
    {
        lock (_lock)
        {
            _debounceTimer?.Dispose();
            // REQ-FW-03: Debounce window of at least 100ms
            _debounceTimer = new Timer(DebounceCallback, null, 100, Timeout.Infinite);
        }
    }

    private void DebounceCallback(object? state)
    {
        // REQ-FW-05 / REQ-FW-06: Read with retry up to 5 attempts, 20ms delays
        string? content = TryReadFileWithRetry(_filePath, 5, 20);
        if (content != null)
        {
            _onChanged(content);
        }
        else
        {
            _onChanged(string.Empty);
        }
    }

    private string? TryReadFileWithRetry(string path, int maxAttempts, int delayMs)
    {
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (IOException)
            {
                if (attempt == maxAttempts)
                {
                    return null;
                }
                Thread.Sleep(delayMs);
            }
        }
        return null;
    }

    public void Stop()
    {
        lock (_lock)
        {
            if (_watcher != null)
            {
                _watcher.EnableRaisingEvents = false;
                _watcher.Dispose();
                _watcher = null;
            }
            _debounceTimer?.Dispose();
            _debounceTimer = null;
        }
    }
}
