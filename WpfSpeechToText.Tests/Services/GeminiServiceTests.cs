using System.Net;
using System.Net.Http;
using WpfSpeechToText.Services;
using Xunit;

namespace WpfSpeechToText.Tests.Services;

public class GeminiServiceTests
{
    [Fact]
    public async Task ProcessCommandAsync_ThrowsWhenApiKeyNotSet()
    {
        var originalValue = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);

            var httpClient = new HttpClient();
            var service = new GeminiService(httpClient);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ProcessCommandAsync("add a car", new List<Models.Car>()));

            Assert.Contains("GEMINI_API_KEY", ex.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", originalValue);
        }
    }

    [Fact]
    public async Task ProcessCommandAsync_ThrowsWhenApiKeyIsEmpty()
    {
        var originalValue = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", "  ");

            var httpClient = new HttpClient();
            var service = new GeminiService(httpClient);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ProcessCommandAsync("add a car", new List<Models.Car>()));
        }
        finally
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", originalValue);
        }
    }

    [Fact]
    public async Task ProcessCommandAsync_SendsCorrectRequest()
    {
        var originalValue = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", "test-gemini-key");

            var geminiJsonResponse = """
            {
                "candidates": [{
                    "content": {
                        "parts": [{
                            "text": "{\"action\":\"add\",\"message\":\"Added!\",\"car\":{\"vin\":\"VIN-TEST1234\",\"make\":\"Honda\",\"model\":\"Civic\",\"year\":2024,\"color\":\"Blue\",\"price\":25000,\"mileage\":0}}"
                        }]
                    }
                }]
            }
            """;

            var handler = new MockHttpMessageHandler(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(geminiJsonResponse)
                });

            var httpClient = new HttpClient(handler);
            var service = new GeminiService(httpClient);

            var result = await service.ProcessCommandAsync("add a blue Honda Civic", new List<Models.Car>());

            Assert.Equal("add", result.Action);
            Assert.Equal("Added!", result.Message);
            Assert.NotNull(result.Car);
            Assert.Equal("Honda", result.Car!.Make);
            Assert.NotNull(handler.LastRequest);
            Assert.Contains("generativelanguage.googleapis.com", handler.LastRequest!.RequestUri!.ToString());
            Assert.Contains("key=test-gemini-key", handler.LastRequest.RequestUri.ToString());
        }
        finally
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", originalValue);
        }
    }

    [Fact]
    public async Task ProcessCommandAsync_ThrowsOnApiError()
    {
        var originalValue = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", "test-gemini-key");

            var handler = new MockHttpMessageHandler(
                new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Content = new StringContent("{\"error\": {\"message\": \"Invalid API key\"}}")
                });

            var httpClient = new HttpClient(handler);
            var service = new GeminiService(httpClient);

            var ex = await Assert.ThrowsAsync<HttpRequestException>(
                () => service.ProcessCommandAsync("add a car", new List<Models.Car>()));

            Assert.Contains("Invalid API key", ex.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", originalValue);
        }
    }

    [Fact]
    public void ParseGeminiResponse_HandlesMarkdownCodeFences()
    {
        var responseBody = """
        {
            "candidates": [{
                "content": {
                    "parts": [{
                        "text": "```json\n{\"action\":\"query\",\"message\":\"You have 5 cars.\"}\n```"
                    }]
                }
            }]
        }
        """;

        var result = GeminiService.ParseGeminiResponse(responseBody);

        Assert.Equal("query", result.Action);
        Assert.Equal("You have 5 cars.", result.Message);
    }

    [Fact]
    public void ParseGeminiResponse_HandlesPlainJson()
    {
        var responseBody = """
        {
            "candidates": [{
                "content": {
                    "parts": [{
                        "text": "{\"action\":\"remove\",\"message\":\"Removed.\",\"vin\":\"VIN-ABC\"}"
                    }]
                }
            }]
        }
        """;

        var result = GeminiService.ParseGeminiResponse(responseBody);

        Assert.Equal("remove", result.Action);
        Assert.Equal("VIN-ABC", result.Vin);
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
