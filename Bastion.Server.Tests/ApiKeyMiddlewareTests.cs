using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bastion.Server.Tests;

public class ApiKeyMiddlewareTests : IClassFixture<BastionTestFactory>
{
    private readonly BastionTestFactory _factory;

    public ApiKeyMiddlewareTests(BastionTestFactory factory) => _factory = factory;

    [Fact]
    public async Task RequestWithoutApiKey_IsRejected()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/any-route");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RequestWithWrongApiKey_IsRejected()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "totally-wrong");
        var response = await client.GetAsync("/any-route");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task HealthEndpoint_DoesNotRequireApiKey()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("healthy", body.GetProperty("status").GetString());
    }
}
