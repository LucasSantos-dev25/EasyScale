using System.Net;
using System.Net.Http.Json;
using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;
using EasyScale.Api.Models.Enums;
using Shouldly;

namespace EasyScale.IntegrationTests;

internal static class TestScenario
{
    public static async Task<WorkspaceResponse> CreateWorkspaceAsync(
        HttpClient client,
        string name = "Workspace",
        string? description = "Workspace description")
    {
        using var response = await client.PostAsJsonAsync(
            "/api/v1/workspaces",
            new CreateWorkspaceRequest(name, description),
            TestJson.Options);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await TestJson.ReadAsync<WorkspaceResponse>(response);
    }

    public static async Task<ProjectResponse> CreateProjectAsync(
        HttpClient client,
        Guid workspaceId,
        string name = "Project",
        string? description = "Project description")
    {
        using var response = await client.PostAsJsonAsync(
            $"/api/v1/workspaces/{workspaceId}/projects",
            new CreateProjectRequest(name, description),
            TestJson.Options);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await TestJson.ReadAsync<ProjectResponse>(response);
    }

    public static async Task<TaskItemResponse> CreateTaskAsync(
        HttpClient client,
        Guid projectId,
        string title = "Task",
        string? description = "Task description",
        TaskPriority priority = TaskPriority.Medium,
        Guid? assigneeId = null,
        DateTimeOffset? dueDate = null)
    {
        using var response = await client.PostAsJsonAsync(
            $"/api/v1/projects/{projectId}/tasks",
            new CreateTaskItemRequest(title, description, priority, assigneeId, dueDate),
            TestJson.Options);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await TestJson.ReadAsync<TaskItemResponse>(response);
    }
}
