using System;
using System.IO;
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
        _server = new WebGuiServer(_testPort, _sequencer, _mixer, _envelope, _audioPlayer, _testLiveTxtPath);
        _server.Start();

        var response = await _client.GetAsync("/");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("<!DOCTYPE html>", content);
        Assert.Contains("Furi Music", content);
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
}
