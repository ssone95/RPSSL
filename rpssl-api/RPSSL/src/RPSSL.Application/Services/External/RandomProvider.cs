using RPSSL.Infrastructure.Abstractions.External;

namespace RPSSL.Application.Services.External;

public class RandomProvider : IRandomProvider
{
    public Task<int> Next(int minValue, int maxValue, bool inclusive = true, CancellationToken ct = default)
    {
        var random = new Random();
        var value = random.Next(minValue, maxValue);
        return Task.FromResult(value);
    }
}