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
        if (!Console.IsOutputRedirected)
        {
            Console.CursorVisible = false;
            Console.Clear();
        }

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
                        if (kvp.Key >= 0)
                        {
                            if (kvp.Key >= sequencer.Steps.Length)
                            {
                                sequencer.Resize(kvp.Key + 1);
                            }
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
                        if (kvp.Key >= 0)
                        {
                            if (kvp.Key >= sequencer.Steps.Length)
                            {
                                sequencer.Resize(kvp.Key + 1);
                            }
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
        string lastTimelineName = "Master";
        string? lastTriggeredFile = null;

        // Non-blocking 10 FPS Loop
        while (_appRunning)
        {
            if (outputDevice != null)
            {
                if (!audioPlayer.IsPlaying && outputDevice.PlaybackState == PlaybackState.Playing)
                {
                    outputDevice.Pause();
                }
                else if (audioPlayer.IsPlaying && outputDevice.PlaybackState != PlaybackState.Playing)
                {
                    outputDevice.Play();
                }
            }
            // Sync step progression to Web SSE clients when step advances
            int currentStep = audioPlayer.CurrentStepIndex;
            string?[] activeSteps = audioPlayer.GetActiveTimelineSteps();
            int activeStepIndex = audioPlayer.ActiveTimelineStepIndex;
            string activeTimelineName = audioPlayer.ActiveTimelineName;

            if (activeTimelineName != lastTimelineName)
            {
                lastTimelineName = activeTimelineName;
                if (!Console.IsOutputRedirected)
                {
                    Console.Clear();
                }
            }

            if (AudioPlayer.LastTriggeredFile != lastTriggeredFile)
            {
                lastTriggeredFile = AudioPlayer.LastTriggeredFile;
                if (!string.IsNullOrEmpty(lastTriggeredFile))
                {
                    SetStatus($"[blue]Triggered nested sequencer: {lastTriggeredFile}[/]", true);
                }
            }

            if (currentStep != lastStepIndex)
            {
                lastStepIndex = currentStep;
                webServer.BroadcastState();
            }

            if (!Console.IsOutputRedirected)
            {
                Console.SetCursorPosition(0, 0);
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
            grid.AddColumn(new GridColumn().Width(50));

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
            statusTable.AddRow("[bold cyan]Active Note[/]", audioPlayer.ActiveNestedNote ?? "-");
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
            var sequencerTable = new Table().Border(TableBorder.Square).HideHeaders();
            sequencerTable.AddColumn("StepList");

            // Viewport window of 10 steps centered around activeStepIndex
            int startShow = Math.Max(0, activeStepIndex - 4);
            int endShow = Math.Min(activeSteps.Length - 1, startShow + 9);
            if (endShow - startShow < 9 && activeSteps.Length > 10)
            {
                startShow = Math.Max(0, endShow - 9);
            }

            for (int step = startShow; step <= endShow; step++)
            {
                string note = activeSteps[step] ?? "-";
                string indicator = step == activeStepIndex ? " [bold green]>[/] " : "   ";
                string noteColor = step == activeStepIndex ? "bold green" : "white";
                
                sequencerTable.AddRow($"{indicator}{step:D2} : [{noteColor}]{note}[/]");
            }

            var sequencerPanel = new Panel(sequencerTable)
                .Header("[bold blue]Sequencer Pattern[/]")
                .BorderColor(Color.Blue)
                .Expand();

            grid.AddRow(statusPanel, sequencerPanel);
            AnsiConsole.Write(grid);

            // Step timeline visualizer (Carousel / Sliding Viewport)
            int timelineStart = 0;
            if (activeSteps.Length > 16)
            {
                timelineStart = activeStepIndex - 8;
                if (timelineStart < 0) timelineStart = 0;
                if (timelineStart > activeSteps.Length - 16) timelineStart = activeSteps.Length - 16;
            }

            var timeline = new Table().Border(TableBorder.None);
            for (int s = timelineStart; s < timelineStart + 16; s++)
            {
                timeline.AddColumn(new TableColumn(s.ToString("D2")));
            }
            string[] timelineRow = new string[16];
            for (int i = 0; i < 16; i++)
            {
                int s = timelineStart + i;
                if (s == activeStepIndex)
                {
                    timelineRow[i] = "[bold green]●[/]";
                }
                else
                {
                    timelineRow[i] = !string.IsNullOrEmpty(activeSteps[s]) ? "[blue]■[/]" : "[grey]·[/]";
                }
            }
            timeline.AddRow(timelineRow);
            
            AnsiConsole.Write(
                new Panel(timeline)
                    .Header($"[bold yellow]Timeline - {activeTimelineName}[/]")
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
                // Headless mode: exit after 3000 frames (5 minutes) to prevent background task lock
                _headlessFrames++;
                if (_headlessFrames >= 3000)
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

        if (!Console.IsOutputRedirected)
        {
            Console.CursorVisible = true;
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
