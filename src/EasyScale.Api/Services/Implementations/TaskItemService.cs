using EasyScale.Api.Common;
using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.DTOs.Responses;
using EasyScale.Api.Exceptions;
using EasyScale.Api.Mappings;
using EasyScale.Api.Models.Entities;
using EasyScale.Api.Repositories.Interfaces;
using EasyScale.Api.Services.Interfaces;
using FluentValidation;

namespace EasyScale.Api.Services.Implementations;

public sealed class TaskItemService(
    ITaskItemRepository taskItemRepository,
    IProjectRepository projectRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IValidator<CreateTaskItemRequest> createValidator,
    IValidator<UpdateTaskItemRequest> updateValidator,
    TimeProvider timeProvider) : ITaskItemService
{
    public async Task<IReadOnlyList<TaskItemResponse>> ListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await EnsureProjectExistsAsync(projectId, cancellationToken);

        var taskItems = await taskItemRepository.ListByProjectAsync(projectId, cancellationToken);

        return taskItems.Select(taskItem => taskItem.ToResponse()).ToList();
    }

    public async Task<TaskItemResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var taskItem = await taskItemRepository.GetByIdAsync(
            id,
            trackChanges: false,
            cancellationToken: cancellationToken);

        return taskItem is null
            ? throw new NotFoundException($"Task '{id}' was not found.")
            : taskItem.ToResponse();
    }

    public async Task<TaskItemResponse> CreateAsync(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var project = await projectRepository.GetByIdAsync(
            projectId,
            trackChanges: false,
            cancellationToken: cancellationToken)
            ?? throw new NotFoundException($"Project '{projectId}' was not found.");

        await EnsureAssigneeExistsAsync(request.AssigneeId, cancellationToken);

        var taskItem = TaskItem.Create(
            project.WorkspaceId,
            project.Id,
            request.Title.Trim(),
            TextNormalization.NormalizeOptional(request.Description),
            request.Priority,
            request.AssigneeId,
            request.DueDate,
            timeProvider.GetUtcNow());

        taskItemRepository.Add(taskItem);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return taskItem.ToResponse();
    }

    public async Task<TaskItemResponse> UpdateAsync(
        Guid id,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var taskItem = await GetTrackedAsync(id, cancellationToken);
        await EnsureAssigneeExistsAsync(request.AssigneeId, cancellationToken);

        taskItem.Update(
            request.Title.Trim(),
            TextNormalization.NormalizeOptional(request.Description),
            request.Status,
            request.Priority,
            request.AssigneeId,
            request.DueDate,
            timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return taskItem.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var taskItem = await GetTrackedAsync(id, cancellationToken);

        taskItemRepository.Remove(taskItem);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<TaskItem> GetTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        await taskItemRepository.GetByIdAsync(id, trackChanges: true, cancellationToken: cancellationToken)
        ?? throw new NotFoundException($"Task '{id}' was not found.");

    private async Task EnsureProjectExistsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        if (!await projectRepository.ExistsAsync(projectId, cancellationToken))
        {
            throw new NotFoundException($"Project '{projectId}' was not found.");
        }
    }

    private async Task EnsureAssigneeExistsAsync(Guid? assigneeId, CancellationToken cancellationToken)
    {
        if (assigneeId.HasValue && !await userRepository.ExistsAsync(assigneeId.Value, cancellationToken))
        {
            throw new NotFoundException($"Assignee '{assigneeId.Value}' was not found.");
        }
    }
}
