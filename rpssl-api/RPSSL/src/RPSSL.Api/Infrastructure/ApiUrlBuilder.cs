using RPSSL.Infrastructure.Abstractions.Common;

namespace RPSSL.Api.Infrastructure;

public class ApiUrlBuilder(IHttpContextAccessor httpContextAccessor) : IApiUrlBuilder
{
    public string BuildJoinUrl(Guid joinToken)
    {
        var request = httpContextAccessor.HttpContext!.Request;
        return $"{request.Scheme}://{request.Host}/v2/games/join/{joinToken}";
    }
}

