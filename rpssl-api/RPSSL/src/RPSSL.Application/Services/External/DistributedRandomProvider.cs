using Microsoft.Extensions.Logging;
using RPSSL.Application.Data.External.RandomProvider;
using RPSSL.Infrastructure.Abstractions.External;
using RPSSL.Infrastructure.Helpers;

namespace RPSSL.Application.Services.External;

public class DistributedRandomProvider(
    HttpClient httpClient, 
    ILogger<DistributedRandomProvider> logger)
    : IRandomProvider
{
    private const string RandomNumberRoute = "random";

    public async Task<int> Next(
        int minValue, 
        int maxValue, 
        bool inclusive = true, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            var randomNumberResult = await httpClient.GetAsync<RandomNumberDto>(
                RandomNumberRoute, 
                cancellationToken);
            if (randomNumberResult == null)
            {
                throw new InvalidOperationException("Remote server returned a null response!");
            }
            
            if (!inclusive 
                && (randomNumberResult.RandomNumber == maxValue 
                    || randomNumberResult.RandomNumber == minValue))
            {
                logger.LogWarning("Remote server returned a number that is on the boundary of the specified range while inclusive is false! Received: {Received}, Expected Range: [{MinValue}, {MaxValue}). Clamping it to be in the expected range.",
                    randomNumberResult.RandomNumber, minValue, maxValue);
                
                return Math.Clamp(randomNumberResult.RandomNumber, minValue, maxValue - 1);
            }
            
            if (randomNumberResult.RandomNumber < minValue || randomNumberResult.RandomNumber > maxValue)
            {
                logger.LogWarning("Remote server returned a number out of the specified range! Received: {Received}, Expected Range: [{MinValue}, {MaxValue}]. Clamping it to be in the expected range.",
                    randomNumberResult.RandomNumber, minValue, maxValue);
                    
                return Math.Clamp(randomNumberResult.RandomNumber, minValue, maxValue);
            }
            
            return randomNumberResult.RandomNumber;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while fetching random number from distributed random provider.");
            throw;
        }
    }
}