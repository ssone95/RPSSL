using Microsoft.Extensions.Logging;
using RPSSL.Infrastructure.Abstractions.External;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Game.Choices.DTOs;

namespace RPSSL.Application.Services.Game;

public class RandomChoiceProvider : IRandomChoiceProvider
{
    private readonly IRandomProvider _randomProvider;
    private readonly ILogger<RandomChoiceProvider> _logger;
    
    public RandomChoiceProvider(IRandomProvider randomProvider, ILogger<RandomChoiceProvider> logger)
    {
        _randomProvider = randomProvider;
        _logger = logger;
    }
    
    public async Task<RandomGameChoiceDto> GetRandomChoice(CancellationToken cancellationToken = default)
    {
        try
        {
            var randomNum = await _randomProvider.Next(1, 100, true, cancellationToken);

            // Here we need to map a number from 1 to 100 into a RPSSL choice 1-5 (rock, paper, scissors, spock, lizard).
            var randomChoice = 1 + (randomNum % 5 + 5) % 5;
            
            return RandomGameChoiceDto.FromRandomChoice(randomChoice);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while getting random choice.");
            throw;
        }
    }
}