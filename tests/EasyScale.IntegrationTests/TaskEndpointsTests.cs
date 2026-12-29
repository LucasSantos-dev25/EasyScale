using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;
using EasyScale.Api.Models.Enums;
using EasyScale.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace EasyScale.IntegrationTests;

[Collection(IntegrationTestGroup.Name)]
public sealed class TaskEndpointsTests : IAsyncLifetime
{
    private readonly IntegrationTestFixture _fixture;
    private HttpClient _client = null!;

    public TaskEndpointsTests(IntegrationTestFixture fixture)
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
    public async Task CreateTaskAppliesDefaultsAndSerializesEnumsAsCamelCase()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var project = await TestScenario.CreateProjectAsync(_client, workspace.Id);

        using var response = await _client.PostAsync(
            $"/api/v1/projects/{project.Id}/tasks",
            new StringContent(
                """{"title":"  Fix login  ","description":"   "}""",
                Encoding.UTF8,
                "application/json"));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var raw = await response.Content.ReadAsStringAsync();
        using (var document = JsonDocument.Parse(raw))
        {
            var root = document.RootElement;
            root.GetProperty("title").GetString().ShouldBe("Fix login");
            root.GetProperty("description").ValueKind.ShouldBe(JsonValueKind.Null);
            root.GetProperty("status").GetString().ShouldBe("todo");
            root.GetProperty("priority").GetString().ShouldBe("medium");
        }

        var created = JsonSerializer.Deserialize<TaskItemResponse>(raw, TestJson.Options)
            ?? throw new InvalidOperationException("The response body could not be deserialized.");

        created.Id.ShouldNotBe(Guid.Empty);
        created.WorkspaceId.ShouldBe(workspace.Id);
        created.ProjectId.ShouldBe(project.Id);
        created.Status.ShouldBe(TaskItemStatus.Todo);
        created.Priority.ShouldBe(TaskPriority.Medium);
        created.AssigneeId.ShouldBeNull();
        created.DueDate.ShouldBeNull();
        created.CreatedAt.ShouldBe(created.UpdatedAt);

        using (var getResponse = await _client.GetAsync($"/api/v1/tasks/{created.Id}"))
        {
            getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var task = await TestJson.ReadAsync<TaskItemResponse>(getResponse);
            task.Id.ShouldBe(created.Id);
            task.Title.ShouldBe("Fix login");
            task.Status.ShouldBe(TaskItemStatus.Todo);
        }

