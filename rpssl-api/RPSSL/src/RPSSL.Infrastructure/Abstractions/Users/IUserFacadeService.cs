using RPSSL.Core.DTOs.Game;

namespace RPSSL.Infrastructure.Abstractions.Users;

public interface IUserFacadeService
{
    Task<MeDto> GetMeAsync(CancellationToken cancellationToken);
    Task<PlayerDto> EnsureProfileAsync(CancellationToken cancellationToken);
    Task<PlayerDto> UpdateDisplayNameAsync(string displayName, CancellationToken cancellationToken);
    Task DeactivateCurrentUserAsync(CancellationToken cancellationToken);
    Task ReactivateCurrentUserAsync(CancellationToken cancellationToken);
    Task DeactivateCurrentPlayerAsync(CancellationToken cancellationToken);
    Task ReactivateCurrentPlayerAsync(CancellationToken cancellationToken);
}

