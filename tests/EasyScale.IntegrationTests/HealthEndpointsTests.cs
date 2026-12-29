using System.Net;
using System.Text.Json;
using EasyScale.IntegrationTests.Fixtures;
using Shouldly;

namespace EasyScale.IntegrationTests;

[Collection(IntegrationTestGroup.Name)]
public sealed class HealthEndpointsTests : IAsyncLifetime
{
    private readonly IntegrationTestFixture _fixture;
    private HttpClient _client = null!;

    public HealthEndpointsTests(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        _client = _fixture.CreateClient();
        return _fixture.ResetDatabaseAsync();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task LiveHealthEndpointReturnsHealthy()
    {
        using var response = await _client.GetAsync("/health/live");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Healthy");
    }

    [Fact]
    public async Task ReadyHealthEndpointReturnsHealthyWhenPostgresIsReachable()
    {
        using var response = await _client.GetAsync("/health/ready");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Healthy");
    }

    [Fact]
    public async Task OpenApiDocumentIsAvailableInDevelopment()
    {
        using var response = await _client.GetAsync("/openapi/v1.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);

        document.RootElement
            .GetProperty("info")
            .GetProperty("title")
            .GetString()
            .ShouldBe("EasyScale API");
        document.RootElement.GetProperty("paths").TryGetProperty("/api/v1/workspaces", out _).ShouldBeTrue();
        document.RootElement.GetProperty("paths").TryGetProperty("/api/v1/tasks/{id}", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ScalarUiIsAvailableInDevelopment()
    {
        using var response = await _client.GetAsync("/scalar/v1");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
    }
}
