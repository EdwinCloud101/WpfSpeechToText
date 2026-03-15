using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;

namespace WpfSpeechToText.Services;

public sealed class WhisperTranscriptionService : ITranscriptionService, IDisposable
{
    private readonly HttpClient _httpClient;
    private const string TranscriptionEndpoint = "https://api.openai.com/v1/audio/transcriptions";
    private const string WhisperModel = "whisper-1";
    private const string ApiKeyEnvironmentVariable = "OPENAI_WHISPER";

    public WhisperTranscriptionService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> TranscribeAsync(byte[] audioData, string fileName, CancellationToken cancellationToken = default)
    {
        var apiKey = Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable)?.Trim();
        if (string.IsNullOrEmpty(apiKey))
            throw new InvalidOperationException(
                $"The environment variable '{ApiKeyEnvironmentVariable}' is not set. " +
                "Please set it to your OpenAI API key.");

        using var content = new MultipartFormDataContent();

        var fileContent = new ByteArrayContent(audioData);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        content.Add(fileContent, "file", fileName);
        content.Add(new StringContent(WhisperModel), "model");

        using var request = new HttpRequestMessage(HttpMethod.Post, TranscriptionEndpoint)
        {
            Content = content
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = TryExtractErrorMessage(responseBody) ?? response.ReasonPhrase ?? "Unknown error";
            throw new HttpRequestException($"Transcription failed ({(int)response.StatusCode}): {errorMessage}");
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var result = JsonSerializer.Deserialize<TranscriptionResponse>(responseBody, options);
        return result?.Text ?? string.Empty;
    }

    private static string? TryExtractErrorMessage(string responseBody)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseBody);
            if (doc.RootElement.TryGetProperty("error", out var errorElement))
            {
                if (errorElement.TryGetProperty("message", out var messageElement))
                    return messageElement.GetString();
                return errorElement.GetString();
            }
        }
        catch (JsonException) { }
        return null;
    }

    public void Dispose() => _httpClient.Dispose();

    private sealed record TranscriptionResponse(string Text);
}
