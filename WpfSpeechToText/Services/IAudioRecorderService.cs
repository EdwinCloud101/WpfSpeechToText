namespace WpfSpeechToText.Services;

public interface IAudioRecorderService : IDisposable
{
    bool IsRecording { get; }
    void StartRecording();
    byte[] StopRecording();
    event EventHandler<float>? AudioLevelChanged;
}
