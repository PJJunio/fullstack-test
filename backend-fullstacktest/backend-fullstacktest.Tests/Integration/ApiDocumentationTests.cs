using System.Net;
using System.Text.Json.Nodes;

namespace backend_fullstacktest.Tests.Integration;

/// <summary>
/// Garante que a documentação da API (OpenAPI + Scalar) está publicada e descreve as respostas de erro.
/// </summary>
public sealed class ApiDocumentationTests : IDisposable
{
    private readonly InvestmentApiFactory _factory = new();
    private readonly HttpClient _client;

    public ApiDocumentationTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task OpenApi_document_lists_all_investment_routes()
    {
        var paths = (await GetOpenApiAsync())["paths"]!.AsObject();

        Assert.True(paths.ContainsKey("/investments"));
        Assert.True(paths.ContainsKey("/investments/{id}"));
        Assert.True(paths.ContainsKey("/investments/{id}/withdrawal"));
    }

    [Theory]
    [InlineData("/investments", "post", new[] { "201", "400" })]
    [InlineData("/investments", "get", new[] { "200", "400" })]
    [InlineData("/investments/{id}", "get", new[] { "200", "404" })]
    [InlineData("/investments/{id}/withdrawal", "post", new[] { "200", "400", "404", "409" })]
    public async Task OpenApi_document_describes_success_and_error_responses(
        string path, string method, string[] expectedStatuses)
    {
        var operation = (await GetOpenApiAsync())["paths"]![path]![method]!;

        Assert.False(string.IsNullOrWhiteSpace((string?)operation["summary"]));
        var responses = operation["responses"]!.AsObject();
        Assert.All(expectedStatuses, status => Assert.True(responses.ContainsKey(status), $"Falta a resposta {status}"));
    }

    [Fact]
    public async Task OpenApi_document_includes_schema_descriptions_from_xml_comments()
    {
        var schemas = (await GetOpenApiAsync())["components"]!["schemas"]!;

        Assert.False(string.IsNullOrWhiteSpace((string?)schemas["InvestmentResponse"]!["description"]));
    }

    [Fact]
    public async Task Scalar_reference_page_is_available()
    {
        var response = await _client.GetAsync("/scalar/v1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    private async Task<JsonNode> GetOpenApiAsync()
    {
        var response = await _client.GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
    }
}
