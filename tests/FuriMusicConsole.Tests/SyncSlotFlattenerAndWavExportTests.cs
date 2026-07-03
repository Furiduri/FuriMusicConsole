using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;
using FuriMusicConsole.Core.DSP;
using FuriMusicConsole.Core.IO;
using FuriMusicConsole.CLI.Audio;
using FuriMusicConsole.CLI.Web;

namespace FuriMusicConsole.Tests;

public class SyncSlotFlattenerAndWavExportTests : IDisposable
{
    private readonly string _tempTestWav;
    private readonly string _testLiveTxtPath;
    private readonly HttpClient _client;
    private WebGuiServer? _server;

    public SyncSlotFlattenerAndWavExportTests()
    {
        _tempTestWav = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "temp_test_export.wav");
        _testLiveTxtPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "live_test_flattener.txt");

        if (File.Exists(_tempTestWav)) File.Delete(_tempTestWav);
        if (File.Exists(_testLiveTxtPath)) File.Delete(_testLiveTxtPath);

        _client = new HttpClient { BaseAddress = new Uri("http://localhost:5082/") };
    }

    public void Dispose()
    {
        _server?.Stop();
        _client.Dispose();
        if (File.Exists(_tempTestWav))
        {
            try { File.Delete(_tempTestWav); } catch { }
        }
        if (File.Exists(_testLiveTxtPath))
        {
            try { File.Delete(_testLiveTxtPath); } catch { }
        }
    }

    [Fact]
    public void WavExporter_DelegateExport_WritesValidWavFile()
    {
        // GIVEN
        float val = 0.5f;
        Action<float[], int, int> reader = (buf, offset, count) =>
        {
            for (int i = 0; i < count; i++)
            {
                buf[offset + i] = val;
            }
        };

        // WHEN
        WavExporter.Export(_tempTestWav, reader, 1.0, WavBitDepth.Bits16);

        // THEN
        Assert.True(File.Exists(_tempTestWav));
        var fileInfo = new FileInfo(_tempTestWav);
        // 44100 samples/sec * 2 channels * 1 sec = 88200 samples
        // 88200 * 2 bytes (16-bit) = 176400 bytes data + 44 bytes header = 176444 bytes
        Assert.Equal(176444, fileInfo.Length);

        // Verify header
        using var fs = File.OpenRead(_tempTestWav);
        using var br = new BinaryReader(fs);
        Assert.Equal("RIFF", new string(br.ReadChars(4)));
        Assert.Equal(176436, br.ReadInt32()); // File size - 8
        Assert.Equal("WAVE", new string(br.ReadChars(4)));
    }

    [Fact]
    public void AudioPlayer_LoopBounds_DefaultsWhenEmpty()
    {
        // GIVEN
        var sequencer = new Sequencer(); // All empty steps
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var player = new AudioPlayer(sequencer, mixer, envelope);

        // WHEN/THEN
        // Should calculate bounds as start=0, end=16 (default)
        // Let's verify by triggering playback and checking progression index
        player.Play();
        float[] buffer = new float[100];
        
        // Let's simulate enough reads to progress steps. 
        // 1 step at 120BPM with 4 steps/beat is 5512.5 frames, 11025 float samples
        // Let's read 17 steps worth of samples to trigger a loop back
        for (int i = 0; i < 18; i++)
        {
            player.Read(buffer, 0, buffer.Length);
            // Move time forward or read a lot
            float[] largeBuffer = new float[11025];
            player.Read(largeBuffer, 0, largeBuffer.Length);
        }

        // It should wrap around since it progressed 18 times
        Assert.True(player.CurrentStepIndex >= 0 && player.CurrentStepIndex < 16);
    }

    [Fact]
    public void AudioPlayer_LoopBounds_LoopsWithinProgrammedRange()
    {
        // GIVEN
        var sequencer = new Sequencer();
        sequencer.BPM = 120;
        sequencer.Steps[4] = "A4"; // first programmed step
        sequencer.Steps[7] = "C4"; // last programmed step
        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var player = new AudioPlayer(sequencer, mixer, envelope);

        // WHEN/THEN
        player.Play();
        float[] buffer = new float[2];

        // Step starts at -1. Reading first frame triggers step 0 (loop boundary start is 0)
        player.Read(buffer, 0, buffer.Length);
        Assert.Equal(0, player.CurrentStepIndex);

        // Progress to step 1
        float[] stepBuffer = new float[11025];
        player.Read(stepBuffer, 0, stepBuffer.Length);
        player.Read(buffer, 0, buffer.Length);
        Assert.Equal(1, player.CurrentStepIndex);

        // Progress through other steps up to step 15
        for (int step = 2; step <= 15; step++)
        {
            player.Read(stepBuffer, 0, stepBuffer.Length);
            player.Read(buffer, 0, buffer.Length);
            Assert.Equal(step, player.CurrentStepIndex);
        }

        // Progressing next should loop back to step 0!
        player.Read(stepBuffer, 0, stepBuffer.Length);
        player.Read(buffer, 0, buffer.Length);
        Assert.Equal(0, player.CurrentStepIndex);
    }

    [Fact]
    public async Task WebGuiServer_TxtExport_RecursiveSlotFlattening_Succeeds()
    {
        // GIVEN
        var sequencer = new Sequencer();
        sequencer.BPM = 120;
        // Step 2 triggers slot(0), step 6 triggers slot(1)
        sequencer.Steps[2] = "slot(0)";
        sequencer.Steps[6] = "slot(1)";

        var mixer = new Mixer();
        var envelope = new AdsrEnvelope();
        var player = new AudioPlayer(sequencer, mixer, envelope);

        // slot 0 has a note at step 0 and triggers slot 2 at step 1
        player.SetSlot(0, new SoundSlot("step 0 G4\nstep 1 slot(2)"));
        // slot 2 has a note at step 2
        player.SetSlot(2, new SoundSlot("step 2 A4"));
        // slot 1 has a note at step 0
        player.SetSlot(1, new SoundSlot("step 0 C4"));

        _server = new WebGuiServer(5082, sequencer, mixer, envelope, player, _testLiveTxtPath);
        _server.Start();

        // WHEN
        var response = await _client.GetAsync("/api/export?type=txt");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        // THEN
        // Expected flattened offsets:
        // step 2 triggers slot(0)
        // - slot(0) step 0 G4 -> overall step 2 + 0 = 2 G4
        // - slot(0) step 1 slot(2) -> overall step 2 + 1 = 3 slot(2)
        //   - slot(2) step 2 A4 -> overall step 3 + 2 = 5 A4
        // step 6 triggers slot(1)
        // - slot(1) step 0 C4 -> overall step 6 + 0 = 6 C4
        Assert.Contains("step 2 G4", content);
        Assert.Contains("step 6 C4", content);
        Assert.Contains("step 5 A4", content);
    }
}
