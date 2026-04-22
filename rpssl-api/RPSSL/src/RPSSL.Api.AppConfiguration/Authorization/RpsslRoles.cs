namespace RPSSL.Api.AppConfiguration.Authorization;

/// <summary>
/// Realm roles defined in Keycloak realm `rpsls`. Sourced from the access token's
/// <c>realm_access.roles</c> claim and projected into ClaimTypes.Role at auth time.
/// </summary>
public static class RpsslRoles
{
    public const string User = "rpsls-user";
    public const string Admin = "rpsls-admin";
}

/// <summary>
/// Authorization policy names used by [Authorize(Policy = ...)] attributes.
/// </summary>
public static class RpsslPolicies
{
    public const string RequireUser = "RequireRpsslUser";
    public const string RequireAdmin = "RequireRpsslAdmin";
}
