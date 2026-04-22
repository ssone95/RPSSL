namespace RPSSL.Api.AppConfiguration.Authentication;

public class KeycloakConfiguration
{
    public const string SectionName = "Keycloak";

    public string Authority { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public bool RequireHttpsMetadata { get; set; } = true;
    public string? MetadataAddress { get; set; }
    public int ClockSkewSeconds { get; set; } = 30;
    public string[] ValidIssuers { get; set; } = [];
    public string AdminClientId { get; set; } = string.Empty;
    public string AdminClientSecret { get; set; } = string.Empty;
    public string AdminBaseUrl { get; set; } = string.Empty;
}

