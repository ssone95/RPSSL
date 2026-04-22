namespace RPSSL.Infrastructure.Abstractions.External;

public interface IRandomProvider
{
    public Task<int> Next(int minValue, int maxValue, bool inclusive, CancellationToken ct = default);
}