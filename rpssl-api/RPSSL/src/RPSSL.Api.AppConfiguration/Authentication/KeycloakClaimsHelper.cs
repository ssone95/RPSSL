using System.Security.Claims;
using System.Text.Json;

namespace RPSSL.Api.AppConfiguration.Authentication;

/// <summary>
/// Keycloak emits realm roles inside a nested <c>realm_access</c> JSON object on the
/// access token rather than as flat <c>role</c> claims, so the default JwtBearer mapping
/// does not surface them as <see cref="ClaimTypes.Role"/>. This helper flattens
/// <c>realm_access.roles</c> (and optionally <c>resource_access.{client}.roles</c>)
/// into role claims so [Authorize(Roles = ...)] and role-based policies just work.
/// </summary>
internal static class KeycloakClaimsHelper
{
    public static void MapKeycloakRoles(ClaimsIdentity identity, string? resourceClientId)
    {
        var realmAccess = identity.FindFirst("realm_access")?.Value;
        if (!string.IsNullOrWhiteSpace(realmAccess))
        {
            foreach (var role in ExtractRoles(realmAccess))
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, role));
            }
        }

        if (string.IsNullOrWhiteSpace(resourceClientId)) return;

        var resourceAccess = identity.FindFirst("resource_access")?.Value;
        if (string.IsNullOrWhiteSpace(resourceAccess)) return;

        foreach (var role in ExtractResourceRoles(resourceAccess, resourceClientId))
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
        }
    }

    private static IEnumerable<string> ExtractRoles(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("roles", out var rolesElement) &&
            rolesElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var role in rolesElement.EnumerateArray())
            {
                var value = role.GetString();
                if (!string.IsNullOrWhiteSpace(value)) yield return value;
            }
        }
    }

    private static IEnumerable<string> ExtractResourceRoles(string json, string clientId)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty(clientId, out var clientElement)) yield break;
        if (!clientElement.TryGetProperty("roles", out var rolesElement)) yield break;
        if (rolesElement.ValueKind != JsonValueKind.Array) yield break;

        foreach (var role in rolesElement.EnumerateArray())
        {
            var value = role.GetString();
            if (!string.IsNullOrWhiteSpace(value)) yield return value;
        }
    }
}
