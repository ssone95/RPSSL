using FluentValidation;
using RPSSL.Core.Common;
using RPSSL.Infrastructure.Models.Common.Requests;

namespace RPSSL.Infrastructure.Models.Users.Requests;

public class RegisterUserRequest : IBaseValidatedRequest
{
    public string Username { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string ConfirmPassword { get; set; } = null!;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}

public class RegisterUserRequestValidator : AbstractValidator<RegisterUserRequest>
{
    public RegisterUserRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Continue;
        RuleFor(x => x.Email)
            .NotEmpty()
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.RequiredEmail)
            .EmailAddress()
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.InvalidEmail)
            .MustAsync((email, cancellation) => Task.FromResult(true))
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.EmailTaken);

        RuleFor(x => x.Password)
            .NotEmpty()
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.RequiredPassword)
            .MinimumLength(6)
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.PasswordTooShort);
        
        RuleFor(x => x.Username)
            .NotEmpty()
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.UsernameRequired)
            .MinimumLength(6)
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.UsernameTooShort)
            .MaximumLength(32)
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.UsernameTooLong)
            .MustAsync((username, cancellation) => Task.FromResult(true))
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.UsernameTaken);
        
        RuleFor(x => x.ConfirmPassword)
            .NotEmpty()
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.RequiredPassword)
            .DependentRules(() =>
            {
                RuleFor(x => x)
                    .Must(x => string.Equals(x.Password, x.ConfirmPassword, StringComparison.Ordinal))
                        .WithMessage("Confirm Password must match Password.")
                        .WithErrorCode(Constants.ValidationErrorCodes.Registration.ConfirmPasswordNotEqualToPassword)
                    .OverridePropertyName(nameof(RegisterUserRequest.ConfirmPassword));
            });
        
        RuleFor(x => x.FirstName)
            .MaximumLength(50)
                .When(x => !string.IsNullOrEmpty(x.FirstName))
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.FirstNameTooLong)
            .MinimumLength(2)
                .When(x => !string.IsNullOrEmpty(x.FirstName))
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.FirstNameTooShort);
        
        RuleFor(x => x.LastName)
            .MaximumLength(50)
                .When(x => !string.IsNullOrEmpty(x.LastName))
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.LastNameTooLong)
            .MinimumLength(2)
                .When(x => !string.IsNullOrEmpty(x.LastName))
                .WithErrorCode(Constants.ValidationErrorCodes.Registration.LastNameTooShort);
            
    }
}