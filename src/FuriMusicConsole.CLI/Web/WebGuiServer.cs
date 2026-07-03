using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Core.DSL;
using FuriMusicConsole.CLI.Audio;

namespace FuriMusicConsole.CLI.Web;

public class WebGuiServer
{
    private readonly int _port;
    private readonly Sequencer _sequencer;
    private readonly Mixer _mixer;
    private readonly AdsrEnvelope _envelope;
    private readonly AudioPlayer _audioPlayer;
    private readonly string _liveTrackPath;
    private readonly HttpListener _listener;
    private bool _isRunning;
    private Thread? _listenerThread;
    
    private readonly List<HttpListenerResponse> _clients = new();
    private readonly object _clientsLock = new();
    private readonly object _fileLock = new();

    public string? LastWriteHash { get; private set; }

    public bool UseDevProxy { get; set; } = false;
    public string DevProxyUrl { get; set; } = "http://localhost:5173";


    public WebGuiServer(int port, Sequencer sequencer, Mixer mixer, AdsrEnvelope envelope, AudioPlayer audioPlayer, string liveTrackPath)
    {
        _port = port;
        _sequencer = sequencer ?? throw new ArgumentNullException(nameof(sequencer));
        _mixer = mixer ?? throw new ArgumentNullException(nameof(mixer));
        _envelope = envelope ?? throw new ArgumentNullException(nameof(envelope));
        _audioPlayer = audioPlayer ?? throw new ArgumentNullException(nameof(audioPlayer));
        _liveTrackPath = liveTrackPath ?? throw new ArgumentNullException(nameof(liveTrackPath));

        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://localhost:{port}/");
    }

    public void Start()
    {
        if (_isRunning) return;
        _isRunning = true;
        _listener.Start();

        _listenerThread = new Thread(ListenLoop)
        {
            IsBackground = true,
            Name = "WebGuiServerListener"
        };
        _listenerThread.Start();
    }

    public void Stop()
    {
        _isRunning = false;
        try { _listener.Stop(); } catch { }
        try { _listener.Close(); } catch { }

        lock (_clientsLock)
        {
            foreach (var client in _clients)
            {
                try { client.Close(); } catch { }
            }
            _clients.Clear();
        }

        if (_listenerThread != null && _listenerThread.IsAlive)
        {
            _listenerThread.Join(500);
        }
    }

    public void BroadcastState()
    {
        var payload = GetStateJson();
        var bytes = Encoding.UTF8.GetBytes($"data: {payload}\n\n");

        List<HttpListenerResponse> activeClients;
        lock (_clientsLock)
        {
            activeClients = new List<HttpListenerResponse>(_clients);
        }

        foreach (var client in activeClients)
        {
            try
            {
                client.OutputStream.Write(bytes);
                client.OutputStream.Flush();
            }
            catch
            {
                lock (_clientsLock)
                {
                    _clients.Remove(client);
                }
                try { client.Close(); } catch { }
            }
        }
    }

    private void ListenLoop()
    {
        while (_isRunning)
        {
            try
            {
                var context = _listener.GetContext();
                ThreadPool.QueueUserWorkItem(HandleRequest, context);
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in HTTP listener: {ex.Message}");
            }
        }
    }

    private void HandleRequest(object? state)
    {
        if (state is not HttpListenerContext context) return;

        var request = context.Request;
        var response = context.Response;

        try
        {
            var path = request.Url?.AbsolutePath;
            var method = request.HttpMethod;

            if (method == "GET" && path == "/api/events")
            {
                HandleEventsStream(response);
            }
            else if (method == "GET" && path == "/api/live")
            {
                HandleGetLive(response);
            }
            else if (method == "POST" && path == "/api/live")
            {
                HandlePostLive(request, response);
            }
            else if (method == "POST" && path == "/api/state")
            {
                HandlePostState(request, response);
            }
            else if (method == "POST" && path == "/api/import")
            {
                HandleImport(request, response);
            }
            else if (method == "GET" && path == "/api/export")
            {
                HandleExport(request, response);
            }
            else if (method == "POST" && path == "/api/grid/trigger")
            {
                HandleGridTrigger(request, response);
            }
            else
            {
                if (UseDevProxy)
                {
                    ProxyToDevServer(context);
                }
                else
                {
                    ServeStaticFile(context);
                }
            }
        }
        catch (Exception ex)
        {
            try
            {
                response.StatusCode = 500;
                byte[] errorBytes = Encoding.UTF8.GetBytes(ex.Message);
                response.OutputStream.Write(errorBytes);
                response.Close();
            }
            catch { }
        }
    }

    private void ProxyToDevServer(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;
        try
        {
            var targetUri = new Uri(new Uri(DevProxyUrl), request.RawUrl);
            using var client = new System.Net.Http.HttpClient();
            var reqMsg = new System.Net.Http.HttpRequestMessage(new System.Net.Http.HttpMethod(request.HttpMethod), targetUri);

            if (request.HasEntityBody)
            {
                reqMsg.Content = new System.Net.Http.StreamContent(request.InputStream);
                foreach (string headerName in request.Headers)
                {
                    if (headerName.StartsWith("Content-", StringComparison.OrdinalIgnoreCase))
                    {
                        reqMsg.Content.Headers.TryAddWithoutValidation(headerName, request.Headers[headerName]);
                    }
                }
            }

            foreach (string headerName in request.Headers)
            {
                if (!headerName.StartsWith("Content-", StringComparison.OrdinalIgnoreCase) && !headerName.Equals("Host", StringComparison.OrdinalIgnoreCase))
                {
                    reqMsg.Headers.TryAddWithoutValidation(headerName, request.Headers[headerName]);
                }
            }

            using var respMsg = client.SendAsync(reqMsg).GetAwaiter().GetResult();
            response.StatusCode = (int)respMsg.StatusCode;
            foreach (var header in respMsg.Headers)
            {
                response.Headers[header.Key] = string.Join(", ", header.Value);
            }
            foreach (var header in respMsg.Content.Headers)
            {
                response.Headers[header.Key] = string.Join(", ", header.Value);
            }

            respMsg.Content.CopyToAsync(response.OutputStream).GetAwaiter().GetResult();
            response.Close();
        }
        catch (Exception ex)
        {
            try
            {
                response.StatusCode = 502;
                byte[] errorBytes = Encoding.UTF8.GetBytes($"Vite Dev Server Offline: {ex.Message}");
                response.OutputStream.Write(errorBytes);
                response.Close();
            }
            catch { }
        }
    }

