using RPSSL.Infrastructure.Models.Game.Choices.DTOs;

namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IRandomChoiceProvider
{
    Task<RandomGameChoiceDto> GetRandomChoice(CancellationToken cancellationToken = default);
}