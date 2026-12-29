using EasyScale.Api.Models.Enums;

namespace EasyScale.Api.Models.Entities;

public sealed class TaskItem
{
    private TaskItem()
    {
    }

    public Guid Id { get; private set; }

    public Guid WorkspaceId { get; private set; }

    public Guid ProjectId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public TaskItemStatus Status { get; private set; }

    public TaskPriority Priority { get; private set; }

    public Guid? AssigneeId { get; private set; }

    public DateTimeOffset? DueDate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public Workspace Workspace { get; private set; } = null!;

    public Project Project { get; private set; } = null!;

    public User? Assignee { get; private set; }

    public static TaskItem Create(
        Guid workspaceId,
        Guid projectId,
        string title,
        string? description,
        TaskPriority priority,
        Guid? assigneeId,
        DateTimeOffset? dueDate,
        DateTimeOffset now,
        Guid? id = null) => new()
        {
            Id = id ?? Guid.CreateVersion7(),
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            Title = title,
            Description = description,
            Status = TaskItemStatus.Todo,
            Priority = priority,
            AssigneeId = assigneeId,
            DueDate = dueDate,
            CreatedAt = now,
            UpdatedAt = now,
        };

    public void Update(
        string title,
        string? description,
        TaskItemStatus status,
        TaskPriority priority,
        Guid? assigneeId,
        DateTimeOffset? dueDate,
        DateTimeOffset now)
    {
        Title = title;
        Description = description;
        Status = status;
        Priority = priority;
        AssigneeId = assigneeId;
        DueDate = dueDate;
        UpdatedAt = now;
    }
}
