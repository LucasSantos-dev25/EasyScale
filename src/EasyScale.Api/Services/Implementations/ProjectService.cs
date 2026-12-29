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

public sealed class ProjectService(
    IProjectRepository projectRepository,
    IWorkspaceRepository workspaceRepository,
    IUnitOfWork unitOfWork,
    IValidator<CreateProjectRequest> createValidator,
    IValidator<UpdateProjectRequest> updateValidator,
    TimeProvider timeProvider) : IProjectService
{
    public async Task<IReadOnlyList<ProjectResponse>> ListByWorkspaceAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceExistsAsync(workspaceId, cancellationToken);

        var projects = await projectRepository.ListByWorkspaceAsync(workspaceId, cancellationToken);

        return projects.Select(project => project.ToResponse()).ToList();
    }

    public async Task<ProjectResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var project = await projectRepository.GetByIdAsync(
            id,
            trackChanges: false,
            cancellationToken: cancellationToken);

        return project is null
            ? throw new NotFoundException($"Project '{id}' was not found.")
            : project.ToResponse();
    }

    public async Task<ProjectResponse> CreateAsync(
        Guid workspaceId,
        CreateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureWorkspaceExistsAsync(workspaceId, cancellationToken);

        var name = request.Name.Trim();

        if (await projectRepository.NameExistsAsync(workspaceId, name, excludeProjectId: null, cancellationToken))
        {
            throw new ConflictException($"A project named '{name}' already exists in workspace '{workspaceId}'.");
        }

        var project = Project.Create(
            workspaceId,
            name,
            TextNormalization.NormalizeOptional(request.Description),
            timeProvider.GetUtcNow());

        projectRepository.Add(project);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return project.ToResponse();
    }

    public async Task<ProjectResponse> UpdateAsync(
        Guid id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var project = await GetTrackedAsync(id, cancellationToken);
        var name = request.Name.Trim();

        if (await projectRepository.NameExistsAsync(project.WorkspaceId, name, excludeProjectId: id, cancellationToken))
        {
            throw new ConflictException(
                $"A project named '{name}' already exists in workspace '{project.WorkspaceId}'.");
        }

        project.Update(
            name,
            TextNormalization.NormalizeOptional(request.Description),
            timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return project.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await GetTrackedAsync(id, cancellationToken);

        projectRepository.Remove(project);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Project> GetTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        await projectRepository.GetByIdAsync(id, trackChanges: true, cancellationToken: cancellationToken)
        ?? throw new NotFoundException($"Project '{id}' was not found.");

    private async Task EnsureWorkspaceExistsAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        if (!await workspaceRepository.ExistsAsync(workspaceId, cancellationToken))
        {
            throw new NotFoundException($"Workspace '{workspaceId}' was not found.");
        }
    }
}
