using System.Net;
using System.Net.Http.Json;
using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;
using EasyScale.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace EasyScale.IntegrationTests;

[Collection(IntegrationTestGroup.Name)]
public sealed class ProjectEndpointsTests : IAsyncLifetime
{
    private readonly IntegrationTestFixture _fixture;
    private HttpClient _client = null!;

    public ProjectEndpointsTests(IntegrationTestFixture fixture)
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
    public async Task CreateListUpdateAndDeleteProject()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var created = await TestScenario.CreateProjectAsync(_client, workspace.Id, "  Launch  ", "   ");

        created.Id.ShouldNotBe(Guid.Empty);
        created.WorkspaceId.ShouldBe(workspace.Id);
        created.Name.ShouldBe("Launch");
        created.Description.ShouldBeNull();
        created.CreatedAt.ShouldBe(created.UpdatedAt);

        using (var listResponse = await _client.GetAsync($"/api/v1/workspaces/{workspace.Id}/projects"))
        {
            listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var projects = await TestJson.ReadAsync<IReadOnlyList<ProjectResponse>>(listResponse);
            projects.Count.ShouldBe(1);
            projects[0].Id.ShouldBe(created.Id);
        }

        using (var getResponse = await _client.GetAsync($"/api/v1/projects/{created.Id}"))
        {
            getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var project = await TestJson.ReadAsync<ProjectResponse>(getResponse);
            project.Id.ShouldBe(created.Id);
            project.Name.ShouldBe("Launch");
        }

        using (var updateResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/projects/{created.Id}",
                   new UpdateProjectRequest("  Launch v2  ", "  Updated description  "),
                   TestJson.Options))
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var updated = await TestJson.ReadAsync<ProjectResponse>(updateResponse);
            updated.Id.ShouldBe(created.Id);
            updated.WorkspaceId.ShouldBe(workspace.Id);
            updated.Name.ShouldBe("Launch v2");
            updated.Description.ShouldBe("Updated description");
            updated.CreatedAt.ToUnixTimeMilliseconds().ShouldBe(created.CreatedAt.ToUnixTimeMilliseconds());
            updated.UpdatedAt.ShouldBeGreaterThanOrEqualTo(created.UpdatedAt);
        }

        using (var deleteResponse = await _client.DeleteAsync($"/api/v1/projects/{created.Id}"))
        {
            deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var missingResponse = await _client.GetAsync($"/api/v1/projects/{created.Id}");
        missingResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await TestJson.ReadProblemAsync(missingResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task CreateProjectWithDuplicateNameInSameWorkspaceReturnsConflict()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var otherWorkspace = await TestScenario.CreateWorkspaceAsync(_client, "Other workspace");

        var created = await TestScenario.CreateProjectAsync(_client, workspace.Id, "Launch");

        using (var duplicateResponse = await _client.PostAsJsonAsync(
                   $"/api/v1/workspaces/{workspace.Id}/projects",
                   new CreateProjectRequest("  Launch  ", null),
                   TestJson.Options))
        {
            duplicateResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            duplicateResponse.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");

            var problem = await TestJson.ReadProblemAsync(duplicateResponse);
            problem.Status.ShouldBe(StatusCodes.Status409Conflict);
            problem.Title.ShouldBe("Conflict");
            problem.Detail.ShouldNotBeNullOrWhiteSpace();
        }

        var sameNameInOtherWorkspace = await TestScenario.CreateProjectAsync(_client, otherWorkspace.Id, "Launch");
        sameNameInOtherWorkspace.WorkspaceId.ShouldBe(otherWorkspace.Id);

        using var listResponse = await _client.GetAsync($"/api/v1/workspaces/{workspace.Id}/projects");
        var projects = await TestJson.ReadAsync<IReadOnlyList<ProjectResponse>>(listResponse);
        projects.Count.ShouldBe(1);
        projects[0].Id.ShouldBe(created.Id);
    }

    [Fact]
    public async Task UpdateProjectToDuplicateNameReturnsConflictAndKeepingOwnNameIsAllowed()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var first = await TestScenario.CreateProjectAsync(_client, workspace.Id, "Alpha");
        var second = await TestScenario.CreateProjectAsync(_client, workspace.Id, "Beta");

        using (var conflictResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/projects/{second.Id}",
                   new UpdateProjectRequest("  Alpha  ", null),
                   TestJson.Options))
        {
            conflictResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);

            var problem = await TestJson.ReadProblemAsync(conflictResponse);
            problem.Status.ShouldBe(StatusCodes.Status409Conflict);
            problem.Title.ShouldBe("Conflict");
        }

        using (var sameNameResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/projects/{first.Id}",
                   new UpdateProjectRequest("Alpha", "  Updated description  "),
                   TestJson.Options))
        {
            sameNameResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var updated = await TestJson.ReadAsync<ProjectResponse>(sameNameResponse);
            updated.Name.ShouldBe("Alpha");
            updated.Description.ShouldBe("Updated description");
        }

        using var getResponse = await _client.GetAsync($"/api/v1/projects/{second.Id}");
        (await TestJson.ReadAsync<ProjectResponse>(getResponse)).Name.ShouldBe("Beta");
    }

    [Fact]
    public async Task ProjectOperationsUnderMissingWorkspaceOrProjectReturnNotFound()
    {
        var workspaceId = Guid.CreateVersion7();
        var projectId = Guid.CreateVersion7();

        using (var listResponse = await _client.GetAsync($"/api/v1/workspaces/{workspaceId}/projects"))
        {
            listResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(listResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using (var createResponse = await _client.PostAsJsonAsync(
                   $"/api/v1/workspaces/{workspaceId}/projects",
                   new CreateProjectRequest("Launch", null),
                   TestJson.Options))
        {
            createResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(createResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using (var getResponse = await _client.GetAsync($"/api/v1/projects/{projectId}"))
        {
            getResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(getResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using (var updateResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/projects/{projectId}",
                   new UpdateProjectRequest("Launch", null),
                   TestJson.Options))
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(updateResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using var deleteResponse = await _client.DeleteAsync($"/api/v1/projects/{projectId}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await TestJson.ReadProblemAsync(deleteResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task CreateProjectWithInvalidPayloadReturnsValidationProblem()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);

        using var response = await _client.PostAsJsonAsync(
            $"/api/v1/workspaces/{workspace.Id}/projects",
            new CreateProjectRequest("   ", new string('a', 1001)),
            TestJson.Options);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");

        var problem = await TestJson.ReadProblemAsync(response);
        problem.Status.ShouldBe(StatusCodes.Status400BadRequest);
        problem.Errors.ShouldNotBeNull();
        problem.Errors.ShouldContainKey("name");
        problem.Errors.ShouldContainKey("description");
        problem.Errors["name"].ShouldNotBeEmpty();
        problem.Errors["description"].ShouldNotBeEmpty();
    }

    [Fact]
    public async Task DeletingWorkspaceCascadesProjectsAndTasks()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var project = await TestScenario.CreateProjectAsync(_client, workspace.Id);
        var task = await TestScenario.CreateTaskAsync(_client, project.Id);

        using (var deleteResponse = await _client.DeleteAsync($"/api/v1/workspaces/{workspace.Id}"))
        {
            deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var projectResponse = await _client.GetAsync($"/api/v1/projects/{project.Id}"))
        {
            projectResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        using (var taskResponse = await _client.GetAsync($"/api/v1/tasks/{task.Id}"))
        {
            taskResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        using var listResponse = await _client.GetAsync($"/api/v1/workspaces/{workspace.Id}/projects");
        listResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