    private void ServeStaticFile(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;
        
        string safeRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Web/client/dist"));
        if (!Directory.Exists(safeRoot))
        {
            var dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                var testPath = Path.Combine(dir, "src/FuriMusicConsole.CLI/Web/client/dist");
                if (Directory.Exists(testPath))
                {
                    safeRoot = testPath;
                    break;
                }
                var testPathAlt = Path.Combine(dir, "Web/client/dist");
                if (Directory.Exists(testPathAlt))
                {
                    safeRoot = testPathAlt;
                    break;
                }
                dir = Path.GetDirectoryName(dir);
            }
        }

        safeRoot = Path.GetFullPath(safeRoot);
        if (!safeRoot.EndsWith(Path.DirectorySeparatorChar.ToString()))
        {
            safeRoot += Path.DirectorySeparatorChar;
        }
        string requestPath = (request.Url?.AbsolutePath ?? "").TrimStart('/');
        if (string.IsNullOrEmpty(requestPath)) requestPath = "index.html";


        string fullPath = Path.GetFullPath(Path.Combine(safeRoot, requestPath));
        if (!fullPath.StartsWith(safeRoot, StringComparison.OrdinalIgnoreCase))
        {
            response.StatusCode = 403;
            response.Close();
            return;
        }

        // If the path doesn't exist but has no extension, fallback to index.html (SPA client routing)
        if (!File.Exists(fullPath) && !Path.HasExtension(requestPath))
        {
            fullPath = Path.Combine(safeRoot, "index.html");
        }

        if (!File.Exists(fullPath))
        {
            response.StatusCode = 404;
            response.Close();
            return;
        }

