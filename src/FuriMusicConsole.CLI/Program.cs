using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Scripting;
using FuriMusicConsole.CLI.Audio;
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

        // Create script context and engine
        var scriptContext = new SynthScriptContext(sequencer, mixer, envelope);
        var scriptEngine = new ScriptEngine(scriptContext);

        // Warm up Roslyn compiler on background thread
        scriptEngine.Warmup();

        // Find the LiveTrack.cs path
        string liveTrackPath = "LiveTrack.cs";
        if (!File.Exists(liveTrackPath))
        {
            var dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                var testPath = Path.Combine(dir, "LiveTrack.cs");
                if (File.Exists(testPath))
                {
                    liveTrackPath = testPath;
                    break;
                }
                dir = Path.GetDirectoryName(dir);
            }
        }

        // Compile and run the initial LiveTrack.cs if it exists
        if (File.Exists(liveTrackPath))
        {
            try
            {
                var initialContent = File.ReadAllText(liveTrackPath);
                var initialResult = scriptEngine.LoadAndRunTrack(initialContent, out _);
                if (initialResult.Success)
                {
                    SetStatus("Initial LiveTrack.cs loaded successfully.", true);
                }
                else
                {
                    var errors = initialResult.Errors.Count > 0 
                        ? string.Join('\n', initialResult.Errors) 
                        : initialResult.Exception?.Message ?? "Unknown compilation/runtime error";
                    SetStatus($"[red]Initial Load Failed:[/] {errors}", false);
                }
            }
            catch (Exception ex)
            {
                SetStatus($"[red]Failed to read initial LiveTrack.cs:[/] {ex.Message}", false);
            }
        }
        else
        {
            SetStatus($"[yellow]LiveTrack.cs not found at:[/] {liveTrackPath}", false);
        }

        // Setup the File Watcher
        var watcher = new LiveTrackWatcher(liveTrackPath, (content) =>
        {
            if (string.IsNullOrEmpty(content))
            {
                SetStatus("[red]Error:[/] Could not read LiveTrack.cs after multiple attempts (file locked).", false);
                return;
            }

            Task.Run(() =>
            {
                var result = scriptEngine.LoadAndRunTrack(content, out _);
                if (result.Success)
                {
                    SetStatus($"[green]Hot-reload successful at {DateTime.Now:HH:mm:ss}[/]", true);
                }
                else
                {
                    var errors = result.Errors.Count > 0 
                        ? string.Join('\n', result.Errors) 
                        : result.Exception?.Message ?? "Unknown error";
                    SetStatus($"[red]Hot-reload failed:[/] {errors}", false);
                }
            });
        });

        watcher.Start();

        // Create the AudioPlayer
        var audioPlayer = new AudioPlayer(sequencer, mixer, envelope);
        
        // Default playback is playing
        audioPlayer.Play();

        // 2. Initialize NAudio output
        IWavePlayer? outputDevice = null;
        bool isSilentFallback = false;
        string initErrorMessage = string.Empty;

        try
        {
            // WasapiOut is preferred for Windows low-latency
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
                    // Sleep equivalent time: 1024 samples / (44100 samples/sec * 2 channels) ≈ 11.6ms
                    Thread.Sleep(11);
                }
            });
        }

        // Non-blocking 10 FPS Loop
        while (_appRunning)
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }

            // Header Panel
            AnsiConsole.Write(
                new Panel(
                    new Align(
                        new Markup("[bold yellow]FURI MUSIC CONSOLE SYNTHESIZER[/] - Live C# Scripting & Hot Reload"),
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
            statusTable.AddRow("[bold cyan]Oscillator[/]", $"{scriptContext.ActiveOscillatorType}");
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

            int currentStep = audioPlayer.CurrentStepIndex;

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
