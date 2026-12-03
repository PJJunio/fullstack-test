using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace backend_fullstacktest.Tests.Integration;

/// <summary>
/// Testa a API via HTTP, conferindo status, cabeçalhos e o JSON retornado (o contrato que o frontend vai consumir).
/// </summary>
public sealed class InvestmentEndpointsTests : IDisposable
{
    private readonly InvestmentApiFactory _factory = new();
    private readonly HttpClient _client;

    public InvestmentEndpointsTests() => _client = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Post_creates_the_investment_and_returns_201_with_location()
    {
        var response = await _client.PostAsJsonAsync("/investments",
            new { owner = "Ana", creationDate = "2025-06-15", amount = 1000.00m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal($"/investments/{body["id"]}", response.Headers.Location?.ToString());
        Assert.Equal("Ana", (string?)body["owner"]);
        Assert.Equal("2025-06-15", (string?)body["creationDate"]);
        Assert.Equal(1000.00m, (decimal?)body["initialAmount"]);
        Assert.Equal(64.22m, (decimal?)body["gains"]);
        Assert.Equal(1064.22m, (decimal?)body["expectedBalance"]);
        Assert.Equal("active", (string?)body["status"]);
        Assert.Null(body["withdrawal"]);
    }

    [Theory]
    [InlineData("""{ "owner": "Ana", "creationDate": "2025-06-15", "amount": -1 }""")]
    [InlineData("""{ "owner": "Ana", "creationDate": "2025-06-15", "amount": 0 }""")]
    [InlineData("""{ "owner": "Ana", "creationDate": "2025-06-15", "amount": 100.999 }""")]
    [InlineData("""{ "owner": "Ana", "creationDate": "2026-06-16", "amount": 1000 }""")]
    [InlineData("""{ "owner": "", "creationDate": "2025-06-15", "amount": 1000 }""")]
    public async Task Post_returns_400_problem_details_for_invalid_investment(string json)
    {
        var response = await _client.PostAsync("/investments", JsonContent(json));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("""{ "owner": "Ana", "amount": 1000 }""")]
    [InlineData("""{ "owner": "Ana", "creationDate": "2025-06-15" }""")]
    [InlineData("""{ "creationDate": "2025-06-15", "amount": 1000 }""")]
    [InlineData("""{ "owner": "Ana", "creationDate": "15/06/2025", "amount": 1000 }""")]
    [InlineData("not json")]
    public async Task Post_returns_400_for_missing_or_malformed_fields(string json)
    {
        var response = await _client.PostAsync("/investments", JsonContent(json));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Get_returns_the_investment()
    {
        var id = await CreateAsync("Ana", "2025-06-15", 1000m);

        var response = await _client.GetAsync($"/investments/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(id, (string?)body["id"]);
        Assert.Equal(1064.22m, (decimal?)body["expectedBalance"]);
    }

    [Fact]
    public async Task Get_returns_404_when_not_found()
    {
        var response = await _client.GetAsync($"/investments/{Guid.NewGuid()}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Withdrawal_returns_the_taxed_amount()
    {
        var id = await CreateAsync("Ana", "2025-06-15", 1000m);

        var response = await _client.PostAsJsonAsync($"/investments/{id}/withdrawal",
            new { withdrawalDate = "2026-06-14" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("withdrawn", (string?)body["status"]);
        var withdrawal = body["withdrawal"]!;
        Assert.Equal("2026-06-14", (string?)withdrawal["withdrawalDate"]);
        Assert.Equal(1058.71m, (decimal?)withdrawal["grossAmount"]);
        Assert.Equal(0.225m, (decimal?)withdrawal["taxRate"]);
        Assert.Equal(13.21m, (decimal?)withdrawal["tax"]);
        Assert.Equal(1045.50m, (decimal?)withdrawal["netAmount"]);
    }

    [Fact]
    public async Task Withdrawal_returns_409_when_already_withdrawn()
    {
        var id = await CreateAsync("Ana", "2025-06-15", 1000m);
        await _client.PostAsJsonAsync($"/investments/{id}/withdrawal", new { withdrawalDate = "2026-01-01" });

        var response = await _client.PostAsJsonAsync($"/investments/{id}/withdrawal",
            new { withdrawalDate = "2026-02-01" });

        await AssertProblemAsync(response, HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("2025-06-14")] // antes da criação
    [InlineData("2026-06-16")] // no futuro
    public async Task Withdrawal_returns_400_for_invalid_date(string withdrawalDate)
    {
        var id = await CreateAsync("Ana", "2025-06-15", 1000m);

        var response = await _client.PostAsJsonAsync($"/investments/{id}/withdrawal", new { withdrawalDate });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Withdrawal_returns_404_when_not_found()
    {
        var response = await _client.PostAsJsonAsync($"/investments/{Guid.NewGuid()}/withdrawal",
            new { withdrawalDate = "2026-06-01" });

        await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_returns_a_page_filtered_by_owner()
    {
        await CreateAsync("Ana", "2026-01-01", 1000m);
        await CreateAsync("Bruno", "2026-02-01", 1000m);
        await CreateAsync("Ana", "2026-03-01", 1000m);
        await CreateAsync("Ana", "2026-04-01", 1000m);

        var response = await _client.GetAsync("/investments?owner=ana&page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(1, (int?)body["page"]);
        Assert.Equal(2, (int?)body["pageSize"]);
        Assert.Equal(3, (int?)body["totalCount"]);
        Assert.Equal(2, (int?)body["totalPages"]);
        // Soma dos 3 investimentos da Ana (todas as páginas): 5, 3 e 2 meses -> 1026,27 + 1015,68 + 1010,43
        Assert.Equal(3052.38m, (decimal?)body["totalBalance"]);
        var items = body["items"]!.AsArray();
        Assert.Equal(["2026-04-01", "2026-03-01"], items.Select(i => (string?)i!["creationDate"]));
    }

    [Fact]
    public async Task List_filters_by_creation_date_range()
    {
        await CreateAsync("Ana", "2026-01-01", 1000m);
        await CreateAsync("Ana", "2026-02-01", 1000m);
        await CreateAsync("Ana", "2026-03-01", 1000m);

        var response = await _client.GetAsync("/investments?from=2026-01-15&to=2026-03-01");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = (await ReadJsonAsync(response))["items"]!.AsArray();
        Assert.Equal(["2026-03-01", "2026-02-01"], items.Select(i => (string?)i!["creationDate"]));
    }

    [Theory]
    [InlineData("/investments?from=2026-03-01&to=2026-02-01")] // from depois de to
    [InlineData("/investments?from=01/03/2026")]               // formato inválido
    public async Task List_returns_400_for_invalid_date_range(string url)
    {
        var response = await _client.GetAsync(url);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task List_uses_default_pagination()
    {
        await CreateAsync("Ana", "2026-01-01", 1000m);

        var response = await _client.GetAsync("/investments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(1, (int?)body["page"]);
        Assert.Equal(10, (int?)body["pageSize"]);
        Assert.Equal(1, (int?)body["totalCount"]);
    }

    [Theory]
    [InlineData("/investments?page=0")]
    [InlineData("/investments?pageSize=101")]
    [InlineData("/investments?page=abc")]
    public async Task List_returns_400_for_invalid_pagination(string url)
    {
        var response = await _client.GetAsync(url);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    private async Task<string> CreateAsync(string owner, string creationDate, decimal amount)
    {
        var response = await _client.PostAsJsonAsync("/investments", new { owner, creationDate, amount });
        response.EnsureSuccessStatusCode();
        var body = await ReadJsonAsync(response);
        return (string)body["id"]!;
    }

    private static StringContent JsonContent(string json) =>
        new(json, System.Text.Encoding.UTF8, "application/json");

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())!;

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await ReadJsonAsync(response);
        Assert.Equal((int)expectedStatus, (int?)body["status"]);
        Assert.False(string.IsNullOrWhiteSpace((string?)body["detail"]));
    }
}
