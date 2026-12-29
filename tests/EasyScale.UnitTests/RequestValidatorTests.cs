using EasyScale.Api.DTOs.Requests;
using EasyScale.Api.Models.Enums;
using EasyScale.Api.Validators;
using FluentValidation.TestHelper;

namespace EasyScale.UnitTests;

public sealed class RequestValidatorTests
{
    private readonly CreateWorkspaceRequestValidator _createWorkspace = new();
    private readonly UpdateWorkspaceRequestValidator _updateWorkspace = new();
    private readonly CreateProjectRequestValidator _createProject = new();
    private readonly UpdateProjectRequestValidator _updateProject = new();
    private readonly CreateTaskItemRequestValidator _createTask = new();
    private readonly UpdateTaskItemRequestValidator _updateTask = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateWorkspaceRejectsBlankName(string name)
    {
        var result = _createWorkspace.TestValidate(new CreateWorkspaceRequest(name, null));

        result.ShouldHaveValidationErrorFor(request => request.Name);
    }

    [Fact]
    public void CreateWorkspaceRejectsNameAndDescriptionAboveMaximumLength()
    {
        var result = _createWorkspace.TestValidate(
            new CreateWorkspaceRequest(new string('a', 121), new string('b', 1001)));

        result.ShouldHaveValidationErrorFor(request => request.Name);
        result.ShouldHaveValidationErrorFor(request => request.Description);
    }

    [Fact]
    public void CreateWorkspaceAcceptsValidPayloadAtMaximumLength()
    {
        var result = _createWorkspace.TestValidate(
            new CreateWorkspaceRequest(new string('a', 120), new string('b', 1000)));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UpdateWorkspaceRejectsBlankNameAndLongDescription()
    {
        var result = _updateWorkspace.TestValidate(
            new UpdateWorkspaceRequest("   ", new string('b', 1001)));

        result.ShouldHaveValidationErrorFor(request => request.Name);
        result.ShouldHaveValidationErrorFor(request => request.Description);
    }

    [Fact]
    public void UpdateWorkspaceAcceptsValidPayload()
    {
        var result = _updateWorkspace.TestValidate(new UpdateWorkspaceRequest("Workspace", null));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateProjectRejectsBlankName(string name)
    {
        var result = _createProject.TestValidate(new CreateProjectRequest(name, null));

        result.ShouldHaveValidationErrorFor(request => request.Name);
    }

    [Fact]
    public void CreateProjectRejectsLongNameAndDescription()
    {
        var result = _createProject.TestValidate(
            new CreateProjectRequest(new string('a', 121), new string('b', 1001)));

        result.ShouldHaveValidationErrorFor(request => request.Name);
        result.ShouldHaveValidationErrorFor(request => request.Description);
    }

    [Fact]
    public void CreateProjectAcceptsValidPayload()
    {
        var result = _createProject.TestValidate(
            new CreateProjectRequest(new string('a', 120), new string('b', 1000)));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UpdateProjectRejectsBlankNameAndLongDescription()
    {
        var result = _updateProject.TestValidate(
            new UpdateProjectRequest("", new string('b', 1001)));

        result.ShouldHaveValidationErrorFor(request => request.Name);
        result.ShouldHaveValidationErrorFor(request => request.Description);
    }

    [Fact]
    public void UpdateProjectAcceptsValidPayload()
    {
        var result = _updateProject.TestValidate(new UpdateProjectRequest("Project", null));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateTaskRejectsBlankTitle(string title)
    {
        var result = _createTask.TestValidate(new CreateTaskItemRequest(title));

        result.ShouldHaveValidationErrorFor(request => request.Title);
    }

    [Fact]
    public void CreateTaskRejectsLongTitleAndDescription()
    {
        var result = _createTask.TestValidate(
            new CreateTaskItemRequest(new string('a', 201), new string('b', 4001)));

        result.ShouldHaveValidationErrorFor(request => request.Title);
        result.ShouldHaveValidationErrorFor(request => request.Description);
    }

    [Fact]
    public void CreateTaskRejectsUndefinedPriorityAndEmptyAssignee()
    {
        var result = _createTask.TestValidate(
            new CreateTaskItemRequest("Task", Priority: (TaskPriority)99, AssigneeId: Guid.Empty));

        result.ShouldHaveValidationErrorFor(request => request.Priority);
        result.ShouldHaveValidationErrorFor(request => request.AssigneeId);
    }

    [Fact]
    public void CreateTaskAcceptsValidPayloadWithDefaults()
    {
        var result = _createTask.TestValidate(new CreateTaskItemRequest("Task"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UpdateTaskRejectsInvalidFields()
    {
        var result = _updateTask.TestValidate(
            new UpdateTaskItemRequest(
                "   ",
                new string('b', 4001),
                (TaskItemStatus)99,
                (TaskPriority)99,
                Guid.Empty,
                null));

        result.ShouldHaveValidationErrorFor(request => request.Title);
        result.ShouldHaveValidationErrorFor(request => request.Description);
        result.ShouldHaveValidationErrorFor(request => request.Status);
        result.ShouldHaveValidationErrorFor(request => request.Priority);
        result.ShouldHaveValidationErrorFor(request => request.AssigneeId);
    }

    [Fact]
    public void UpdateTaskAcceptsValidPayload()
    {
        var result = _updateTask.TestValidate(
            new UpdateTaskItemRequest(
                "Task",
                "Description",
                TaskItemStatus.InProgress,
                TaskPriority.High,
                Guid.CreateVersion7(),
                new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero)));

        result.ShouldNotHaveAnyValidationErrors();
    }
}
