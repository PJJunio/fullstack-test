using System.Net;

namespace backend_fullstacktest.Tests.Integration;

/// <summary>
/// O frontend roda em outra origem (http://localhost:4200): o navegador só permite as chamadas se a API liberar CORS.
/// </summary>
public sealed class CorsTests : IDisposable
{
    private const string FrontendOrigin = "http://localhost:4200";

    private readonly InvestmentApiFactory _factory = new();
    private readonly HttpClient _client;

    public CorsTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Allows_requests_from_the_frontend_origin()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/investments");
        request.Headers.Add("Origin", FrontendOrigin);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(FrontendOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Answers_preflight_for_json_posts_from_the_frontend_origin()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/investments");
        request.Headers.Add("Origin", FrontendOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(FrontendOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains("POST", string.Join(",", response.Headers.GetValues("Access-Control-Allow-Methods")));
        Assert.Contains("content-type",
            string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers")),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Exposes_the_location_header_to_the_frontend()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/investments")
        {
            Content = System.Net.Http.Json.JsonContent.Create(
                new { owner = "Ana", creationDate = "2026-01-15", amount = 100m }),
        };
        request.Headers.Add("Origin", FrontendOrigin);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("Location",
            string.Join(",", response.Headers.GetValues("Access-Control-Expose-Headers")),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Does_not_allow_unknown_origins()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/investments");
        request.Headers.Add("Origin", "http://evil.example");

        var response = await _client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
