using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.Exceptions;
using EasyScale.Api.Models.Entities;
using EasyScale.Api.Models.Enums;
using EasyScale.Api.Repositories.Interfaces;
using EasyScale.Api.Services.Implementations;
using EasyScale.Api.Validators;
using EasyScale.UnitTests.TestDoubles;
using FluentValidation;
using NSubstitute;
using Shouldly;

namespace EasyScale.UnitTests;

public sealed class TaskItemServiceTests
{
    private readonly ITaskItemRepository _taskRepository = Substitute.For<ITaskItemRepository>();
    private readonly IProjectRepository _projectRepository = Substitute.For<IProjectRepository>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly DateTimeOffset _now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
    private readonly TaskItemService _service;

    public TaskItemServiceTests()
    {
        _service = new TaskItemService(
            _taskRepository,
            _projectRepository,
            _userRepository,
            _unitOfWork,
            new CreateTaskItemRequestValidator(),
            new UpdateTaskItemRequestValidator(),
            new FixedTimeProvider(_now));
    }

    [Fact]
    public async Task ListByProjectReturnsMappedTasksInRepositoryOrder()
    {
        var workspaceId = Guid.CreateVersion7();
        var projectId = Guid.CreateVersion7();
        _projectRepository.ExistsAsync(projectId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));
        IReadOnlyList<TaskItem> tasks =
        [
            TaskItem.Create(workspaceId, projectId, "Newer", null, TaskPriority.Medium, null, null, _now),
            TaskItem.Create(workspaceId, projectId, "Older", null, TaskPriority.Low, null, null, _now.AddDays(-1)),
        ];
        _taskRepository.ListByProjectAsync(projectId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(tasks));

        var response = await _service.ListByProjectAsync(projectId);

