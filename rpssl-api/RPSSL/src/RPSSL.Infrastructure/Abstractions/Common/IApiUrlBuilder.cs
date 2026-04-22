namespace RPSSL.Infrastructure.Abstractions.Common;

public interface IApiUrlBuilder
{
    string BuildJoinUrl(Guid joinToken);
}

