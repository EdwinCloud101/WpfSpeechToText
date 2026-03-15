namespace WpfSpeechToText.Services;

public interface ITranscriptionService
{
    Task<string> TranscribeAsync(byte[] audioData, string fileName, CancellationToken cancellationToken = default);
}
