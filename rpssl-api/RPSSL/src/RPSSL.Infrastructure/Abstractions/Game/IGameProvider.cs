using RPSSL.Infrastructure.Models.Game.Choices.Responses;
using RPSSL.Infrastructure.Models.Game.Gameplay.Requests;
using RPSSL.Infrastructure.Models.Game.Gameplay.Responses;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IGameProvider
{
    public Task<GetChoicesResponse> GetChoicesAsync(CancellationToken cancellationToken = default);
    public Task<GetRandomChoiceResponse> GetChoiceAsync(CancellationToken cancellationToken = default);
    public Task<PlayRoundResponseBase> PlayRound(PlayRoundRequestBase request, CancellationToken cancellationToken = default);

    Task<PlayRoundResponseSimple> PlayRoundSimpleAsync(PlayRoundRequestSimple request,
        CancellationToken cancellationToken = default);
}