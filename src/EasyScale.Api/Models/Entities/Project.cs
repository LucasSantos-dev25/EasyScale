namespace EasyScale.Api.Models.Entities;

public sealed class Project
{
    private Project()
    {
    }

    public Guid Id { get; private set; }

    public Guid WorkspaceId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public Workspace Workspace { get; private set; } = null!;

    public ICollection<TaskItem> Tasks { get; } = new List<TaskItem>();

    public static Project Create(
        Guid workspaceId,
        string name,
        string? description,
        DateTimeOffset now,
        Guid? id = null) => new()
        {
            Id = id ?? Guid.CreateVersion7(),
            WorkspaceId = workspaceId,
            Name = name,
            Description = description,
            CreatedAt = now,
            UpdatedAt = now,
        };

    public void Update(string name, string? description, DateTimeOffset now)
    {
        Name = name;
        Description = description;
        UpdatedAt = now;
    }
}
