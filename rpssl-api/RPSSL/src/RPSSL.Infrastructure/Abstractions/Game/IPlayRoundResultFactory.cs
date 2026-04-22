using RPSSL.Infrastructure.Models.Game.Gameplay.DTOs;
using RPSSL.Infrastructure.Models.Game.Gameplay.Responses;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IPlayRoundResultFactory
{
    public Task<T> CreateAsync<T>(PlayRoundResultDto resultDto, 
        CancellationToken cancellationToken = default) where T : PlayRoundResponseBase;
}