using EasyScale.Api.DTOs.Requests;
using FluentValidation;

namespace EasyScale.Api.Validators;

public sealed class CreateTaskItemRequestValidator : AbstractValidator<CreateTaskItemRequest>
{
    public CreateTaskItemRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Description)
            .MaximumLength(4000);

        RuleFor(request => request.Priority)
            .IsInEnum();

        RuleFor(request => request.AssigneeId!.Value)
            .NotEmpty()
            .When(request => request.AssigneeId.HasValue)
            .OverridePropertyName("AssigneeId");
    }
}

public sealed class UpdateTaskItemRequestValidator : AbstractValidator<UpdateTaskItemRequest>
{
    public UpdateTaskItemRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Description)
            .MaximumLength(4000);

        RuleFor(request => request.Status)
            .IsInEnum();

        RuleFor(request => request.Priority)
            .IsInEnum();

        RuleFor(request => request.AssigneeId!.Value)
            .NotEmpty()
            .When(request => request.AssigneeId.HasValue)
            .OverridePropertyName("AssigneeId");
    }
}