        string[] expectedTitles = ["Newer", "Older"];
        response.Select(task => task.Title).ShouldBe(expectedTitles);
        response[1].Priority.ShouldBe(TaskPriority.Low);
    }

    [Fact]
    public async Task ListByMissingProjectThrowsNotFoundException()
    {
        var projectId = Guid.CreateVersion7();
        _projectRepository.ExistsAsync(projectId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        await Should.ThrowAsync<NotFoundException>(() => _service.ListByProjectAsync(projectId));

        await _taskRepository.DidNotReceive()
            .ListByProjectAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByIdReturnsMappedTask()
    {
        var id = Guid.CreateVersion7();
        var workspaceId = Guid.CreateVersion7();
        var projectId = Guid.CreateVersion7();
        var task = TaskItem.Create(workspaceId, projectId, "Task", "Description", TaskPriority.High, null, null, _now, id);
        _taskRepository.GetByIdAsync(id, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(task));

        var response = await _service.GetByIdAsync(id);

        response.Id.ShouldBe(id);
        response.WorkspaceId.ShouldBe(workspaceId);
        response.ProjectId.ShouldBe(projectId);
        response.Title.ShouldBe("Task");
        response.Description.ShouldBe("Description");
        response.Priority.ShouldBe(TaskPriority.High);
        response.Status.ShouldBe(TaskItemStatus.Todo);
    }

    [Fact]
    public async Task GetMissingTaskThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _taskRepository.GetByIdAsync(id, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(null));

        await Should.ThrowAsync<NotFoundException>(() => _service.GetByIdAsync(id));
    }

    [Fact]
    public async Task CreateUsesProjectWorkspaceAndTrimsFields()
    {
        var workspaceId = Guid.CreateVersion7();
        var projectId = Guid.CreateVersion7();
        var project = Project.Create(workspaceId, "Launch", null, _now.AddDays(-1), projectId);
        var assigneeId = Guid.CreateVersion7();
        var dueDate = _now.AddDays(3);
        _projectRepository.GetByIdAsync(projectId, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(project));
        _userRepository.ExistsAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));

        var response = await _service.CreateAsync(
            projectId,
            new CreateTaskItemRequest("  Fix login  ", "  Details  ", TaskPriority.High, assigneeId, dueDate));

        response.Id.ShouldNotBe(Guid.Empty);
        response.WorkspaceId.ShouldBe(workspaceId);
        response.ProjectId.ShouldBe(projectId);
        response.Title.ShouldBe("Fix login");
        response.Description.ShouldBe("Details");
        response.Status.ShouldBe(TaskItemStatus.Todo);
        response.Priority.ShouldBe(TaskPriority.High);
        response.AssigneeId.ShouldBe(assigneeId);
        response.DueDate.ShouldBe(dueDate);
        response.CreatedAt.ShouldBe(_now);
        response.UpdatedAt.ShouldBe(_now);

        _taskRepository.Received(1).Add(Arg.Is<TaskItem>(task =>
            task.Id == response.Id &&
            task.WorkspaceId == workspaceId &&
            task.ProjectId == projectId &&
            task.Title == "Fix login" &&
            task.Description == "Details" &&
            task.Status == TaskItemStatus.Todo &&
            task.Priority == TaskPriority.High &&
            task.AssigneeId == assigneeId &&
            task.DueDate == dueDate &&
            task.CreatedAt == _now));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateWithDefaultsUsesMediumPriorityWithoutAssignee()
    {
        var workspaceId = Guid.CreateVersion7();
        var projectId = Guid.CreateVersion7();
        var project = Project.Create(workspaceId, "Launch", null, _now, projectId);
        _projectRepository.GetByIdAsync(projectId, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(project));

        var response = await _service.CreateAsync(projectId, new CreateTaskItemRequest("Task"));

        response.Title.ShouldBe("Task");
        response.Description.ShouldBeNull();
        response.Status.ShouldBe(TaskItemStatus.Todo);
        response.Priority.ShouldBe(TaskPriority.Medium);
        response.AssigneeId.ShouldBeNull();
        response.DueDate.ShouldBeNull();
        await _userRepository.DidNotReceive().ExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateUnderMissingProjectThrowsNotFoundException()
    {
        var projectId = Guid.CreateVersion7();
        _projectRepository.GetByIdAsync(projectId, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(null));

        await Should.ThrowAsync<NotFoundException>(
            () => _service.CreateAsync(projectId, new CreateTaskItemRequest("Task", AssigneeId: Guid.CreateVersion7())));

        await _userRepository.DidNotReceive().ExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        _taskRepository.DidNotReceive().Add(Arg.Any<TaskItem>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateWithUnknownAssigneeThrowsNotFoundException()
    {
        var projectId = Guid.CreateVersion7();
        var project = Project.Create(Guid.CreateVersion7(), "Launch", null, _now, projectId);
        var assigneeId = Guid.CreateVersion7();
        _projectRepository.GetByIdAsync(projectId, false, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Project?>(project));
        _userRepository.ExistsAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        var exception = await Should.ThrowAsync<NotFoundException>(
            () => _service.CreateAsync(projectId, new CreateTaskItemRequest("Task", AssigneeId: assigneeId)));

        exception.Message.ShouldContain("Assignee");
        _taskRepository.DidNotReceive().Add(Arg.Any<TaskItem>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateWithInvalidRequestThrowsValidationException()
    {
        await Should.ThrowAsync<ValidationException>(
            () => _service.CreateAsync(Guid.CreateVersion7(), new CreateTaskItemRequest("   ")));

        await _projectRepository.DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        _taskRepository.DidNotReceive().Add(Arg.Any<TaskItem>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateChangesFieldsAndPersistsTask()
    {
        var workspaceId = Guid.CreateVersion7();
        var projectId = Guid.CreateVersion7();
        var id = Guid.CreateVersion7();
        var createdAt = _now.AddDays(-1);
        var assigneeId = Guid.CreateVersion7();
        var dueDate = _now.AddDays(5);
        var task = TaskItem.Create(workspaceId, projectId, "Old title", "Old description", TaskPriority.Low, null, null, createdAt, id);
        _taskRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(task));
        _userRepository.ExistsAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(true));

        var response = await _service.UpdateAsync(
            id,
            new UpdateTaskItemRequest(
                "  New title  ",
                "  New description  ",
                TaskItemStatus.Review,
                TaskPriority.Critical,
                assigneeId,
                dueDate));

        response.Id.ShouldBe(id);
        response.WorkspaceId.ShouldBe(workspaceId);
        response.ProjectId.ShouldBe(projectId);
        response.Title.ShouldBe("New title");
        response.Description.ShouldBe("New description");
        response.Status.ShouldBe(TaskItemStatus.Review);
        response.Priority.ShouldBe(TaskPriority.Critical);
        response.AssigneeId.ShouldBe(assigneeId);
        response.DueDate.ShouldBe(dueDate);
        response.CreatedAt.ShouldBe(createdAt);
        response.UpdatedAt.ShouldBe(_now);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateWithUnknownAssigneeThrowsNotFoundExceptionAndKeepsOriginalValues()
    {
        var id = Guid.CreateVersion7();
        var task = TaskItem.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), "Old title", null, TaskPriority.Low, null, null, _now.AddDays(-1), id);
        var assigneeId = Guid.CreateVersion7();
        _taskRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(task));
        _userRepository.ExistsAsync(assigneeId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(false));

        var exception = await Should.ThrowAsync<NotFoundException>(
            () => _service.UpdateAsync(
                id,
                new UpdateTaskItemRequest(
                    "New title",
                    null,
                    TaskItemStatus.Done,
                    TaskPriority.High,
                    assigneeId,
                    null)));

        exception.Message.ShouldContain("Assignee");
        task.Title.ShouldBe("Old title");
        task.Status.ShouldBe(TaskItemStatus.Todo);
        task.AssigneeId.ShouldBeNull();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateMissingTaskThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _taskRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(null));

        await Should.ThrowAsync<NotFoundException>(
            () => _service.UpdateAsync(
                id,
                new UpdateTaskItemRequest(
                    "Task",
                    null,
                    TaskItemStatus.Todo,
                    TaskPriority.Medium,
                    null,
                    null)));

        await _userRepository.DidNotReceive().ExistsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateWithInvalidRequestThrowsValidationExceptionBeforeLoadingTask()
    {
        await Should.ThrowAsync<ValidationException>(
            () => _service.UpdateAsync(
                Guid.CreateVersion7(),
                new UpdateTaskItemRequest(
                    "   ",
                    null,
                    TaskItemStatus.Todo,
                    TaskPriority.Medium,
                    null,
                    null)));

        await _taskRepository.DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteRemovesTaskAndPersists()
    {
        var id = Guid.CreateVersion7();
        var task = TaskItem.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), "Task", null, TaskPriority.Medium, null, null, _now, id);
        _taskRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(task));

        await _service.DeleteAsync(id);

        _taskRepository.Received(1).Remove(task);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteMissingTaskThrowsNotFoundException()
    {
        var id = Guid.CreateVersion7();
        _taskRepository.GetByIdAsync(id, true, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(null));

        await Should.ThrowAsync<NotFoundException>(() => _service.DeleteAsync(id));

        _taskRepository.DidNotReceive().Remove(Arg.Any<TaskItem>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
