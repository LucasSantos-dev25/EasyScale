using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.Exceptions;
using EasyScale.Api.Models.Entities;
using EasyScale.Api.Repositories.Interfaces;
using EasyScale.Api.Services.Implementations;
using EasyScale.Api.Validators;
using EasyScale.UnitTests.TestDoubles;
using FluentValidation;
using NSubstitute;
using Shouldly;

namespace EasyScale.UnitTests;

public sealed class WorkspaceServiceTests
{
    private readonly IWorkspaceRepository _repository = Substitute.For<IWorkspaceRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly DateTimeOffset _now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
    private readonly WorkspaceService _service;

    public WorkspaceServiceTests()
    {
        _service = new WorkspaceService(
            _repository,
            _unitOfWork,
            new CreateWorkspaceRequestValidator(),
            new UpdateWorkspaceRequestValidator(),
            new FixedTimeProvider(_now));
    }

    [Fact]
    public async Task CreateTrimsFieldsAndPersistsWorkspace()
    {
        var response = await _service.CreateAsync(new CreateWorkspaceRequest("  Core  ", "   "));

        response.Id.ShouldNotBe(Guid.Empty);
        response.Name.ShouldBe("Core");
        response.Description.ShouldBeNull();
        response.CreatedAt.ShouldBe(_now);
        response.UpdatedAt.ShouldBe(_now);

        _repository.Received(1).Add(Arg.Is<Workspace>(workspace =>
            workspace.Id == response.Id &&
            workspace.Name == "Core" &&
            workspace.Description == null &&
            workspace.CreatedAt == _now));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateWithInvalidRequestThrowsValidationException()
    {
        await Should.ThrowAsync<ValidationException>(
            () => _service.CreateAsync(new CreateWorkspaceRequest("", null)));

        _repository.DidNotReceive().Add(Arg.Any<Workspace>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByIdReturnsMappedWorkspace()
    {
        var id = Guid.CreateVersion7();
        var workspace = Workspace.Create("Core", "Description", _now, id);
        _repository.GetByIdAsync(id, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Workspace?>(workspace));

        var response = await _service.GetByIdAsync(id);

        response.Id.ShouldBe(id);
        response.Name.ShouldBe("Core");
        response.Description.ShouldBe("Description");
        response.CreatedAt.ShouldBe(_now);
    }

    [Fact]
    public async Task GetMissingWorkspaceThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _repository.GetByIdAsync(id, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Workspace?>(null));

        var exception = await Should.ThrowAsync<NotFoundException>(() => _service.GetByIdAsync(id));

        exception.Message.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ListReturnsMappedWorkspacesInRepositoryOrder()
    {
        IReadOnlyList<Workspace> workspaces =
        [
            Workspace.Create("Beta", null, _now),
            Workspace.Create("Alpha", "Description", _now),
        ];
        _repository.ListAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(workspaces));

        var response = await _service.ListAsync();

        string[] expectedNames = ["Beta", "Alpha"];
        response.Select(workspace => workspace.Name).ShouldBe(expectedNames);
        response[1].Description.ShouldBe("Description");
    }

    [Fact]
    public async Task UpdateChangesFieldsAndPersistsWorkspace()
    {
        var id = Guid.CreateVersion7();
        var createdAt = _now.AddDays(-1);
        var workspace = Workspace.Create("Core", "Old description", createdAt, id);
        _repository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Workspace?>(workspace));

        var response = await _service.UpdateAsync(
            id,
            new UpdateWorkspaceRequest("  Core v2  ", "  New description  "));

        response.Id.ShouldBe(id);
        response.Name.ShouldBe("Core v2");
        response.Description.ShouldBe("New description");
        response.CreatedAt.ShouldBe(createdAt);
        response.UpdatedAt.ShouldBe(_now);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateMissingWorkspaceThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _repository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Workspace?>(null));

        await Should.ThrowAsync<NotFoundException>(
            () => _service.UpdateAsync(id, new UpdateWorkspaceRequest("Core", null)));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateWithInvalidRequestThrowsValidationExceptionBeforeLoadingWorkspace()
    {
        await Should.ThrowAsync<ValidationException>(
            () => _service.UpdateAsync(Guid.CreateVersion7(), new UpdateWorkspaceRequest("   ", null)));

        await _repository.DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteRemovesWorkspaceAndPersists()
    {
        var id = Guid.CreateVersion7();
        var workspace = Workspace.Create("Core", null, _now, id);
        _repository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Workspace?>(workspace));

        await _service.DeleteAsync(id);

        _repository.Received(1).Remove(workspace);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteMissingWorkspaceThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _repository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Workspace?>(null));

        await Should.ThrowAsync<NotFoundException>(() => _service.DeleteAsync(id));

        _repository.DidNotReceive().Remove(Arg.Any<Workspace>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
