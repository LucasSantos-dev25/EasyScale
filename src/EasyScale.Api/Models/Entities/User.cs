namespace EasyScale.Api.Models.Entities;

public sealed class User
{
    private User()
    {
    }

    public Guid Id { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public ICollection<WorkspaceMember> Memberships { get; } = new List<WorkspaceMember>();

    public ICollection<TaskItem> AssignedTasks { get; } = new List<TaskItem>();

    public static User Create(
        string email,
        string displayName,
        string passwordHash,
        DateTimeOffset now,
        Guid? id = null) => new()
        {
            Id = id ?? Guid.CreateVersion7(),
            Email = email,
            DisplayName = displayName,
            PasswordHash = passwordHash,
            CreatedAt = now,
            UpdatedAt = now,
        };

    public void UpdateProfile(string displayName, DateTimeOffset now)
    {
        DisplayName = displayName;
        UpdatedAt = now;
    }

    public void ChangePassword(string passwordHash, DateTimeOffset now)
    {
        PasswordHash = passwordHash;
        UpdatedAt = now;
    }
}
