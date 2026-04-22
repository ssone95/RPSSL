using System.Net.Http.Json;
using System.Text.Json.Serialization;
using RPSSL.Infrastructure.Abstractions.External;
using RPSSL.Infrastructure.Models.Configuration;
namespace RPSSL.Application.External;
public class KeycloakAdminClient(HttpClient httpClient, KeycloakAdminOptions options) : IKeycloakAdminClient
{
    private string? _cachedToken;
    private DateTime _tokenExpiresAt = DateTime.MinValue;
    public async Task<KeycloakUserDto?> GetUserAsync(Guid externalId, CancellationToken cancellationToken)
    {
        var token = await GetServiceAccountTokenAsync(cancellationToken);
        
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{options.AdminBaseUrl}/admin/realms/{options.Realm}/users/{externalId}");
        
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        
        using var response = await httpClient.SendAsync(request, cancellationToken);

        switch (response.StatusCode)
        {
            case System.Net.HttpStatusCode.NotFound:
            case System.Net.HttpStatusCode.Forbidden:
                return null;

            default:
            {
                response.EnsureSuccessStatusCode();
                var dto = await response.Content.ReadFromJsonAsync<KeycloakAdminUserResponse>(cancellationToken: cancellationToken);
                return dto is null 
                    ? null 
                    : new KeycloakUserDto(dto.Id, dto.Username, dto.Email, dto.FirstName, dto.LastName);
            }
        }
    }
    
    private async Task<string> GetServiceAccountTokenAsync(CancellationToken cancellationToken)
    {
        if (_cachedToken is not null && DateTime.UtcNow < _tokenExpiresAt)
            return _cachedToken;
        
        using var tokenRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"{options.AdminBaseUrl}/realms/{options.Realm}/protocol/openid-connect/token");
        
        tokenRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = options.AdminClientId,
            ["client_secret"] = options.AdminClientSecret
        });
        
        using var tokenResponse = await httpClient.SendAsync(tokenRequest, cancellationToken);
        tokenResponse.EnsureSuccessStatusCode();
        
        var tokenDto = await tokenResponse.Content.ReadFromJsonAsync<KeycloakTokenResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Keycloak token endpoint returned null.");
        
        _cachedToken = tokenDto.AccessToken;
        _tokenExpiresAt = DateTime.UtcNow.AddSeconds(tokenDto.ExpiresIn - 30);
        
        return _cachedToken;
    }
    
    private record KeycloakAdminUserResponse(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("username")] string Username,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("firstName")] string? FirstName,
        [property: JsonPropertyName("lastName")] string? LastName);
    private record KeycloakTokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
