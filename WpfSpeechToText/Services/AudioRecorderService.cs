using System.IO;
using NAudio.Wave;

namespace WpfSpeechToText.Services;

public sealed class AudioRecorderService : IAudioRecorderService
{
    private WaveInEvent? _waveIn;
    private MemoryStream? _audioStream;
    private WaveFileWriter? _waveWriter;
    private readonly SynchronizationContext? _syncContext;

    public bool IsRecording => _waveIn != null;

    public event EventHandler<float>? AudioLevelChanged;

    public AudioRecorderService()
    {
        _syncContext = SynchronizationContext.Current;
    }

    public void StartRecording()
    {
        if (IsRecording)
            throw new InvalidOperationException("Already recording.");

        _audioStream = new MemoryStream();
        _waveIn = new WaveInEvent
        {
            WaveFormat = new WaveFormat(sampleRate: 16000, channels: 1)
        };

        _waveWriter = new WaveFileWriter(_audioStream, _waveIn.WaveFormat);

        _waveIn.DataAvailable += OnDataAvailable;
        _waveIn.StartRecording();
    }

    public byte[] StopRecording()
    {
        if (_waveIn is null || _waveWriter is null || _audioStream is null)
            throw new InvalidOperationException("Not currently recording.");

        _waveIn.StopRecording();
        _waveIn.DataAvailable -= OnDataAvailable;
        _waveIn.Dispose();
        _waveIn = null;

        _waveWriter.Flush();
        var audioData = _audioStream.ToArray();

        _waveWriter.Dispose();
        _waveWriter = null;
        _audioStream = null;

        return audioData;
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        _waveWriter?.Write(e.Buffer, 0, e.BytesRecorded);

        float max = 0;
        for (int i = 0; i < e.BytesRecorded; i += 2)
        {
            short sample = (short)(e.Buffer[i] | (e.Buffer[i + 1] << 8));
            float abs = Math.Abs(sample / 32768f);
            if (abs > max) max = abs;
        }

        if (_syncContext is not null)
            _syncContext.Post(_ => AudioLevelChanged?.Invoke(this, max), null);
        else
            AudioLevelChanged?.Invoke(this, max);
    }

    public void Dispose()
    {
        if (_waveIn is not null)
        {
            _waveIn.StopRecording();
            _waveIn.Dispose();
            _waveIn = null;
        }

        _waveWriter?.Dispose();
        _waveWriter = null;

        _audioStream?.Dispose();
        _audioStream = null;
    }
}
