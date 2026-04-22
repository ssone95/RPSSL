namespace RPSSL.Infrastructure.Models.Configuration;

public class KeycloakAdminOptions
{
    public string AdminClientId { get; set; } = string.Empty;
    public string AdminClientSecret { get; set; } = string.Empty;
    public string AdminBaseUrl { get; set; } = string.Empty;
    public string Realm { get; set; } = "rpsls";
}

