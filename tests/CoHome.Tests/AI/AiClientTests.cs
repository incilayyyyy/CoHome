using System.Net;
using System.Text.Json;
using CoHome.AI.Clients;
using CoHome.AI.Core;
using CoHome.Tests.TestInfrastructure;

namespace CoHome.Tests.AI;

public class AiClientTests
{
    private static AiOptions Options(string provider = "Gemini") =>
        new() { Provider = provider, ApiKey = "test-anahtari", TimeoutSeconds = 5, MaxRetries = 2 };

    private const string GeminiOk = """
        { "candidates": [ { "content": { "parts": [ { "text": "{\"ok\": true}" } ] } } ] }
        """;

    [Fact]
    public async Task Gemini_BuildsRequestWithImageAndJsonMode_AndKeyInHeader()
    {
        var handler = new FakeHttpHandler().Respond(HttpStatusCode.OK, GeminiOk);
        var client = new GeminiClient(new HttpClient(handler), Options());

        var response = await client.SendAsync(new AiRequest
        {
            SystemPrompt = "talimat",
            UserPrompt = "fişi oku",
            ImageBytes = [1, 2, 3],
            ExpectJson = true
        });

        Assert.Equal("{\"ok\": true}", response.Text);
        var request = handler.Requests.Single();
        Assert.EndsWith("/models/gemini-2.5-flash:generateContent", request.RequestUri!.AbsolutePath);
        Assert.DoesNotContain("test-anahtari", request.RequestUri.ToString());
        Assert.Equal("test-anahtari", request.Headers.GetValues("x-goog-api-key").Single());

        using var body = JsonDocument.Parse(handler.RequestBodies.Single());
        var parts = body.RootElement.GetProperty("contents")[0].GetProperty("parts");
        Assert.Equal("AQID", parts[1].GetProperty("inline_data").GetProperty("data").GetString());
        Assert.Equal("application/json", body.RootElement.GetProperty("generationConfig").GetProperty("responseMimeType").GetString());
        Assert.Equal("talimat", body.RootElement.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
    }

    [Fact]
    public async Task OpenAi_BuildsChatRequest_AndParsesContent()
    {
        var handler = new FakeHttpHandler().Respond(HttpStatusCode.OK,
            """{ "choices": [ { "message": { "content": "{\"ok\": 1}" } } ] }""");
        var client = new OpenAiClient(new HttpClient(handler), Options("OpenAI"));

        var response = await client.SendAsync(new AiRequest { SystemPrompt = "s", UserPrompt = "u", ImageBytes = [9] });

        Assert.Equal("{\"ok\": 1}", response.Text);
        Assert.Equal("Bearer", handler.Requests.Single().Headers.Authorization!.Scheme);
        using var body = JsonDocument.Parse(handler.RequestBodies.Single());
        Assert.Equal("json_object", body.RootElement.GetProperty("response_format").GetProperty("type").GetString());
        Assert.StartsWith("data:image/jpeg;base64,", body.RootElement.GetProperty("messages")[1].GetProperty("content")[1]
            .GetProperty("image_url").GetProperty("url").GetString());
    }

    [Fact]
    public async Task TransientError_IsRetried()
    {
        var handler = new FakeHttpHandler()
            .Respond(HttpStatusCode.ServiceUnavailable, "{}")
            .Respond(HttpStatusCode.OK, GeminiOk);
        var client = new GeminiClient(new HttpClient(handler), Options());

        var response = await client.SendAsync(new AiRequest { UserPrompt = "x" });

        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("ok", response.Text);
    }

    [Fact]
    public async Task InvalidKey_IsNotRetried_AndGivesTurkishMessage()
    {
        var handler = new FakeHttpHandler().Respond(HttpStatusCode.Unauthorized, "{}");
        var client = new GeminiClient(new HttpClient(handler), Options());

        var ex = await Assert.ThrowsAsync<AiServiceException>(() => client.SendAsync(new AiRequest { UserPrompt = "x" }));

        Assert.Single(handler.Requests);
        Assert.Contains("API anahtarı", ex.Message);
    }

    [Fact]
    public void Factory_WithoutKey_UsesDemoMode()
    {
        var previous = Environment.GetEnvironmentVariable(AiClientFactory.ApiKeyEnvironmentVariable);
        Environment.SetEnvironmentVariable(AiClientFactory.ApiKeyEnvironmentVariable, null);
        try
        {
            var client = AiClientFactory.Create(new AiOptions { Provider = "Gemini" }, new HttpClient());
            Assert.IsType<FakeAiClient>(client);
        }
        finally
        {
            Environment.SetEnvironmentVariable(AiClientFactory.ApiKeyEnvironmentVariable, previous);
        }
    }

    [Theory]
    [InlineData("OpenAI", typeof(OpenAiClient))]
    [InlineData("gemini", typeof(GeminiClient))]
    [InlineData("Fake", typeof(FakeAiClient))]
    public void Factory_PicksProvider(string provider, Type expected)
    {
        Assert.IsType(expected, AiClientFactory.Create(Options(provider), new HttpClient()));
    }

    [Fact]
    public void AiJson_ExtractsObjectFromMarkdownFence()
    {
        var value = AiJson.Deserialize<Dictionary<string, int>>("İşte sonuç:\n```json\n{ \"a\": 1 }\n```");

        Assert.Equal(1, value["a"]);
    }

    [Fact]
    public void AiJson_NoJson_Throws()
    {
        Assert.Throws<AiServiceException>(() => AiJson.Deserialize<Dictionary<string, int>>("Üzgünüm, okuyamadım."));
    }

    [Fact]
    public async Task SendForJson_RetriesOnceWhenFirstAnswerIsNotJson()
    {
        var handler = new FakeHttpHandler()
            .Respond(HttpStatusCode.OK, """{ "candidates": [ { "content": { "parts": [ { "text": "Tabii, işte:" } ] } } ] }""")
            .Respond(HttpStatusCode.OK, """{ "candidates": [ { "content": { "parts": [ { "text": "{\"a\": 5}" } ] } } ] }""");
        var client = new GeminiClient(new HttpClient(handler), Options());

        var (result, _) = await client.SendForJsonAsync<Dictionary<string, int>>(new AiRequest { UserPrompt = "x" });

        Assert.Equal(5, result["a"]);
        Assert.Contains("JSON nesnesi", handler.RequestBodies[1]);
    }
}
