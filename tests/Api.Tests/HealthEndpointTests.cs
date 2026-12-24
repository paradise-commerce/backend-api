using System.Net;
using System.Text.Json;
using Xunit;

namespace Api.Tests;

public sealed class HealthEndpointTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetHealth_ReturnsOkWithOkStatus()
    {
        var response = await _client.GetAsync("/api/health");
        var raw = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected 200 OK but got {(int)response.StatusCode}: {raw}");

        var body = JsonSerializer.Deserialize<Dictionary<string, object>>(raw);
        Assert.NotNull(body);
        Assert.Equal("ok", body["status"]?.ToString());
    }
}
