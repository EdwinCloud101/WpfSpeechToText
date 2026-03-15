using WpfSpeechToText.Models;

namespace WpfSpeechToText.Services;

public interface IGeminiService
{
    Task<GeminiResponse> ProcessCommandAsync(string userSpeech, IReadOnlyList<Car> inventory, CancellationToken ct = default);
}
