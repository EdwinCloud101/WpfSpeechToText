using System.Net;
using System.Net.Http;
using WpfSpeechToText.Services;
using Xunit;

namespace WpfSpeechToText.Tests.Services;

public class WhisperTranscriptionServiceTests
{
    [Fact]
    public async Task TranscribeAsync_ThrowsWhenApiKeyNotSet()
    {
        // Ensure env var is not set for this test
        var originalValue = Environment.GetEnvironmentVariable("OPENAI_WHISPER");
        try
        {
            Environment.SetEnvironmentVariable("OPENAI_WHISPER", null);

            var httpClient = new HttpClient();
            var service = new WhisperTranscriptionService(httpClient);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.TranscribeAsync(new byte[] { 1, 2, 3 }, "test.wav"));

            Assert.Contains("OPENAI_WHISPER", ex.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("OPENAI_WHISPER", originalValue);
        }
    }

    [Fact]
    public async Task TranscribeAsync_ThrowsWhenApiKeyIsEmpty()
    {
        var originalValue = Environment.GetEnvironmentVariable("OPENAI_WHISPER");
        try
        {
            Environment.SetEnvironmentVariable("OPENAI_WHISPER", "  ");

            var httpClient = new HttpClient();
            var service = new WhisperTranscriptionService(httpClient);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.TranscribeAsync(new byte[] { 1, 2, 3 }, "test.wav"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("OPENAI_WHISPER", originalValue);
        }
    }

    [Fact]
    public async Task TranscribeAsync_SendsCorrectRequest()
    {
        var originalValue = Environment.GetEnvironmentVariable("OPENAI_WHISPER");
        try
        {
            Environment.SetEnvironmentVariable("OPENAI_WHISPER", "test-api-key");

            var handler = new MockHttpMessageHandler(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"text\": \"Hello world\"}")
                });

            var httpClient = new HttpClient(handler);
            var service = new WhisperTranscriptionService(httpClient);

            var result = await service.TranscribeAsync(new byte[] { 1, 2, 3 }, "test.wav");

            Assert.Equal("Hello world", result);
            Assert.NotNull(handler.LastRequest);
            Assert.Equal("https://api.openai.com/v1/audio/transcriptions", handler.LastRequest!.RequestUri!.ToString());
            Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization!.Scheme);
            Assert.Equal("test-api-key", handler.LastRequest.Headers.Authorization.Parameter);
        }
        finally
        {
            Environment.SetEnvironmentVariable("OPENAI_WHISPER", originalValue);
        }
    }

    [Fact]
    public async Task TranscribeAsync_ThrowsOnApiError()
    {
        var originalValue = Environment.GetEnvironmentVariable("OPENAI_WHISPER");
        try
        {
            Environment.SetEnvironmentVariable("OPENAI_WHISPER", "test-api-key");

            var handler = new MockHttpMessageHandler(
                new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Content = new StringContent("{\"error\": {\"message\": \"Invalid API key\"}}")
                });

            var httpClient = new HttpClient(handler);
            var service = new WhisperTranscriptionService(httpClient);

            var ex = await Assert.ThrowsAsync<HttpRequestException>(
                () => service.TranscribeAsync(new byte[] { 1, 2, 3 }, "test.wav"));

            Assert.Contains("Invalid API key", ex.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("OPENAI_WHISPER", originalValue);
        }
    }

    private class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage _response;
        public HttpRequestMessage? LastRequest { get; private set; }

        public MockHttpMessageHandler(HttpResponseMessage response)
        {
            _response = response;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(_response);
        }
    }
}
