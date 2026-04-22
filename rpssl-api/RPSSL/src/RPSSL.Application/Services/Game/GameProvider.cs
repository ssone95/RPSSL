using System.Net;
using Microsoft.Extensions.Logging;
using RPSSL.Core.Enums;
using RPSSL.Core.Game.Players;
using RPSSL.Core.Game.Rules;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Game.Choices.DTOs;
using RPSSL.Infrastructure.Models.Game.Choices.Responses;
using RPSSL.Infrastructure.Models.Game.Gameplay.DTOs;
using RPSSL.Infrastructure.Models.Game.Gameplay.Requests;
using RPSSL.Infrastructure.Models.Game.Gameplay.Responses;

namespace RPSSL.Application.Services.Game;

public class GameProvider(
    MoveProcessingEngine moveEngine,
    IRandomChoiceProvider randomChoiceProvider,
    ILogger<GameProvider> logger) : IGameProvider
{
    public Task<GetChoicesResponse> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        var choiceDtos = Enumerable
            .Range(1, 5)
            .Select(ChoiceDto.FromChoiceId)
            .ToList();

        var response = GetChoicesResponse.Create(true, choices: choiceDtos);
        return Task.FromResult(response);
    }

    public async Task<GetRandomChoiceResponse> GetChoiceAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var randomProviderResult = await randomChoiceProvider
                .GetRandomChoice(cancellationToken);

            var randomChoiceDto = ChoiceDto.FromChoiceId(randomProviderResult.Id);

            return GetRandomChoiceResponse.Create(
                true,
                choice: randomChoiceDto);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while retrieving a random choice.");
            var response = GetRandomChoiceResponse.Create(
                false,
                message: "An error occurred while retrieving a random choice.",
                choice: null,
                statusCode: HttpStatusCode.BadRequest);

            return response;
        }
    }

    public async Task<PlayRoundResponseSimple> PlayRoundSimpleAsync(PlayRoundRequestSimple request,
        CancellationToken cancellationToken = default)
    {
        var response = await PlaySimpleRound(request, cancellationToken);
        return response;
    }

    public async Task<PlayRoundResponseBase> PlayRound(PlayRoundRequestBase request, CancellationToken cancellationToken = default)
    {
        var response = request switch
        {
            not null when request is PlayRoundRequestSimple simpleRound
                => await PlaySimpleRound(simpleRound, cancellationToken),
            _ => PlayRoundResponseSimple.Failure(
                HttpStatusCode.BadRequest,
                $"Invalid or unimplemented request type. {request!.GetType().Name}")
        };

        return response;
    }

    private async Task<PlayRoundResponseSimple> PlaySimpleRound(PlayRoundRequestSimple request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!Enum.IsDefined(typeof(Move), request.PlayerChoice))
            {
                throw new ArgumentException("Invalid player choice.");
            }

            var computerChoiceResult = await randomChoiceProvider.GetRandomChoice(cancellationToken);
            if (!Enum.IsDefined(typeof(Move), computerChoiceResult.Id))
            {
                throw new ArgumentException("Invalid computer choice.");
            }

            var playerChoice = (Move)request.PlayerChoice;
            var computerChoice = (Move)computerChoiceResult.Id;

            var playerMove = new PlayerMove(Guid.NewGuid(), playerChoice);
            var computerMove = new PlayerMove(Guid.Empty, computerChoice);
            var movePair = new PlayerMovePair(gameId: Guid.Empty, roundId: Guid.Empty, playerMove, computerMove);

            var moveResult = moveEngine.PlayMove(movePair);

            return PlayRoundResponseSimple.Success(new PlaySimplePveRoundResultDto()
            {
                ComputerChoice = computerChoiceResult.Id,
                PlayerChoice = request.PlayerChoice,
                Result = moveResult.Result switch
                {
                    RoundResults.Win => "win",
                    RoundResults.Loss => "lose",
                    RoundResults.Draw => "tie",
                    _ => throw new InvalidOperationException("Unexpected move result.")
                }
            });
        }
        catch (ArgumentException ex)
        {
            logger.LogError(ex, "An error occurred while playing a simple round. Message: {Message}", ex.Message);
            return PlayRoundResponseSimple.Failure(HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while playing a round.");
            return PlayRoundResponseSimple.Failure(HttpStatusCode.InternalServerError, ex.Message);
        }
    }
}