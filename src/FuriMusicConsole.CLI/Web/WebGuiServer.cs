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
                HandleGetLive(request, response);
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
            string? targetStr = null;
            if (root.TryGetProperty("target", out var targetProp))
            {
                targetStr = targetProp.GetString()?.ToLowerInvariant();
            }
            if (root.TryGetProperty("text", out var textProp))
            {
                var textVal = textProp.GetString();
                if (textVal != null)
                {
                    var dslRes = DslParser.Parse("text: " + textVal);
                    if (dslRes.Success)
                    {
                        if (targetStr != null && targetStr.StartsWith("slot_", StringComparison.OrdinalIgnoreCase))
                        {
                            var parts = targetStr.Split('_');
                            if (parts.Length == 2 && int.TryParse(parts[1], out int slotIdx) && slotIdx >= 0 && slotIdx < 16)
                            {
                                var slotSb = new StringBuilder();
                                foreach (var kvp in dslRes.StepUpdates)
                                {
                                    if (kvp.Key >= 0 && !string.IsNullOrEmpty(kvp.Value))
                                    {
                                        slotSb.AppendLine($"step {kvp.Key} {kvp.Value}");
                                    }
                                }
                                _audioPlayer.SetSlot(slotIdx, new SoundSlot(slotSb.ToString()));
                            }
                        }
                        else
                        {
                            Array.Clear(_sequencer.Steps, 0, _sequencer.Steps.Length);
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
            if (root.TryGetProperty("action", out var actionProp))
            {
                var action = actionProp.GetString()?.ToLowerInvariant();
                if (action == "play")
                {
                    _audioPlayer.Play();
                }
                else if (action == "pause")
                {
                    _audioPlayer.Pause();
                }
                else if (action == "stop")
                {
                    _audioPlayer.Stop();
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

    private void HandleGetLive(HttpListenerRequest request, HttpListenerResponse response)
    {
        try
        {
            string content;
            string? slotQuery = request.QueryString["slot"];
            if (!string.IsNullOrEmpty(slotQuery))
            {
                if (!int.TryParse(slotQuery, out int slotIdx) || slotIdx < 0 || slotIdx >= 16)
                {
                    SendJsonError(response, "Invalid slot index");
                    return;
                }

                var slot = _audioPlayer.GetSlot(slotIdx);
                content = slot.Type == SoundSlotType.Dsl ? (slot.DslContent ?? string.Empty) : string.Empty;
            }
            else
            {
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

            string? slotQuery = request.QueryString["slot"];
            if (!string.IsNullOrEmpty(slotQuery))
            {
                if (!int.TryParse(slotQuery, out int slotIdx) || slotIdx < 0 || slotIdx >= 16)
                {
                    SendJsonError(response, "Invalid slot index");
                    return;
                }

                var parseResult = DslParser.Parse(body);
                if (!parseResult.Success || parseResult.Errors.Count > 0)
                {
                    response.StatusCode = 400;
                    response.ContentType = "application/json";
                    var errorObj = new { status = "error", errors = parseResult.Errors };
                    byte[] errBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(errorObj));
                    response.OutputStream.Write(errBytes);
                    response.Close();
                    return;
                }

                int depth = DslParser.GetNestingDepth(
                    body,
                    idx => _audioPlayer.GetSlot(idx).DslContent,
                    path => { try { return File.ReadAllText(path); } catch { return null; } },
                    new HashSet<string>()
                );

                if (depth > 3)
                {
                    SendJsonError(response, $"Nesting depth {depth} exceeds the maximum limit of 3.");
                    return;
                }

                var newSlot = new SoundSlot(body);
                _audioPlayer.SetSlot(slotIdx, newSlot);
                SendJsonOk(response);
                return;
            }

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
            currentStepIndex = _audioPlayer.CurrentStepIndex,
            isPlaying = _audioPlayer.IsPlaying
        };

        return JsonSerializer.Serialize(stateObj);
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
                    path =>
                    {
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
                _audioPlayer.Reset();
                _audioPlayer.Play();
                FuriMusicConsole.Core.IO.WavExporter.Export(tempFile, (buf, off, cnt) => _audioPlayer.Read(buf, off, cnt), 4.0, FuriMusicConsole.Core.IO.WavBitDepth.Bits16);
                _audioPlayer.Stop();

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
            
            var flattened = GetFlattenedSteps();
            var sortedKeys = new List<int>(flattened.Keys);
            sortedKeys.Sort();
            foreach (var stepIdx in sortedKeys)
            {
                sb.AppendLine($"step {stepIdx} {flattened[stepIdx]}");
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

    private Dictionary<int, string> GetFlattenedSteps()
    {
        var flatNotes = new Dictionary<int, string>();
        var visitedSlots = new HashSet<int>();
        FlattenSteps(_sequencer.Steps, 0, visitedSlots, 1, flatNotes);
        return flatNotes;
    }

    private void FlattenSteps(string?[] steps, int baseOffset, HashSet<int> visitedSlots, int currentDepth, Dictionary<int, string> flatNotes)
    {
        if (currentDepth > 3) return;

        for (int i = 0; i < steps.Length; i++)
        {
            var note = steps[i];
            if (string.IsNullOrEmpty(note)) continue;

            if (note.StartsWith("slot(", StringComparison.OrdinalIgnoreCase))
            {
                int endIdx = note.IndexOf(')');
                if (endIdx > 5)
                {
                    var args = note.Substring(5, endIdx - 5).Split(',');
                    if (args.Length > 0 && int.TryParse(args[0].Trim(), out int slotIndex))
                    {
                        if (slotIndex >= 0 && slotIndex < 16)
                        {
                            if (!visitedSlots.Contains(slotIndex))
                            {
                                visitedSlots.Add(slotIndex);
                                var slot = _audioPlayer.GetSlot(slotIndex);
                                if (slot.Type == SoundSlotType.Dsl && slot.DslContent != null)
                                {
                                    var parsed = DslParser.Parse(slot.DslContent);
                                    if (parsed.Success)
                                    {
                                        int maxIndex = 0;
                                        foreach (var kvp in parsed.StepUpdates)
                                        {
                                            if (kvp.Key > maxIndex) maxIndex = kvp.Key;
                                        }
                                        var slotSteps = new string?[maxIndex + 1];
                                        foreach (var kvp in parsed.StepUpdates)
                                        {
                                            if (kvp.Key >= 0)
                                            {
                                                slotSteps[kvp.Key] = kvp.Value;
                                            }
                                        }
                                        FlattenSteps(slotSteps, baseOffset + i, visitedSlots, currentDepth + 1, flatNotes);
                                    }
                                }
                                visitedSlots.Remove(slotIndex);
                            }
                        }
                    }
                }
            }
            else
            {
                flatNotes[baseOffset + i] = note;
            }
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
