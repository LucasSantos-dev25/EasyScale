namespace EasyScale.Api.DTOs.Responses;

public sealed record WorkspaceResponse(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
