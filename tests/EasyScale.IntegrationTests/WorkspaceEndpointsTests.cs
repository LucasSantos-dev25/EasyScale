using System.Net;
using System.Net.Http.Json;
using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;
using EasyScale.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace EasyScale.IntegrationTests;

[Collection(IntegrationTestGroup.Name)]
public sealed class WorkspaceEndpointsTests : IAsyncLifetime
{
    private readonly IntegrationTestFixture _fixture;
    private HttpClient _client = null!;

    public WorkspaceEndpointsTests(IntegrationTestFixture fixture)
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
    public async Task CreateListUpdateAndDeleteWorkspace()
    {
        var created = await TestScenario.CreateWorkspaceAsync(_client, "  Platform  ", "   ");

        created.Id.ShouldNotBe(Guid.Empty);
        created.Name.ShouldBe("Platform");
        created.Description.ShouldBeNull();
        created.CreatedAt.ShouldBe(created.UpdatedAt);

        using (var listResponse = await _client.GetAsync("/api/v1/workspaces"))
        {
            listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var workspaces = await TestJson.ReadAsync<IReadOnlyList<WorkspaceResponse>>(listResponse);
            workspaces.ShouldContain(workspace => workspace.Id == created.Id && workspace.Name == "Platform");
        }

        using (var updateResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/workspaces/{created.Id}",
                   new UpdateWorkspaceRequest("  Platform Core  ", "  Updated description  "),
                   TestJson.Options))
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var updated = await TestJson.ReadAsync<WorkspaceResponse>(updateResponse);
            updated.Id.ShouldBe(created.Id);
            updated.Name.ShouldBe("Platform Core");
            updated.Description.ShouldBe("Updated description");
            updated.CreatedAt.ToUnixTimeMilliseconds().ShouldBe(created.CreatedAt.ToUnixTimeMilliseconds());
            updated.UpdatedAt.ShouldBeGreaterThanOrEqualTo(created.UpdatedAt);
        }

        using (var deleteResponse = await _client.DeleteAsync($"/api/v1/workspaces/{created.Id}"))
        {
            deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var getResponse = await _client.GetAsync($"/api/v1/workspaces/{created.Id}");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        getResponse.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");

        var problem = await TestJson.ReadProblemAsync(getResponse);
        problem.Type.ShouldBe("https://tools.ietf.org/html/rfc9110#section-15.5.5");
        problem.Status.ShouldBe(StatusCodes.Status404NotFound);
        problem.Title.ShouldBe("Resource not found");
        problem.Detail.ShouldNotBeNullOrWhiteSpace();
        problem.Instance.ShouldBe($"/api/v1/workspaces/{created.Id}");
        problem.TraceId.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task CreateAndUpdateWorkspaceWithInvalidPayloadReturnValidationProblems()
    {
        var created = await TestScenario.CreateWorkspaceAsync(_client, "Platform");

        using (var createResponse = await _client.PostAsJsonAsync(
                   "/api/v1/workspaces",
                   new CreateWorkspaceRequest("   ", new string('a', 1001)),
                   TestJson.Options))
        {
            createResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            createResponse.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");

            var problem = await TestJson.ReadProblemAsync(createResponse);
            problem.Status.ShouldBe(StatusCodes.Status400BadRequest);
            problem.TraceId.ShouldNotBeNullOrWhiteSpace();
            problem.Errors.ShouldNotBeNull();
            problem.Errors.ShouldContainKey("name");
            problem.Errors.ShouldContainKey("description");
            problem.Errors["name"].ShouldNotBeEmpty();
            problem.Errors["description"].ShouldNotBeEmpty();
        }

        using (var updateResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/workspaces/{created.Id}",
                   new UpdateWorkspaceRequest(new string('b', 121), null),
                   TestJson.Options))
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            var problem = await TestJson.ReadProblemAsync(updateResponse);
            problem.Status.ShouldBe(StatusCodes.Status400BadRequest);
            problem.Errors.ShouldNotBeNull();
            problem.Errors.ShouldContainKey("name");
        }

        using var getResponse = await _client.GetAsync($"/api/v1/workspaces/{created.Id}");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var unchanged = await TestJson.ReadAsync<WorkspaceResponse>(getResponse);
        unchanged.Name.ShouldBe("Platform");
    }

    [Fact]
    public async Task MissingWorkspaceOperationsReturnNotFound()
    {
        var id = Guid.CreateVersion7();

        using (var getResponse = await _client.GetAsync($"/api/v1/workspaces/{id}"))
        {
            getResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(getResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using (var updateResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/workspaces/{id}",
                   new UpdateWorkspaceRequest("Platform", null),
                   TestJson.Options))
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(updateResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using var deleteResponse = await _client.DeleteAsync($"/api/v1/workspaces/{id}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await TestJson.ReadProblemAsync(deleteResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
    }
}
