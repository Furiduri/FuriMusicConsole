using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.CLI.Audio;
using FuriMusicConsole.CLI.Web;
using Xunit;

namespace FuriMusicConsole.Tests;

public class WebGuiServerTests : IDisposable
{
    private readonly int _testPort = 5081;
    private readonly string _testLiveTxtPath;
    private readonly Sequencer _sequencer;
    private readonly Mixer _mixer;
    private readonly AdsrEnvelope _envelope;
    private readonly AudioPlayer _audioPlayer;
    private WebGuiServer? _server;
    private readonly HttpClient _client;

    public WebGuiServerTests()
    {
        _testLiveTxtPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "live_test.txt");
        if (File.Exists(_testLiveTxtPath))
        {
            File.Delete(_testLiveTxtPath);
        }

        _sequencer = new Sequencer { BPM = 120 };
        _mixer = new Mixer { MasterVolume = 0.5f };
        _envelope = new AdsrEnvelope { AttackTime = 0.1f, DecayTime = 0.2f, SustainLevel = 0.8f, ReleaseTime = 0.3f };
        _audioPlayer = new AudioPlayer(_sequencer, _mixer, _envelope);

        _client = new HttpClient
        {
            BaseAddress = new Uri($"http://localhost:{_testPort}/")
        };
    }

    public void Dispose()
    {
        _server?.Stop();
        _client.Dispose();
        if (File.Exists(_testLiveTxtPath))
        {
            try
            {
                File.Delete(_testLiveTxtPath);
            }
            catch { }
        }
    }

    [Fact]
    public async Task Get_Root_ReturnsHtmlDashboard()
    {
        // For testing static file serving, we ensure Web/client/dist/index.html is created relative to output directory or simulated
        string distDir = Path.Combine(AppContext.BaseDirectory, "Web/client/dist");
        Directory.CreateDirectory(distDir);
        File.WriteAllText(Path.Combine(distDir, "index.html"), "<!DOCTYPE html><html><body>Furi Music Studio</body></html>");

        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var response = await _client.GetAsync("/");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("<!DOCTYPE html>", content);
        Assert.Contains("Furi Music Studio", content);
    }

    [Fact]
    public async Task Get_MimeTypes_ReturnsCorrectHeaders()
    {
        string distDir = Path.Combine(AppContext.BaseDirectory, "Web/client/dist");
        Directory.CreateDirectory(distDir);
        File.WriteAllText(Path.Combine(distDir, "test.js"), "console.log(1);");
        File.WriteAllText(Path.Combine(distDir, "test.css"), "body {}");

        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var jsRes = await _client.GetAsync("/test.js");
        Assert.Equal(System.Net.HttpStatusCode.OK, jsRes.StatusCode);
        Assert.Equal("application/javascript", jsRes.Content.Headers.ContentType?.MediaType);

        var cssRes = await _client.GetAsync("/test.css");
        Assert.Equal(System.Net.HttpStatusCode.OK, cssRes.StatusCode);
        Assert.Equal("text/css", cssRes.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_PathTraversal_ReturnsForbidden()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        using var client = new System.Net.Sockets.TcpClient("localhost", _testPort);
        using var stream = client.GetStream();
        byte[] requestBytes = Encoding.ASCII.GetBytes("GET /../foo.txt HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(requestBytes, 0, requestBytes.Length);

        using var reader = new StreamReader(stream, Encoding.ASCII);
        string responseHeader = await reader.ReadLineAsync() ?? "";
        Assert.Contains("403", responseHeader);
    }


    [Fact]
    public async Task Post_State_UpdatesParametersAndWritesFile()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var json = "{\"bpm\":138.5, \"volume\":0.8, \"oscillatorType\":\"sawtooth\", \"adsr\":{\"attack\":0.2,\"decay\":0.3,\"sustain\":0.7,\"release\":0.5}}";
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/state", content);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        // Verify state is updated in memory
        Assert.Equal(138.5, _sequencer.BPM);
        Assert.Equal(0.8f, _audioPlayer.Volume);
        Assert.Equal(0.2f, _envelope.AttackTime);
        Assert.Equal(0.3f, _envelope.DecayTime);
        Assert.Equal(0.7f, _envelope.SustainLevel);
        Assert.Equal(0.5f, _envelope.ReleaseTime);

        // Verify the file was written containing updated parameters
        Assert.True(File.Exists(_testLiveTxtPath));
        var fileContent = await File.ReadAllTextAsync(_testLiveTxtPath);
        Assert.Contains("bpm 138.5", fileContent, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("volume 0.8", fileContent, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("oscillator sawtooth", fileContent, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("adsr 0.2 0.3 0.7 0.5", fileContent, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Get_Events_ReturnsSseStream()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/events");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task FeedbackLoopPrevention_SkipsReloadOnMatchingHash()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var json = "{\"bpm\":130.0, \"volume\":0.7, \"oscillatorType\":\"triangle\", \"adsr\":{\"attack\":0.1,\"decay\":0.15,\"sustain\":0.8,\"release\":0.4}}";
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/state", content);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        // Verify the file was written and its hash is cached
        Assert.True(File.Exists(_testLiveTxtPath));
        var fileText = await File.ReadAllTextAsync(_testLiveTxtPath);
        var expectedHash = WebGuiServer.ComputeHash(fileText);

        Assert.Equal(expectedHash, _server.LastWriteHash);
    }

    [Fact]
    public async Task Get_Proxy_RoutesToDevProxy()
    {
        // Set up a mock local Vite dev server listening on a separate port
        int mockVitePort = 5190;
        using var mockViteServer = new HttpListener();
        mockViteServer.Prefixes.Add($"http://localhost:{mockVitePort}/");
        mockViteServer.Start();

        var mockTask = Task.Run(() =>
        {
            var ctx = mockViteServer.GetContext();
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = "text/plain";
            byte[] buf = Encoding.UTF8.GetBytes("mocked dev proxy body");
            ctx.Response.OutputStream.Write(buf);
            ctx.Response.Close();
        });

        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.UseDevProxy = true;
        _server.DevProxyUrl = $"http://localhost:{mockVitePort}";
        _server.Start();

        var response = await _client.GetAsync("/some-random-asset.js");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("mocked dev proxy body", body);

        await mockTask;
        mockViteServer.Stop();
    }

    [Fact]
    public async Task Get_Live_ReturnsRawContent()
    {
        var expectedContent = "bpm 140\nvolume 0.5";
        await File.WriteAllTextAsync(_testLiveTxtPath, expectedContent);

        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var response = await _client.GetAsync("/api/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Equal(expectedContent, content);
    }

    [Fact]
    public async Task Post_Live_WritesValidDslAndUpdatesState()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var validDsl = "bpm 135.2\nvolume 0.75\noscillator square\nadsr 0.15 0.25 0.65 0.45\nstep 2 A4";
        var content = new StringContent(validDsl, Encoding.UTF8, "text/plain");

        var response = await _client.PostAsync("/api/live", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Verify written file
        var fileContent = await File.ReadAllTextAsync(_testLiveTxtPath);
        Assert.Equal(validDsl, fileContent);

        // Verify state is updated in memory
        Assert.Equal(135.2, _sequencer.BPM);
        Assert.Equal(0.75f, _audioPlayer.Volume);
        Assert.Equal(0.15f, _envelope.AttackTime);
        Assert.Equal(0.25f, _envelope.DecayTime);
        Assert.Equal(0.65f, _envelope.SustainLevel);
        Assert.Equal(0.45f, _envelope.ReleaseTime);
        Assert.Equal("A4", _sequencer.Steps[2]);
    }

    [Fact]
    public async Task Post_Live_InvalidDsl_Returns400WithErrors()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var invalidDsl = "bpm invalid_bpm\noscillator invalid_osc";
        var content = new StringContent(invalidDsl, Encoding.UTF8, "text/plain");

        var response = await _client.PostAsync("/api/live", content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var responseString = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"error\"", responseString);
        Assert.Contains("Invalid BPM value", responseString);
        Assert.Contains("Invalid oscillator type", responseString);
    }
    [Fact]
    public async Task Get_Live_WithValidSlotQuery_ReturnsDslSlotContent()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var expectedDsl = "bpm 120\nvolume 0.5";
        _audioPlayer.SetSlot(2, new SoundSlot(expectedDsl));

        var response = await _client.GetAsync("/api/live?slot=2");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Equal(expectedDsl, content);
    }

    [Fact]
    public async Task Get_Live_WithInvalidSlotQuery_Returns400()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var response = await _client.GetAsync("/api/live?slot=99");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_Live_WithValidSlotQuery_ParsesAndSetsSlot()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var validDsl = "bpm 110\nvolume 0.4";
        var content = new StringContent(validDsl, Encoding.UTF8, "text/plain");

        var response = await _client.PostAsync("/api/live?slot=3", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var slot = _audioPlayer.GetSlot(3);
        Assert.Equal(SoundSlotType.Dsl, slot.Type);
        Assert.Equal(validDsl, slot.DslContent);
    }

    [Fact]
    public async Task Post_Live_WithSlotQueryExceedingDepthLimit_Returns400()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        // 4 levels of nesting: slot(4) -> slot(5) -> slot(6) -> slot(7)
        _audioPlayer.SetSlot(5, new SoundSlot("step 0 slot(6)"));
        _audioPlayer.SetSlot(6, new SoundSlot("step 0 slot(7)"));
        _audioPlayer.SetSlot(7, new SoundSlot("bpm 100"));

        var content = new StringContent("step 0 slot(5)", Encoding.UTF8, "text/plain");
        var response = await _client.PostAsync("/api/live?slot=4", content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("exceeds the maximum limit", body);
    }

    [Fact]
    public async Task Post_State_WithActionPlayPauseStop_UpdatesAudioPlayerState()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        // Play
        var content = new StringContent("{\"action\":\"play\"}", Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/state", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(_audioPlayer.IsPlaying);

        // Pause
        content = new StringContent("{\"action\":\"pause\"}", Encoding.UTF8, "application/json");
        response = await _client.PostAsync("/api/state", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // Note: Pause triggers a fade out, but let's check that action does not crash and updates internal states/fade remaining.
        // Let's call Stop
        content = new StringContent("{\"action\":\"stop\"}", Encoding.UTF8, "application/json");
        response = await _client.PostAsync("/api/state", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(_audioPlayer.IsPlaying);
    }

    [Fact]
    public async Task GetStateJson_SerializesIsPlaying()
    {
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        _audioPlayer.Play();
        // Trigger a broadcast or query directly through a helper if public, or GET events first line.
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/events");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        // Read the first event from stream
        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);
        var line = await reader.ReadLineAsync();
        Assert.NotNull(line);
        Assert.Contains("isPlaying", line);
        Assert.Contains("true", line);
    }
}


