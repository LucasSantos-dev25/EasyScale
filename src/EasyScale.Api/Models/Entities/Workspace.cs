namespace EasyScale.Api.Models.Entities;

public sealed class Workspace
{
    private Workspace()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public ICollection<WorkspaceMember> Members { get; } = new List<WorkspaceMember>();

    public ICollection<Project> Projects { get; } = new List<Project>();

    public static Workspace Create(
        string name,
        string? description,
        DateTimeOffset now,
        Guid? id = null) => new()
        {
            Id = id ?? Guid.CreateVersion7(),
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
