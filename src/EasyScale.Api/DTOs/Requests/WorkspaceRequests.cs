namespace EasyScale.Api.DTOs.Requests;

public sealed record CreateWorkspaceRequest(string Name, string? Description);

public sealed record UpdateWorkspaceRequest(string Name, string? Description);
