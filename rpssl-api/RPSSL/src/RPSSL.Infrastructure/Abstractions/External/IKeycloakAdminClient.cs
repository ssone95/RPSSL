namespace RPSSL.Infrastructure.Abstractions.External;

public record KeycloakUserDto(Guid Id, string Username, string? Email, string? FirstName, string? LastName);

public interface IKeycloakAdminClient
{
    Task<KeycloakUserDto?> GetUserAsync(Guid externalId, CancellationToken cancellationToken);
}

