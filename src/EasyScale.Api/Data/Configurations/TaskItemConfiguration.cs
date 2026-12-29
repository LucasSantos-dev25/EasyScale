using EasyScale.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EasyScale.Api.Data.Configurations;

public sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("task_items");

        builder.HasKey(taskItem => taskItem.Id);
        builder.Property(taskItem => taskItem.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(taskItem => taskItem.WorkspaceId)
            .HasColumnName("workspace_id")
            .IsRequired();

        builder.Property(taskItem => taskItem.ProjectId)
            .HasColumnName("project_id")
            .IsRequired();

        builder.Property(taskItem => taskItem.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(taskItem => taskItem.Description)
            .HasColumnName("description")
            .HasMaxLength(4000);

        builder.Property(taskItem => taskItem.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(taskItem => taskItem.Priority)
            .HasColumnName("priority")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(taskItem => taskItem.AssigneeId)
            .HasColumnName("assignee_id");

        builder.Property(taskItem => taskItem.DueDate)
            .HasColumnName("due_date");

        builder.Property(taskItem => taskItem.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(taskItem => taskItem.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.HasOne(taskItem => taskItem.Project)
            .WithMany(project => project.Tasks)
            .HasForeignKey(taskItem => taskItem.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(taskItem => taskItem.Workspace)
            .WithMany()
            .HasForeignKey(taskItem => taskItem.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(taskItem => taskItem.Assignee)
            .WithMany(user => user.AssignedTasks)
            .HasForeignKey(taskItem => taskItem.AssigneeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(taskItem => new { taskItem.ProjectId, taskItem.CreatedAt, taskItem.Id })
            .IsDescending(false, true, true)
            .HasDatabaseName("ix_task_items_project_id_created_at_id");

        builder.HasIndex(taskItem => taskItem.WorkspaceId)
            .HasDatabaseName("ix_task_items_workspace_id");

        builder.HasIndex(taskItem => taskItem.AssigneeId)
            .HasDatabaseName("ix_task_items_assignee_id");
    }
}
