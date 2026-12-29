using EasyScale.Api.Models.Enums;

namespace EasyScale.Api.Models.Entities;

public sealed class WorkspaceMember
{
    private WorkspaceMember()
    {
    }

    public Guid WorkspaceId { get; private set; }

    public Guid UserId { get; private set; }

    public WorkspaceRole Role { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    public Workspace Workspace { get; private set; } = null!;

    public User User { get; private set; } = null!;

    public static WorkspaceMember Create(
        Guid workspaceId,
        Guid userId,
        WorkspaceRole role,
        DateTimeOffset now) => new()
        {
            WorkspaceId = workspaceId,
            UserId = userId,
            Role = role,
            JoinedAt = now,
        };

    public void ChangeRole(WorkspaceRole role)
    {
        Role = role;
    }
}
