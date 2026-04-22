using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Enums;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Services.Users;

public class UserFacadeService(
    ICurrentUserContext currentUser,
    IUserRepository userRepository,
    IPlayerRepository playerRepository,
    IPlayerProfileService playerProfileService,
    IGameParticipantRepository participantRepository) : IUserFacadeService
{
    public async Task<MeDto> GetMeAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var player = await playerRepository.GetByUserIdAsync(userId, cancellationToken);

        ActiveGameDto? activeGameDto = null;
        if (player is not null)
        {
            var game = await participantRepository.GetActiveGameForPlayerAsync(player.Id, cancellationToken);
            if (game is not null)
            {
                activeGameDto = new ActiveGameDto(
                    game.Guid,
                    (GameMode)game.GameMode,
                    ((GameStatus)game.Status).ToString(),
                    game.TotalRounds,
                    game.StartedAt);
            }
        }

        var userDto = new UserDto(currentUser.UserGuid, currentUser.Username, currentUser.Email, false);
        var playerDto = player is null ? null : new PlayerDto(player.Guid, player.DisplayName ?? currentUser.Username, currentUser.Email, player.IsSuspended, player.SuspendedUntil);

        return new MeDto(userDto, playerDto, activeGameDto);
    }

    public async Task<PlayerDto> EnsureProfileAsync(CancellationToken cancellationToken)
    {
        var player = await playerProfileService.EnsureProfileAsync(currentUser.UserId, currentUser.Username, cancellationToken);
        return new PlayerDto(player.Guid, player.DisplayName ?? currentUser.Username, currentUser.Email, player.IsSuspended, player.SuspendedUntil);
    }

    public async Task<PlayerDto> UpdateDisplayNameAsync(string displayName, CancellationToken cancellationToken)
    {
        var player = await playerRepository.GetByUserIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new NotFoundException("player_not_found");
        var updated = await playerRepository.UpdateDisplayNameAsync(player.Id, displayName, cancellationToken);
        return new PlayerDto(updated.Guid, updated.DisplayName, currentUser.Email, updated.IsSuspended, updated.SuspendedUntil);
    }

    public async Task DeactivateCurrentUserAsync(CancellationToken cancellationToken)
        => await userRepository.SetInactiveAsync(currentUser.UserId, true, cancellationToken);

    public async Task ReactivateCurrentUserAsync(CancellationToken cancellationToken)
        => await userRepository.SetInactiveAsync(currentUser.UserId, false, cancellationToken);

    public async Task DeactivateCurrentPlayerAsync(CancellationToken cancellationToken)
    {
        var player = await playerRepository.GetByUserIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new NotFoundException("player_not_found");
        await playerRepository.SetInactiveAsync(player.Id, true, cancellationToken);
    }

    public async Task ReactivateCurrentPlayerAsync(CancellationToken cancellationToken)
    {
        var player = await playerRepository.GetByUserIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new NotFoundException("player_not_found");
        await playerRepository.SetInactiveAsync(player.Id, false, cancellationToken);
    }
}
