using System.IO;
using System.Windows.Media;
using Windows.Media.SpeechSynthesis;

namespace LunarisPDF.Services;

public sealed class VoiceChoice
{
    public string Id { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Language { get; init; } = string.Empty;
    public override string ToString() => $"{DisplayName} ({Language})";
}

/// <summary>
/// 100% offline Windows Speech Synthesis (Read Aloud) engine using WinRT SpeechSynthesizer
/// and WPF MediaPlayer with private temp audio cleanup.
/// </summary>
public sealed class PdfSpeechService : IDisposable
{
    private readonly SpeechSynthesizer _synth = new();
    private readonly MediaPlayer _player = new();
    private string? _currentTempWav;
    private bool _isPaused;

    public event EventHandler? PlaybackCompleted;

    public PdfSpeechService()
    {
        _player.MediaEnded += (_, _) =>
        {
            _isPaused = false;
            PlaybackCompleted?.Invoke(this, EventArgs.Empty);
        };
    }

    public static List<VoiceChoice> GetInstalledVoices()
    {
        var list = new List<VoiceChoice>();
        try
        {
            foreach (var v in SpeechSynthesizer.AllVoices)
            {
                list.Add(new VoiceChoice { Id = v.Id, DisplayName = v.DisplayName, Language = v.Language });
            }
        }
        catch { }
        return list;
    }

    public async Task SpeakAsync(string text, string? voiceId, double rate)
    {
        Stop();
        if (string.IsNullOrWhiteSpace(text)) return;

        if (!string.IsNullOrWhiteSpace(voiceId))
        {
            var match = SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Id == voiceId);
            if (match != null) _synth.Voice = match;
        }
        _synth.Options.SpeakingRate = Math.Clamp(rate, 0.6, 2.0);

        string safeText = text.Length > 12000 ? text[..12000] : text;
        using var synthStream = await _synth.SynthesizeTextToStreamAsync(safeText);

        string tempDir = Path.GetDirectoryName(SecurityService.CreatePrivateTempPdfPath())!;
        string wavPath = Path.Combine(tempDir, $"tts_{Guid.NewGuid():N}.wav");
        using (var src = synthStream.AsStreamForRead())
        using (var dst = File.Create(wavPath))
        {
            await src.CopyToAsync(dst);
        }

        _currentTempWav = wavPath;
        _isPaused = false;
        _player.Open(new Uri(wavPath));
        _player.Play();
    }

    public bool TogglePause()
    {
        if (string.IsNullOrEmpty(_currentTempWav)) return false;
        if (_isPaused)
        {
            _player.Play();
            _isPaused = false;
        }
        else
        {
            _player.Pause();
            _isPaused = true;
        }
        return _isPaused;
    }

    public void Stop()
    {
        try
        {
            _player.Stop();
            _player.Close();
        }
        catch { }
        _isPaused = false;
        if (!string.IsNullOrEmpty(_currentTempWav))
        {
            SecurityService.SafeDeleteFile(_currentTempWav);
            _currentTempWav = null;
        }
    }

    public void Dispose()
    {
        Stop();
        _synth.Dispose();
    }
}