        using (var listResponse = await _client.GetAsync($"/api/v1/projects/{project.Id}/tasks"))
        {
            listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var tasks = await TestJson.ReadAsync<IReadOnlyList<TaskItemResponse>>(listResponse);
            tasks.Count.ShouldBe(1);
            tasks[0].Id.ShouldBe(created.Id);
        }
    }

    [Fact]
    public async Task CreateTaskPersistsOptionalFieldsAndTrimsText()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var project = await TestScenario.CreateProjectAsync(_client, workspace.Id);
        var dueDate = new DateTimeOffset(2027, 3, 1, 9, 30, 0, TimeSpan.Zero);

        var created = await TestScenario.CreateTaskAsync(
            _client,
            project.Id,
            "  Plan sprint  ",
            "   ",
            TaskPriority.High,
            assigneeId: null,
            dueDate);

        created.Title.ShouldBe("Plan sprint");
        created.Description.ShouldBeNull();
        created.Priority.ShouldBe(TaskPriority.High);
        created.Status.ShouldBe(TaskItemStatus.Todo);
        created.DueDate.ShouldBe(dueDate);

        using var getResponse = await _client.GetAsync($"/api/v1/tasks/{created.Id}");
        var task = await TestJson.ReadAsync<TaskItemResponse>(getResponse);
        task.Title.ShouldBe("Plan sprint");
        task.Priority.ShouldBe(TaskPriority.High);
        task.DueDate.ShouldBe(dueDate);
    }

    [Fact]
    public async Task UpdateAndDeleteTask()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var project = await TestScenario.CreateProjectAsync(_client, workspace.Id);
        var user = await _fixture.SeedUserAsync();
        var task = await TestScenario.CreateTaskAsync(_client, project.Id);
        var dueDate = new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero);

        using (var updateResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/tasks/{task.Id}",
                   new UpdateTaskItemRequest(
                       "  Ship release  ",
                       "  Release notes  ",
                       TaskItemStatus.InProgress,
                       TaskPriority.Critical,
                       user.Id,
                       dueDate),
                   TestJson.Options))
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var raw = await updateResponse.Content.ReadAsStringAsync();
            using (var document = JsonDocument.Parse(raw))
            {
                var root = document.RootElement;
                root.GetProperty("status").GetString().ShouldBe("inProgress");
                root.GetProperty("priority").GetString().ShouldBe("critical");
            }

            var updated = JsonSerializer.Deserialize<TaskItemResponse>(raw, TestJson.Options)
                ?? throw new InvalidOperationException("The response body could not be deserialized.");

            updated.Id.ShouldBe(task.Id);
            updated.WorkspaceId.ShouldBe(workspace.Id);
            updated.ProjectId.ShouldBe(project.Id);
            updated.Title.ShouldBe("Ship release");
            updated.Description.ShouldBe("Release notes");
            updated.Status.ShouldBe(TaskItemStatus.InProgress);
            updated.Priority.ShouldBe(TaskPriority.Critical);
            updated.AssigneeId.ShouldBe(user.Id);
            updated.DueDate.ShouldBe(dueDate);
            updated.CreatedAt.ToUnixTimeMilliseconds().ShouldBe(task.CreatedAt.ToUnixTimeMilliseconds());
            updated.UpdatedAt.ShouldBeGreaterThanOrEqualTo(task.UpdatedAt);
        }

        using (var getResponse = await _client.GetAsync($"/api/v1/tasks/{task.Id}"))
        {
            var persisted = await TestJson.ReadAsync<TaskItemResponse>(getResponse);
            persisted.Title.ShouldBe("Ship release");
            persisted.Description.ShouldBe("Release notes");
            persisted.Status.ShouldBe(TaskItemStatus.InProgress);
            persisted.Priority.ShouldBe(TaskPriority.Critical);
            persisted.AssigneeId.ShouldBe(user.Id);
            persisted.DueDate.ShouldBe(dueDate);
        }

        using (var deleteResponse = await _client.DeleteAsync($"/api/v1/tasks/{task.Id}"))
        {
            deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var missingResponse = await _client.GetAsync($"/api/v1/tasks/{task.Id}"))
        {
            missingResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        using var deleteMissingResponse = await _client.DeleteAsync($"/api/v1/tasks/{task.Id}");
        deleteMissingResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateTaskWithUnknownAssigneeReturnsNotFound()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var project = await TestScenario.CreateProjectAsync(_client, workspace.Id);
        var unknownAssigneeId = Guid.CreateVersion7();

        using var response = await _client.PostAsJsonAsync(
            $"/api/v1/projects/{project.Id}/tasks",
            new CreateTaskItemRequest("Task", AssigneeId: unknownAssigneeId),
            TestJson.Options);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var problem = await TestJson.ReadProblemAsync(response);
        problem.Status.ShouldBe(StatusCodes.Status404NotFound);
        problem.Detail.ShouldNotBeNull();
        problem.Detail.ShouldContain("Assignee");

        using var listResponse = await _client.GetAsync($"/api/v1/projects/{project.Id}/tasks");
        var tasks = await TestJson.ReadAsync<IReadOnlyList<TaskItemResponse>>(listResponse);
        tasks.ShouldBeEmpty();
    }

    [Fact]
    public async Task UpdateTaskWithUnknownAssigneeReturnsNotFoundAndKeepsOriginalValues()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var project = await TestScenario.CreateProjectAsync(_client, workspace.Id);
        var task = await TestScenario.CreateTaskAsync(_client, project.Id);
        var unknownAssigneeId = Guid.CreateVersion7();

        using (var response = await _client.PutAsJsonAsync(
                   $"/api/v1/tasks/{task.Id}",
                   new UpdateTaskItemRequest(
                       "Changed title",
                       null,
                       TaskItemStatus.Done,
                       TaskPriority.Low,
                       unknownAssigneeId,
                       null),
                   TestJson.Options))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

            var problem = await TestJson.ReadProblemAsync(response);
            problem.Detail.ShouldNotBeNull();
            problem.Detail.ShouldContain("Assignee");
        }

        using var getResponse = await _client.GetAsync($"/api/v1/tasks/{task.Id}");
        var persisted = await TestJson.ReadAsync<TaskItemResponse>(getResponse);
        persisted.Title.ShouldBe("Task");
        persisted.Status.ShouldBe(TaskItemStatus.Todo);
        persisted.AssigneeId.ShouldBeNull();
    }

    [Fact]
    public async Task TaskWithInvalidPayloadReturnsValidationProblems()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var project = await TestScenario.CreateProjectAsync(_client, workspace.Id);
        var task = await TestScenario.CreateTaskAsync(_client, project.Id);

        using (var createResponse = await _client.PostAsync(
                   $"/api/v1/projects/{project.Id}/tasks",
                   new StringContent(
                       """{"title":"   ","description":"   ","priority":99}""",
                       Encoding.UTF8,
                       "application/json")))
        {
            createResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            var problem = await TestJson.ReadProblemAsync(createResponse);
            problem.Status.ShouldBe(StatusCodes.Status400BadRequest);
            problem.Errors.ShouldNotBeNull();
            problem.Errors.ShouldContainKey("title");
            problem.Errors.ShouldContainKey("priority");
        }

        using (var assigneeResponse = await _client.PostAsync(
                   $"/api/v1/projects/{project.Id}/tasks",
                   new StringContent(
                       """{"title":"Task","assigneeId":"00000000-0000-0000-0000-000000000000"}""",
                       Encoding.UTF8,
                       "application/json")))
        {
            assigneeResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            var problem = await TestJson.ReadProblemAsync(assigneeResponse);
            problem.Errors.ShouldNotBeNull();
            problem.Errors.ShouldContainKey("assigneeId");
        }

        using (var updateResponse = await _client.PutAsync(
                   $"/api/v1/tasks/{task.Id}",
                   new StringContent(
                       """{"title":"Task","description":null,"status":99,"priority":"medium","assigneeId":null,"dueDate":null}""",
                       Encoding.UTF8,
                       "application/json")))
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            var problem = await TestJson.ReadProblemAsync(updateResponse);
            problem.Errors.ShouldNotBeNull();
            problem.Errors.ShouldContainKey("status");
        }

        using var listResponse = await _client.GetAsync($"/api/v1/projects/{project.Id}/tasks");
        var tasks = await TestJson.ReadAsync<IReadOnlyList<TaskItemResponse>>(listResponse);
        tasks.Count.ShouldBe(1);
        tasks[0].Id.ShouldBe(task.Id);
    }

    [Fact]
    public async Task ListTasksReturnsNewestFirst()
    {
        var workspace = await TestScenario.CreateWorkspaceAsync(_client);
        var project = await TestScenario.CreateProjectAsync(_client, workspace.Id);

        var first = await TestScenario.CreateTaskAsync(_client, project.Id, "First");
        var second = await TestScenario.CreateTaskAsync(_client, project.Id, "Second");
        var third = await TestScenario.CreateTaskAsync(_client, project.Id, "Third");

        using var listResponse = await _client.GetAsync($"/api/v1/projects/{project.Id}/tasks");
        listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var tasks = await TestJson.ReadAsync<IReadOnlyList<TaskItemResponse>>(listResponse);
        tasks.Select(task => task.Id).ShouldBe(new[] { third.Id, second.Id, first.Id });
    }

    [Fact]
    public async Task TaskOperationsUnderMissingProjectOrTaskReturnNotFound()
    {
        var projectId = Guid.CreateVersion7();
        var taskId = Guid.CreateVersion7();

        using (var listResponse = await _client.GetAsync($"/api/v1/projects/{projectId}/tasks"))
        {
            listResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(listResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using (var createResponse = await _client.PostAsJsonAsync(
                   $"/api/v1/projects/{projectId}/tasks",
                   new CreateTaskItemRequest("Task"),
                   TestJson.Options))
        {
            createResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(createResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using (var getResponse = await _client.GetAsync($"/api/v1/tasks/{taskId}"))
        {
            getResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(getResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using (var updateResponse = await _client.PutAsJsonAsync(
                   $"/api/v1/tasks/{taskId}",
                   new UpdateTaskItemRequest(
                       "Task",
                       null,
                       TaskItemStatus.Todo,
                       TaskPriority.Medium,
                       null,
                       null),
                   TestJson.Options))
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await TestJson.ReadProblemAsync(updateResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
        }

        using var deleteResponse = await _client.DeleteAsync($"/api/v1/tasks/{taskId}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await TestJson.ReadProblemAsync(deleteResponse)).Status.ShouldBe(StatusCodes.Status404NotFound);
    }
}