        try
        {
            byte[] fileBytes = File.ReadAllBytes(fullPath);
            response.StatusCode = 200;
            response.ContentType = GetMimeType(fullPath);
            response.ContentLength64 = fileBytes.Length;
            response.OutputStream.Write(fileBytes);
            response.Close();
        }
        catch (Exception ex)
        {
            try
            {
                response.StatusCode = 500;
                byte[] errorBytes = Encoding.UTF8.GetBytes(ex.Message);
                response.OutputStream.Write(errorBytes);
                response.Close();
            }
            catch { }
        }
    }

    private string GetMimeType(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".html" => "text/html; charset=utf-8",
            ".js" or ".mjs" => "application/javascript",
            ".css" => "text/css",
            ".ico" => "image/x-icon",
            ".png" => "image/png",
            ".svg" => "image/svg+xml",
            _ => "application/octet-stream"
        };
    }


    private void HandleEventsStream(HttpListenerResponse response)
    {
        response.StatusCode = 200;
        response.ContentType = "text/event-stream";
        response.Headers.Add("Cache-Control", "no-cache");
        response.Headers.Add("Access-Control-Allow-Origin", "*");

        var initialPayload = GetStateJson();
        var initialBytes = Encoding.UTF8.GetBytes($"data: {initialPayload}\n\n");
        response.OutputStream.Write(initialBytes);
        response.OutputStream.Flush();

        lock (_clientsLock)
        {
            _clients.Add(response);
        }
    }

    private void HandlePostState(HttpListenerRequest request, HttpListenerResponse response)
    {
        using var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8);
        var body = reader.ReadToEnd();

        using (var doc = JsonDocument.Parse(body))
        {
            var root = doc.RootElement;

            if (root.TryGetProperty("bpm", out var bpmProp))
            {
                _sequencer.BPM = bpmProp.GetDouble();
            }
            if (root.TryGetProperty("volume", out var volProp))
            {
                _audioPlayer.Volume = (float)volProp.GetDouble();
            }
            if (root.TryGetProperty("oscillatorType", out var oscProp))
            {
                var type = oscProp.GetString()?.ToLowerInvariant();
                if (type == "sine" || type == "square" || type == "triangle" || type == "sawtooth")
                {
                    IOscillator newVoice = type switch
                    {
                        "sine" => new SineOscillator(),
                        "square" => new SquareOscillator(),
                        "triangle" => new TriangleOscillator(),
                        "sawtooth" => new SawtoothOscillator(),
                        _ => throw new ArgumentException($"Invalid oscillator type: {type}")
                    };
                    float currentFreq = 0f;
                    if (_mixer.Voices.Count > 0)
                    {
                        currentFreq = _mixer.Voices[0].Frequency;
                    }
                    newVoice.Frequency = currentFreq;
                    if (_mixer.Voices.Count > 0)
                    {
                        _mixer.Voices[0] = newVoice;
                    }
                    else
                    {
                        _mixer.Voices.Add(newVoice);
                    }
                }
            }
            if (root.TryGetProperty("adsr", out var adsrProp))
            {
                if (adsrProp.TryGetProperty("attack", out var a)) _envelope.AttackTime = (float)a.GetDouble();
                if (adsrProp.TryGetProperty("decay", out var d)) _envelope.DecayTime = (float)d.GetDouble();
                if (adsrProp.TryGetProperty("sustain", out var s)) _envelope.SustainLevel = (float)s.GetDouble();
                if (adsrProp.TryGetProperty("release", out var r)) _envelope.ReleaseTime = (float)r.GetDouble();
            }
            if (root.TryGetProperty("clear", out var clearProp) && clearProp.GetBoolean())
            {
                Array.Clear(_sequencer.Steps, 0, _sequencer.Steps.Length);
            }
            if (root.TryGetProperty("steps", out var stepsProp) && stepsProp.ValueKind == JsonValueKind.Array)
            {
                int targetLen = stepsProp.GetArrayLength();
                if (targetLen > _sequencer.Steps.Length)
                {
                    _sequencer.Resize(targetLen);
                }
                Array.Clear(_sequencer.Steps, 0, _sequencer.Steps.Length);
                int idx = 0;
                foreach (var item in stepsProp.EnumerateArray())
                {
                    _sequencer.Steps[idx] = item.ValueKind == JsonValueKind.Null ? null : item.GetString();
                    idx++;
                }
            }
            if (root.TryGetProperty("text", out var textProp))
            {
                var textVal = textProp.GetString();
                if (textVal != null)
                {
                    Array.Clear(_sequencer.Steps, 0, _sequencer.Steps.Length);
                    var dslRes = DslParser.Parse("text: " + textVal);
                    if (dslRes.Success)
                    {
                        foreach (var kvp in dslRes.StepUpdates)
                        {
                            if (kvp.Key >= 0 && kvp.Key < _sequencer.Steps.Length)
                            {
                                _sequencer.Steps[kvp.Key] = kvp.Value;
                            }
                        }
                    }
                }
            }
        }

        PersistState();
        BroadcastState();

        response.StatusCode = 200;
        response.ContentType = "application/json";
        byte[] okBytes = Encoding.UTF8.GetBytes("{\"status\":\"ok\"}");
        response.OutputStream.Write(okBytes);
        response.Close();
    }

    private void HandleGetLive(HttpListenerResponse response)
    {
        try
        {
            string content;
            lock (_fileLock)
            {
                if (File.Exists(_liveTrackPath))
                {
                    content = File.ReadAllText(_liveTrackPath);
                }
                else
                {
                    content = string.Empty;
                }
            }

            response.StatusCode = 200;
            response.ContentType = "text/plain; charset=utf-8";
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            response.ContentLength64 = bytes.Length;
            response.OutputStream.Write(bytes);
            response.Close();
        }
        catch (Exception ex)
        {
            SendJsonError(response, ex.Message);
        }
    }

    private void HandlePostLive(HttpListenerRequest request, HttpListenerResponse response)
    {
        try
        {
            using var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8);
            var body = reader.ReadToEnd();

            var result = DslParser.Parse(body);
            if (!result.Success || result.Errors.Count > 0)
            {
                response.StatusCode = 400;
                response.ContentType = "application/json";
                var errorObj = new
                {
                    status = "error",
                    errors = result.Errors
                };
                byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(errorObj));
                response.OutputStream.Write(bytes);
                response.Close();
                return;
            }

            if (result.Bpm.HasValue) _sequencer.BPM = result.Bpm.Value;
            if (result.Volume.HasValue) _audioPlayer.Volume = result.Volume.Value;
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
                if (_mixer.Voices.Count > 0)
                {
                    currentFreq = _mixer.Voices[0].Frequency;
                }
                newVoice.Frequency = currentFreq;
                if (_mixer.Voices.Count > 0)
                {
                    _mixer.Voices[0] = newVoice;
                }
                else
                {
                    _mixer.Voices.Add(newVoice);
                }
            }
            if (result.Adsr != null)
            {
                _envelope.AttackTime = result.Adsr.Attack;
                _envelope.DecayTime = result.Adsr.Decay;
                _envelope.SustainLevel = result.Adsr.Sustain;
                _envelope.ReleaseTime = result.Adsr.Release;
            }
            if (result.ClearSteps)
            {
                Array.Clear(_sequencer.Steps, 0, _sequencer.Steps.Length);
            }
            foreach (var kvp in result.StepUpdates)
            {
                if (kvp.Key >= 0)
                {
                    if (kvp.Key >= _sequencer.Steps.Length)
                    {
                        _sequencer.Resize(kvp.Key + 1);
                    }
                    _sequencer.Steps[kvp.Key] = kvp.Value;
                }
            }

            lock (_fileLock)
            {
                LastWriteHash = ComputeHash(body);
                File.WriteAllText(_liveTrackPath, body);
            }

            BroadcastState();

            SendJsonOk(response);
        }
        catch (Exception ex)
        {
            SendJsonError(response, ex.Message);
        }
    }

    private void PersistState()
    {
        lock (_fileLock)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"bpm {_sequencer.BPM.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine($"volume {_audioPlayer.Volume.ToString(CultureInfo.InvariantCulture)}");
            if (_mixer.Voices.Count > 0)
            {
                var oscType = _mixer.Voices[0].GetType().Name.Replace("Oscillator", "").ToLowerInvariant();
                sb.AppendLine($"oscillator {oscType}");
            }
            sb.AppendLine($"adsr {_envelope.AttackTime.ToString(CultureInfo.InvariantCulture)} {_envelope.DecayTime.ToString(CultureInfo.InvariantCulture)} {_envelope.SustainLevel.ToString(CultureInfo.InvariantCulture)} {_envelope.ReleaseTime.ToString(CultureInfo.InvariantCulture)}");
            for (int i = 0; i < _sequencer.Steps.Length; i++)
            {
                if (!string.IsNullOrEmpty(_sequencer.Steps[i]))
                {
                    sb.AppendLine($"step {i} {_sequencer.Steps[i]}");
                }
            }

            string content = sb.ToString();
            LastWriteHash = ComputeHash(content);
            File.WriteAllText(_liveTrackPath, content);
        }
    }

    public static string ComputeHash(string content)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        byte[] inputBytes = Encoding.UTF8.GetBytes(content);
        byte[] hashBytes = md5.ComputeHash(inputBytes);
        return Convert.ToHexString(hashBytes);
    }

    private string GetStateJson()
    {
        var stepsList = new List<string?>();
        foreach (var step in _sequencer.Steps)
        {
            stepsList.Add(step);
        }

        var oscType = "sine";
        if (_mixer.Voices.Count > 0)
        {
            oscType = _mixer.Voices[0].GetType().Name.Replace("Oscillator", "").ToLowerInvariant();
        }

        var stateObj = new
        {
            bpm = _sequencer.BPM,
            volume = _audioPlayer.Volume,
            oscillatorType = oscType,
            adsr = new
            {
                attack = _envelope.AttackTime,
                decay = _envelope.DecayTime,
                sustain = _envelope.SustainLevel,
                release = _envelope.ReleaseTime
            },
            steps = stepsList,
            currentStepIndex = _audioPlayer.CurrentStepIndex
        };

        return JsonSerializer.Serialize(stateObj);
    }

    private string GetDashboardHtml()
    {
        return @"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Furi Music Console - Live Web Studio</title>
    <script src=""https://cdn.tailwindcss.com""></script>
    <style>
        .glass {
            background: rgba(15, 23, 42, 0.65);
            backdrop-filter: blur(16px);
            -webkit-backdrop-filter: blur(16px);
            border: 1px solid rgba(255, 255, 255, 0.08);
        }
        .step-cell.active {
            background-color: #a855f7;
            box-shadow: 0 0 12px #a855f7, 0 0 4px #a855f7;
        }
        .step-col-highlight {
            border-left: 2px solid rgba(34, 211, 238, 0.8);
            border-right: 2px solid rgba(34, 211, 238, 0.8);
            background: rgba(34, 211, 238, 0.05);
        }
    </style>
</head>
<body class=""bg-slate-950 text-slate-100 min-h-screen font-sans bg-radial-at-t from-slate-900 via-slate-950 to-black"">

    <div class=""max-w-6xl mx-auto px-4 py-8"">
        <header class=""flex justify-between items-center mb-8 pb-4 border-b border-white/5"">
            <div>
                <h1 class=""text-3xl font-extrabold tracking-tight bg-gradient-to-r from-purple-400 via-pink-500 to-cyan-400 bg-clip-text text-transparent"">
                    Furi Music Console
                </h1>
                <p class=""text-sm text-slate-400"">Embedded Hardware Synth Controller</p>
            </div>
            <div class=""flex items-center gap-2"">
                <span class=""h-2.5 w-2.5 rounded-full bg-emerald-500 animate-pulse""></span>
                <span class=""text-xs font-semibold text-emerald-400 tracking-wider uppercase"">Connected via SSE</span>
            </div>
        </header>

        <div class=""grid grid-cols-1 lg:grid-cols-4 gap-6"">
            <!-- Controls Sidebar -->
            <div class=""lg:col-span-1 flex flex-col gap-6"">
                <!-- Master Settings -->
                <div class=""glass p-6 rounded-2xl flex flex-col gap-5 shadow-lg"">
                    <h2 class=""text-lg font-bold text-slate-200 flex items-center gap-2"">
                        <span>🎛️</span> Master Settings
                    </h2>
                    
                    <div>
                        <div class=""flex justify-between text-sm mb-1.5"">
                            <span class=""text-slate-400"">Tempo (BPM)</span>
                            <span id=""bpm-val"" class=""font-mono text-cyan-400 font-bold"">120</span>
                        </div>
                        <input type=""range"" id=""bpm"" min=""40"" min-value=""40"" max=""240"" step=""1"" value=""120"" 
                               class=""w-full h-1.5 bg-slate-800 rounded-lg appearance-none cursor-pointer accent-cyan-400"">
                    </div>

                    <div>
                        <div class=""flex justify-between text-sm mb-1.5"">
                            <span class=""text-slate-400"">Volume</span>
                            <span id=""volume-val"" class=""font-mono text-cyan-400 font-bold"">0.80</span>
                        </div>
                        <input type=""range"" id=""volume"" min=""0"" max=""1"" step=""0.02"" value=""0.80"" 
                               class=""w-full h-1.5 bg-slate-800 rounded-lg appearance-none cursor-pointer accent-cyan-400"">
                    </div>

                    <div>
                        <label class=""block text-sm text-slate-400 mb-1.5"">Oscillator Type</label>
                        <select id=""oscillatorType"" class=""w-full bg-slate-900 border border-white/10 rounded-lg px-3 py-2 text-sm text-slate-200 outline-none focus:border-purple-500"">
                            <option value=""sine"">Sine Wave</option>
                            <option value=""square"">Square Wave</option>
                            <option value=""triangle"">Triangle Wave</option>
                            <option value=""sawtooth"">Sawtooth Wave</option>
                        </select>
                    </div>
                </div>

                <!-- ADSR Envelope -->
                <div class=""glass p-6 rounded-2xl flex flex-col gap-4 shadow-lg"">
                    <h2 class=""text-lg font-bold text-slate-200 flex items-center gap-2"">
                        <span>📈</span> ADSR Envelope
                    </h2>
                    
                    <div>
                        <div class=""flex justify-between text-xs mb-1"">
                            <span class=""text-slate-400"">Attack (s)</span>
                            <span id=""attack-val"" class=""font-mono text-purple-400"">0.10</span>
                        </div>
                        <input type=""range"" id=""attack"" min=""0"" max=""2"" step=""0.05"" value=""0.10"" 
                               class=""w-full h-1 bg-slate-850 rounded-lg appearance-none cursor-pointer accent-purple-500"">
                    </div>

                    <div>
                        <div class=""flex justify-between text-xs mb-1"">
                            <span class=""text-slate-400"">Decay (s)</span>
                            <span id=""decay-val"" class=""font-mono text-purple-400"">0.20</span>
                        </div>
                        <input type=""range"" id=""decay"" min=""0"" max=""2"" step=""0.05"" value=""0.20"" 
                               class=""w-full h-1 bg-slate-850 rounded-lg appearance-none cursor-pointer accent-purple-500"">
                    </div>

                    <div>
                        <div class=""flex justify-between text-xs mb-1"">
                            <span class=""text-slate-400"">Sustain Level</span>
                            <span id=""sustain-val"" class=""font-mono text-purple-400"">0.80</span>
                        </div>
                        <input type=""range"" id=""sustain"" min=""0"" max=""1"" step=""0.05"" value=""0.80"" 
                               class=""w-full h-1 bg-slate-850 rounded-lg appearance-none cursor-pointer accent-purple-500"">
                    </div>

                    <div>
                        <div class=""flex justify-between text-xs mb-1"">
                            <span class=""text-slate-400"">Release (s)</span>
                            <span id=""release-val"" class=""font-mono text-purple-400"">0.30</span>
                        </div>
                        <input type=""range"" id=""release"" min=""0"" max=""2"" step=""0.05"" value=""0.30"" 
                               class=""w-full h-1 bg-slate-850 rounded-lg appearance-none cursor-pointer accent-purple-500"">
                    </div>
                </div>
            </div>

            <!-- Grid Sequencer and Macros -->
            <div class=""lg:col-span-3 flex flex-col gap-6"">
                <!-- Sound Bank & Modifiers Grid -->
                <div class=""glass p-6 rounded-2xl shadow-lg"">
                    <h2 class=""text-xl font-bold text-slate-200 mb-4 flex items-center gap-2"">
                        <span>🎵</span> Sound Bank & Modifier Grid
                    </h2>
                    <div id=""sound-bank-grid"" class=""flex flex-col gap-2"">
                        <!-- JS will inject rows here -->
                    </div>
                </div>

                <!-- Text-to-Sound Macro -->
                <div class=""glass p-6 rounded-2xl shadow-lg flex gap-4 items-center"">
                    <div class=""flex-1"">
                        <label class=""block text-sm font-semibold text-slate-300 mb-1.5"">Text-to-Sound Macro Generator</label>
                        <input type=""text"" id=""textMacro"" placeholder=""Type text to program melodic pentatonic loops...""
                               class=""w-full bg-slate-900 border border-white/10 rounded-lg px-4 py-2 text-sm text-slate-100 outline-none focus:border-cyan-400"">
                    </div>
                    <button id=""btnGenerate"" class=""self-end bg-gradient-to-r from-purple-500 to-pink-500 hover:from-purple-600 hover:to-pink-600 px-6 py-2 rounded-lg text-sm font-bold tracking-wide uppercase transition shadow-lg shadow-purple-500/20"">
                        Generate
                    </button>
                    <button id=""btnClear"" class=""self-end bg-slate-900 border border-white/10 hover:bg-slate-800 px-4 py-2 rounded-lg text-sm font-bold uppercase transition"">
                        Clear
                    </button>
                    <button id=""btnExportWav"" class=""self-end bg-slate-900 border border-white/10 hover:bg-slate-800 px-4 py-2 rounded-lg text-sm font-bold uppercase transition"">
                        Export WAV
                    </button>
                    <button id=""btnExportDsl"" class=""self-end bg-slate-900 border border-white/10 hover:bg-slate-800 px-4 py-2 rounded-lg text-sm font-bold uppercase transition"">
                        Export DSL
                    </button>
                </div>

                <!-- Step Sequencer Grid -->
                <div class=""glass p-6 rounded-2xl shadow-lg overflow-x-auto flex-1 flex flex-col justify-between min-h-[480px]"">
                    <div class=""flex justify-between items-center mb-4"">
                        <h2 class=""text-lg font-bold text-slate-200"">Step Sequencer Pattern</h2>
                        <span class=""text-xs text-slate-500"">A-Minor Pentatonic Scale</span>
                    </div>

                    <div class=""flex-1 flex flex-col justify-between"">
                        <div id=""sequencer-grid"" class=""grid grid-cols-17 gap-1.5 select-none min-w-[700px]"">
                            <!-- JS will dynamically inject the grid cells here -->
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script>
        const pentatonicScale = [""C6"", ""A5"", ""G5"", ""E5"", ""D5"", ""C5"", ""A4"", ""G4"", ""E4"", ""D4"", ""C4"", ""A3""];
        const stepsCount = 16;
        let activeStepsState = Array(stepsCount).fill(null);

        // Generate grid UI elements
        const gridContainer = document.getElementById(""sequencer-grid"");
        
        function rebuildGridUI() {
            gridContainer.innerHTML = '';
            
            // Header Row (Label + Step Index Headers)
            const labelCol = document.createElement(""div"");
            labelCol.className = ""text-slate-500 text-xs font-bold font-mono flex items-center pr-2"";
            labelCol.textContent = ""Note"";
            gridContainer.appendChild(labelCol);
            
            for (let s = 0; s < stepsCount; s++) {
                const headerCell = document.createElement(""div"");
                headerCell.className = `text-center text-xs font-mono font-bold py-1 text-slate-500 step-header-col-${s}`;
                headerCell.textContent = s.toString().padStart(2, '0');
                gridContainer.appendChild(headerCell);
            }

            // Note Rows
            pentatonicScale.forEach((note, noteIdx) => {
                const noteLabel = document.createElement(""div"");
                noteLabel.className = ""text-xs font-mono font-semibold flex items-center pr-2 text-slate-400"";
                noteLabel.textContent = note;
                gridContainer.appendChild(noteLabel);

                for (let s = 0; s < stepsCount; s++) {
                    const cell = document.createElement(""div"");
                    cell.className = `h-9 rounded cursor-pointer transition-all border border-white/5 bg-slate-900/60 hover:bg-slate-800/80 step-cell step-col-${s}`;
                    cell.dataset.step = s;
                    cell.dataset.note = note;

                    if (activeStepsState[s] === note) {
                        cell.classList.add(""active"");
                    }

                    cell.addEventListener(""click"", () => toggleStep(s, note));
                    gridContainer.appendChild(cell);
                }
            });
        }

        // Apply grid layout dynamically for 17 columns (1 for labels, 16 for steps)
        gridContainer.style.gridTemplateColumns = ""4.5rem repeat(16, minmax(0, 1fr))"";

        function toggleStep(stepIndex, note) {
            let nextNote = note;
            if (activeStepsState[stepIndex] === note) {
                nextNote = null;
            }
            activeStepsState[stepIndex] = nextNote;
            rebuildGridUI();
            postState({ steps: activeStepsState });
        }

        // POST api state updates
        function postState(payload) {
            fetch(""/api/state"", {
                method: ""POST"",
                headers: { ""Content-Type"": ""application/json"" },
                body: JSON.stringify(payload)
            }).catch(err => console.error(""Failed to post state: "", err));
        }

        // Bind control elements
        const bpmInput = document.getElementById(""bpm"");
        const bpmVal = document.getElementById(""bpm-val"");
        bpmInput.addEventListener(""input"", (e) => {
            bpmVal.textContent = e.target.value;
            postState({ bpm: parseFloat(e.target.value) });
        });

        const volumeInput = document.getElementById(""volume"");
        const volumeVal = document.getElementById(""volume-val"");
        volumeInput.addEventListener(""input"", (e) => {
            volumeVal.textContent = parseFloat(e.target.value).toFixed(2);
            postState({ volume: parseFloat(e.target.value) });
        });

        const oscSelect = document.getElementById(""oscillatorType"");
        oscSelect.addEventListener(""change"", (e) => {
            postState({ oscillatorType: e.target.value });
        });

        // ADSR Slider Binds
        const attackInput = document.getElementById(""attack"");
        const attackVal = document.getElementById(""attack-val"");
        const decayInput = document.getElementById(""decay"");
        const decayVal = document.getElementById(""decay-val"");
        const sustainInput = document.getElementById(""sustain"");
        const sustainVal = document.getElementById(""sustain-val"");
        const releaseInput = document.getElementById(""release"");
        const releaseVal = document.getElementById(""release-val"");

        function getAdsrPayload() {
            return {
                adsr: {
                    attack: parseFloat(attackInput.value),
                    decay: parseFloat(decayInput.value),
                    sustain: parseFloat(sustainInput.value),
                    release: parseFloat(releaseInput.value)
                }
            };
        }

        [attackInput, decayInput, sustainInput, releaseInput].forEach(input => {
            input.addEventListener(""input"", (e) => {
                const valSpan = document.getElementById(`${e.target.id}-val`);
                valSpan.textContent = parseFloat(e.target.value).toFixed(2);
                postState(getAdsrPayload());
            });
        });

        // Text Generator Macro
        const textMacro = document.getElementById(""textMacro"");
        const btnGenerate = document.getElementById(""btnGenerate"");
        btnGenerate.addEventListener(""click"", () => {
            if (textMacro.value) {
                postState({ text: textMacro.value });
                textMacro.value = """";
            }
        });
        textMacro.addEventListener(""keypress"", (e) => {
            if (e.key === ""Enter"" && textMacro.value) {
                postState({ text: textMacro.value });
                textMacro.value = """";
            }
        });

        // Clear button
        document.getElementById(""btnClear"").addEventListener(""click"", () => {
            activeStepsState = Array(stepsCount).fill(null);
            rebuildGridUI();
            postState({ clear: true });
        });

        // SSE Synchronization Setup
        let currentVisualCursor = -1;
        const eventSource = new EventSource(""/api/events"");

        eventSource.onmessage = function(event) {
            const state = JSON.parse(event.data);
            
            // Programmatic update of controls (doesn't trigger user input handlers)
            bpmInput.value = state.bpm;
            bpmVal.textContent = Math.round(state.bpm);

            volumeInput.value = state.volume;
            volumeVal.textContent = state.volume.toFixed(2);

            oscSelect.value = state.oscillatorType;

            attackInput.value = state.adsr.attack;
            attackVal.textContent = state.adsr.attack.toFixed(2);
            
            decayInput.value = state.adsr.decay;
            decayVal.textContent = state.adsr.decay.toFixed(2);
            
            sustainInput.value = state.adsr.sustain;
            sustainVal.textContent = state.adsr.sustain.toFixed(2);
            
            releaseInput.value = state.adsr.release;
            releaseVal.textContent = state.adsr.release.toFixed(2);

            // Update steps state
            let changed = false;
            for (let i = 0; i < stepsCount; i++) {
                if (activeStepsState[i] !== state.steps[i]) {
                    activeStepsState[i] = state.steps[i];
                    changed = true;
                }
            }

            if (changed) {
                rebuildGridUI();
            }

            // Sync visual playhead step cursor
            const playhead = state.currentStepIndex;
            if (playhead !== currentVisualCursor) {
                // Clear old highlight
                if (currentVisualCursor !== -1) {
                    document.querySelectorAll(`.step-col-${currentVisualCursor}`).forEach(el => el.classList.remove(""step-col-highlight""));
                    document.querySelector(`.step-header-col-${currentVisualCursor}`)?.classList.remove(""text-cyan-450"", ""scale-110"");
                }
                
                // Add new highlight
                currentVisualCursor = playhead;
                if (currentVisualCursor !== -1) {
                    document.querySelectorAll(`.step-col-${currentVisualCursor}`).forEach(el => el.classList.add(""step-col-highlight""));
                    document.querySelector(`.step-header-col-${currentVisualCursor}`)?.classList.add(""text-cyan-450"", ""scale-110"");
                }
            }
        };

        // Sound bank UI builder
        const bankContainer = document.getElementById(""sound-bank-grid"");
        
        function uploadFile(file, slotIdx) {
            fetch(`/api/import?slot=${slotIdx}&filename=${encodeURIComponent(file.name)}`, {
                method: ""POST"",
                body: file
            })
            .then(r => r.json())
            .then(data => {
                if (data.status === ""ok"") {
                    alert(`Slot ${slotIdx} imported successfully!`);
                } else {
                    alert(""Import failed: "" + data.error);
                }
            })
            .catch(err => alert(""Import error: "" + err));
        }

        function triggerSlot(slotIdx, modifier) {
            fetch(""/api/grid/trigger"", {
                method: ""POST"",
                headers: { ""Content-Type"": ""application/json"" },
                body: JSON.stringify({ slot: slotIdx, modifier: modifier })
            }).catch(err => console.error(""Trigger failed:"", err));
        }

        function rebuildBankUI() {
            bankContainer.innerHTML = '';
            for (let i = 0; i < 8; i++) {
                const row = document.createElement(""div"");
                row.className = ""flex flex-wrap items-center gap-2 p-2 bg-slate-900/60 rounded-lg border border-white/5"";
                
                const label = document.createElement(""div"");
                label.className = ""w-16 text-xs font-mono font-bold text-slate-400"";
                label.textContent = `Slot ${i}`;
                row.appendChild(label);

                // Hidden file input
                const fileInput = document.createElement(""input"");
                fileInput.type = ""file"";
                fileInput.className = ""hidden"";
                fileInput.id = `file-input-${i}`;
                fileInput.accept = "".txt,.wav"";
                fileInput.addEventListener(""change"", (e) => {
                    const file = e.target.files[0];
                    if (file) {
                        uploadFile(file, i);
                    }
                });
                row.appendChild(fileInput);

                const uploadBtn = document.createElement(""button"");
                uploadBtn.className = ""px-3 py-1 bg-slate-800 hover:bg-slate-700 text-xs font-bold rounded uppercase transition text-slate-300"";
                uploadBtn.textContent = ""Import"";
                uploadBtn.addEventListener(""click"", () => fileInput.click());
                row.appendChild(uploadBtn);

                // Modifier buttons
                const modifiers = [""none"", ""reverse"", ""pitchup"", ""pitchdown"", ""highpass""];
                const modLabels = [""Original"", ""Reverse"", ""Pitch Up"", ""Pitch Down"", ""High Pass""];
                
                modifiers.forEach((mod, modIdx) => {
                    const btn = document.createElement(""button"");
                    btn.className = ""px-3 py-1 bg-purple-900/40 hover:bg-purple-800/80 text-xs font-semibold rounded transition text-purple-200 border border-purple-800/50"";
                    btn.textContent = modLabels[modIdx];
                    btn.addEventListener(""click"", () => {
                        triggerSlot(i, mod);
                    });
                    row.appendChild(btn);
                });

                bankContainer.appendChild(row);
            }
        }

        // Export bindings
        document.getElementById(""btnExportWav"").addEventListener(""click"", () => {
            window.location.href = ""/api/export?type=wav"";
        });
        document.getElementById(""btnExportDsl"").addEventListener(""click"", () => {
            window.location.href = ""/api/export?type=dsl"";
        });

        // Initial setup
        rebuildGridUI();
        rebuildBankUI();
    </script>
</body>
</html>";
    }

    private void HandleImport(HttpListenerRequest request, HttpListenerResponse response)
    {
        string? slotStr = request.QueryString["slot"];
        string? filename = request.QueryString["filename"];

        if (string.IsNullOrEmpty(slotStr) || !int.TryParse(slotStr, out int slotIdx) || slotIdx < 0 || slotIdx >= 16)
        {
            SendJsonError(response, "Invalid slot index");
            return;
        }

        try
        {
            using var ms = new MemoryStream();
            request.InputStream.CopyTo(ms);
            byte[] data = ms.ToArray();

            bool isWav = filename?.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ?? false;
            
            if (isWav)
            {
                var samples = FuriMusicConsole.Core.IO.WavImporter.Import(data);
                var slot = new SoundSlot(samples, 44100, 2);
                _audioPlayer.SetSlot(slotIdx, slot);

                SendJsonOk(response);
            }
            else
            {
                string dslText = Encoding.UTF8.GetString(data);
                int depth = FuriMusicConsole.Core.DSL.DslParser.GetNestingDepth(
                    dslText,
                    idx => _audioPlayer.GetSlot(idx).DslContent,
                    path => {
                        try { return File.ReadAllText(path); } catch { return null; }
                    },
                    new HashSet<string>()
                );

                if (depth > 3)
                {
                    SendJsonError(response, $"Nesting depth {depth} exceeds the maximum limit of 3.");
                    return;
                }

                var slot = new SoundSlot(dslText);
                _audioPlayer.SetSlot(slotIdx, slot);

                SendJsonOk(response);
            }
        }
        catch (Exception ex)
        {
            SendJsonError(response, ex.Message);
        }
    }

    private void HandleExport(HttpListenerRequest request, HttpListenerResponse response)
    {
        string? type = request.QueryString["type"]?.ToLowerInvariant();
        if (type == "wav")
        {
            string tempFile = Path.Combine(Directory.GetCurrentDirectory(), "temp_export.wav");
            try
            {
                FuriMusicConsole.Core.IO.WavExporter.Export(tempFile, _mixer, 4.0, FuriMusicConsole.Core.IO.WavBitDepth.Bits16);
                byte[] wavBytes = File.ReadAllBytes(tempFile);
                File.Delete(tempFile);

                response.StatusCode = 200;
                response.ContentType = "audio/wav";
                response.Headers.Add("Content-Disposition", "attachment; filename=\"export.wav\"");
                response.ContentLength64 = wavBytes.Length;
                response.OutputStream.Write(wavBytes);
                response.Close();
            }
            catch (Exception ex)
            {
                SendJsonError(response, "Export failed: " + ex.Message);
            }
        }
        else
        {
            var sb = new StringBuilder();
            sb.AppendLine($"bpm {_sequencer.BPM.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            sb.AppendLine($"volume {_audioPlayer.Volume.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            if (_mixer.Voices.Count > 0)
            {
                var oscType = _mixer.Voices[0].GetType().Name.Replace("Oscillator", "").ToLowerInvariant();
                sb.AppendLine($"oscillator {oscType}");
            }
            sb.AppendLine($"adsr {_envelope.AttackTime.ToString(System.Globalization.CultureInfo.InvariantCulture)} {_envelope.DecayTime.ToString(System.Globalization.CultureInfo.InvariantCulture)} {_envelope.SustainLevel.ToString(System.Globalization.CultureInfo.InvariantCulture)} {_envelope.ReleaseTime.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            for (int i = 0; i < _sequencer.Steps.Length; i++)
            {
                if (!string.IsNullOrEmpty(_sequencer.Steps[i]))
                {
                    sb.AppendLine($"step {i} {_sequencer.Steps[i]}");
                }
            }

            byte[] dslBytes = Encoding.UTF8.GetBytes(sb.ToString());
            response.StatusCode = 200;
            response.ContentType = "text/plain";
            response.Headers.Add("Content-Disposition", "attachment; filename=\"sequence.txt\"");
            response.ContentLength64 = dslBytes.Length;
            response.OutputStream.Write(dslBytes);
            response.Close();
        }
    }

    private void HandleGridTrigger(HttpListenerRequest request, HttpListenerResponse response)
    {
        try
        {
            using var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8);
            var body = reader.ReadToEnd();

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (root.TryGetProperty("slot", out var slotProp) && root.TryGetProperty("modifier", out var modProp))
            {
                int slotIdx = slotProp.GetInt32();
                string modifier = modProp.GetString()?.ToLowerInvariant() ?? "none";

                var slot = _audioPlayer.GetSlot(slotIdx);
                
                float speed = 1.0f;
                bool reverse = false;
                bool highPass = false;

                if (modifier == "reverse" || modifier == "rev") reverse = true;
                else if (modifier == "pitchup" || modifier == "up") speed = 1.5f;
                else if (modifier == "pitchdown" || modifier == "down") speed = 0.5f;
                else if (modifier == "highpass" || modifier == "hp" || modifier == "hpf") highPass = true;

                if (slot.Type == SoundSlotType.Wav && slot.WavBuffer != null)
                {
                    _mixer.TriggerSample(slot.WavBuffer, speed, reverse, highPass);
                }
                else if (slot.Type == SoundSlotType.Dsl && slot.DslContent != null)
                {
                    var parsed = FuriMusicConsole.Core.DSL.DslParser.Parse(slot.DslContent);
                    if (parsed.Success)
                    {
                        _mixer.TriggerNested(parsed, _sequencer.BPM, speed, reverse, highPass, (dir, pbpm, lvl) => _audioPlayer.TriggerNested(dir, pbpm, lvl), 1, $"Slot {slotIdx}");
                    }
                }

                SendJsonOk(response);
            }
            else
            {
                SendJsonError(response, "Missing slot or modifier parameter");
            }
        }
        catch (Exception ex)
        {
            SendJsonError(response, ex.Message);
        }
    }

    private void SendJsonOk(HttpListenerResponse response)
    {
        try
        {
            response.StatusCode = 200;
            response.ContentType = "application/json";
            byte[] bytes = Encoding.UTF8.GetBytes("{\"status\":\"ok\"}");
            response.OutputStream.Write(bytes);
            response.Close();
        }
        catch { }
    }

    private void SendJsonError(HttpListenerResponse response, string message)
    {
        try
        {
            response.StatusCode = 400;
            response.ContentType = "application/json";
            byte[] bytes = Encoding.UTF8.GetBytes($"{{\"status\":\"error\",\"error\":\"{message}\"}}");
            response.OutputStream.Write(bytes);
            response.Close();
        }
        catch { }
    }
}
