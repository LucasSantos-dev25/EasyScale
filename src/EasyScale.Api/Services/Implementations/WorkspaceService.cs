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

public sealed class WorkspaceService(
    IWorkspaceRepository workspaceRepository,
    IUnitOfWork unitOfWork,
    IValidator<CreateWorkspaceRequest> createValidator,
    IValidator<UpdateWorkspaceRequest> updateValidator,
    TimeProvider timeProvider) : IWorkspaceService
{
    public async Task<IReadOnlyList<WorkspaceResponse>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var workspaces = await workspaceRepository.ListAsync(cancellationToken);

        return workspaces.Select(workspace => workspace.ToResponse()).ToList();
    }

    public async Task<WorkspaceResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var workspace = await workspaceRepository.GetByIdAsync(
            id,
            trackChanges: false,
            cancellationToken: cancellationToken);

        return workspace is null
            ? throw new NotFoundException($"Workspace '{id}' was not found.")
            : workspace.ToResponse();
    }

    public async Task<WorkspaceResponse> CreateAsync(
        CreateWorkspaceRequest request,
        CancellationToken cancellationToken = default)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var workspace = Workspace.Create(
            request.Name.Trim(),
            TextNormalization.NormalizeOptional(request.Description),
            timeProvider.GetUtcNow());

        workspaceRepository.Add(workspace);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return workspace.ToResponse();
    }

    public async Task<WorkspaceResponse> UpdateAsync(
        Guid id,
        UpdateWorkspaceRequest request,
        CancellationToken cancellationToken = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var workspace = await GetTrackedAsync(id, cancellationToken);

        workspace.Update(
            request.Name.Trim(),
            TextNormalization.NormalizeOptional(request.Description),
            timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return workspace.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var workspace = await GetTrackedAsync(id, cancellationToken);

        workspaceRepository.Remove(workspace);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Workspace> GetTrackedAsync(Guid id, CancellationToken cancellationToken) =>
        await workspaceRepository.GetByIdAsync(id, trackChanges: true, cancellationToken: cancellationToken)
        ?? throw new NotFoundException($"Workspace '{id}' was not found.");
}
