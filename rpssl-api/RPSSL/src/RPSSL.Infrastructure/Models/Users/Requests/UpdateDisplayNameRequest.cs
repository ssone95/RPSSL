using FluentValidation;
using RPSSL.Infrastructure.Models.Common.Requests;

namespace RPSSL.Infrastructure.Models.Users.Requests;

public class UpdateDisplayNameRequest : IBaseValidatedRequest
{
    public string DisplayName { get; set; } = null!;
}

public class UpdateDisplayNameRequestValidator : AbstractValidator<UpdateDisplayNameRequest>
{
    public UpdateDisplayNameRequestValidator()
    {
        RuleFor(x => x.DisplayName)
            .NotEmpty()
                .WithMessage("Display name must not be empty.")
            .MinimumLength(2)
                .WithMessage("Display name must be at least 2 characters.")
            .MaximumLength(64)
                .WithMessage("Display name must not exceed 64 characters.");
    }
}

