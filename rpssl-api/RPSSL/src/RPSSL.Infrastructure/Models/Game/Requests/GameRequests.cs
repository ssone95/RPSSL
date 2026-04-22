using FluentValidation;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Models.Common.Requests;

namespace RPSSL.Infrastructure.Models.Game.Requests;

public class CreateMultiplayerRequest : IBaseValidatedRequest
{
    public short ExpectedPlayers { get; set; }
}

public class CreateMultiplayerRequestValidator : AbstractValidator<CreateMultiplayerRequest>
{
    public CreateMultiplayerRequestValidator()
    {
        RuleFor(x => x.ExpectedPlayers)
            .InclusiveBetween((short)3, (short)9)
            .WithMessage("Expected players must be between 3 and 9.");
    }
}

public class SubmitMoveRequest : IBaseValidatedRequest
{
    public Move Move { get; set; }
}

public class SubmitMoveRequestValidator : AbstractValidator<SubmitMoveRequest>
{
    public SubmitMoveRequestValidator()
    {
        RuleFor(x => x.Move)
            .Must(m => m != Move.None && m != Move.Forfeit)
            .WithMessage("Move must be a valid play (Rock, Paper, Scissors, Lizard, or Spock).");
    }
}

public class ResetLeaderboardRequest : IBaseValidatedRequest
{
    public GameMode GameMode { get; set; }
    public string? Reason { get; set; }
}

public class ResetLeaderboardRequestValidator : AbstractValidator<ResetLeaderboardRequest>
{
    public ResetLeaderboardRequestValidator()
    {
        RuleFor(x => x.GameMode)
            .IsInEnum()
            .WithMessage("GameMode must be a valid value (Pve, Pvp, or PvpMultiplayer).");
    }
}

public class BanRequest : IBaseValidatedRequest
{
    public string Reason { get; set; } = string.Empty;
}

public class BanRequestValidator : AbstractValidator<BanRequest>
{
    public BanRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Ban reason is required.");
    }
}

public class SuspendRequest : IBaseValidatedRequest
{
    public DateTime SuspendedUntil { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class SuspendRequestValidator : AbstractValidator<SuspendRequest>
{
    public SuspendRequestValidator()
    {
        RuleFor(x => x.SuspendedUntil)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("SuspendedUntil must be a future date.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Suspension reason is required.");
    }
}

