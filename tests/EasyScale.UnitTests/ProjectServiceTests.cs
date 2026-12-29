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

public sealed class ProjectServiceTests
{
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly IWorkspaceRepository _workspaceRepository = Substitute.For<IWorkspaceRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly DateTimeOffset _now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
    private readonly ProjectService _service;

    public ProjectServiceTests()
    {
        _service = new ProjectService(
            _projectRepository,
            _workspaceRepository,
            _unitOfWork,
            new CreateProjectRequestValidator(),
            new UpdateProjectRequestValidator(),
            new FixedTimeProvider(_now));
    }

    [Fact]
    public async Task ListByWorkspaceReturnsMappedProjectsInRepositoryOrder()
    {
        var workspaceId = Guid.CreateVersion7();
        _workspaceRepository.ExistsAsync(workspaceId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));
        IReadOnlyList<Project> projects =
        [
            Project.Create(workspaceId, "Alpha", null, _now),
            Project.Create(workspaceId, "Beta", "Description", _now),
        ];
        _projectRepository.ListByWorkspaceAsync(workspaceId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(projects));

        var response = await _service.ListByWorkspaceAsync(workspaceId);

        string[] expectedNames = ["Alpha", "Beta"];
        response.Select(project => project.Name).ShouldBe(expectedNames);
        response[1].Description.ShouldBe("Description");
    }

    [Fact]
    public async Task ListByMissingWorkspaceThrowsNotFoundException()
    {
        var workspaceId = Guid.CreateVersion7();
        _workspaceRepository.ExistsAsync(workspaceId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        await Should.ThrowAsync<NotFoundException>(() => _service.ListByWorkspaceAsync(workspaceId));

        await _projectRepository.DidNotReceive()
            .ListByWorkspaceAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByIdReturnsMappedProject()
    {
        var workspaceId = Guid.CreateVersion7();
        var id = Guid.CreateVersion7();
        var project = Project.Create(workspaceId, "Launch", "Description", _now, id);
        _projectRepository.GetByIdAsync(id, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(project));

        var response = await _service.GetByIdAsync(id);

        response.Id.ShouldBe(id);
        response.WorkspaceId.ShouldBe(workspaceId);
        response.Name.ShouldBe("Launch");
        response.Description.ShouldBe("Description");
        response.CreatedAt.ShouldBe(_now);
    }

    [Fact]
    public async Task GetMissingProjectThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _projectRepository.GetByIdAsync(id, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(null));

        await Should.ThrowAsync<NotFoundException>(() => _service.GetByIdAsync(id));
    }

    [Fact]
    public async Task CreateTrimsFieldsAndPersistsProject()
    {
        var workspaceId = Guid.CreateVersion7();
        _workspaceRepository.ExistsAsync(workspaceId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));
        _projectRepository.NameExistsAsync(workspaceId, "Launch", null, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        var response = await _service.CreateAsync(
            workspaceId,
            new CreateProjectRequest("  Launch  ", "  Description  "));

        response.Id.ShouldNotBe(Guid.Empty);
        response.WorkspaceId.ShouldBe(workspaceId);
        response.Name.ShouldBe("Launch");
        response.Description.ShouldBe("Description");
        response.CreatedAt.ShouldBe(_now);
        response.UpdatedAt.ShouldBe(_now);

        _projectRepository.Received(1).Add(Arg.Is<Project>(project =>
            project.Id == response.Id &&
            project.WorkspaceId == workspaceId &&
            project.Name == "Launch" &&
            project.Description == "Description" &&
            project.CreatedAt == _now));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateNormalizesBlankDescriptionToNull()
    {
        var workspaceId = Guid.CreateVersion7();
        _workspaceRepository.ExistsAsync(workspaceId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));
        _projectRepository.NameExistsAsync(workspaceId, "Launch", null, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        var response = await _service.CreateAsync(workspaceId, new CreateProjectRequest("Launch", "   "));

        response.Description.ShouldBeNull();
    }

    [Fact]
    public async Task CreateWithDuplicateNameThrowsConflictException()
    {
        var workspaceId = Guid.CreateVersion7();
        _workspaceRepository.ExistsAsync(workspaceId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));
        _projectRepository.NameExistsAsync(workspaceId, "Launch", null, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));

        await Should.ThrowAsync<ConflictException>(
            () => _service.CreateAsync(workspaceId, new CreateProjectRequest("  Launch  ", null)));

        _projectRepository.DidNotReceive().Add(Arg.Any<Project>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateUnderMissingWorkspaceThrowsNotFoundException()
    {
        var workspaceId = Guid.CreateVersion7();
        _workspaceRepository.ExistsAsync(workspaceId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        await Should.ThrowAsync<NotFoundException>(
            () => _service.CreateAsync(workspaceId, new CreateProjectRequest("Launch", null)));

        await _projectRepository.DidNotReceive().NameExistsAsync(
            Arg.Any<Guid>(),
            Arg.Any<string>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
        _projectRepository.DidNotReceive().Add(Arg.Any<Project>());
    }

    [Fact]
    public async Task CreateWithInvalidRequestThrowsValidationException()
    {
        await Should.ThrowAsync<ValidationException>(
            () => _service.CreateAsync(Guid.CreateVersion7(), new CreateProjectRequest("   ", null)));

        await _workspaceRepository.DidNotReceive().ExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        _projectRepository.DidNotReceive().Add(Arg.Any<Project>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateChangesFieldsWhenNameIsAvailable()
    {
        var workspaceId = Guid.CreateVersion7();
        var id = Guid.CreateVersion7();
        var createdAt = _now.AddDays(-1);
        var project = Project.Create(workspaceId, "Launch", "Old description", createdAt, id);
        _projectRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(project));
        _projectRepository.NameExistsAsync(workspaceId, "Launch v2", id, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        var response = await _service.UpdateAsync(
            id,
            new UpdateProjectRequest("  Launch v2  ", "  New description  "));

        response.Id.ShouldBe(id);
        response.WorkspaceId.ShouldBe(workspaceId);
        response.Name.ShouldBe("Launch v2");
        response.Description.ShouldBe("New description");
        response.CreatedAt.ShouldBe(createdAt);
        response.UpdatedAt.ShouldBe(_now);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateToDuplicateNameThrowsConflictException()
    {
        var workspaceId = Guid.CreateVersion7();
        var id = Guid.CreateVersion7();
        var project = Project.Create(workspaceId, "Launch", null, _now.AddDays(-1), id);
        _projectRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(project));
        _projectRepository.NameExistsAsync(workspaceId, "Other", id, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));

        await Should.ThrowAsync<ConflictException>(
            () => _service.UpdateAsync(id, new UpdateProjectRequest("  Other  ", null)));

        project.Name.ShouldBe("Launch");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateMissingProjectThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _projectRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(null));

        await Should.ThrowAsync<NotFoundException>(
            () => _service.UpdateAsync(id, new UpdateProjectRequest("Launch", null)));

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateWithInvalidRequestThrowsValidationExceptionBeforeLoadingProject()
    {
        await Should.ThrowAsync<ValidationException>(
            () => _service.UpdateAsync(Guid.CreateVersion7(), new UpdateProjectRequest("   ", null)));

        await _projectRepository.DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteRemovesProjectAndPersists()
    {
        var id = Guid.CreateVersion7();
        var project = Project.Create(Guid.CreateVersion7(), "Launch", null, _now, id);
        _projectRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(project));

        await _service.DeleteAsync(id);

        _projectRepository.Received(1).Remove(project);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteMissingProjectThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _projectRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(null));

        await Should.ThrowAsync<NotFoundException>(() => _service.DeleteAsync(id));

        _projectRepository.DidNotReceive().Remove(Arg.Any<Project>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
