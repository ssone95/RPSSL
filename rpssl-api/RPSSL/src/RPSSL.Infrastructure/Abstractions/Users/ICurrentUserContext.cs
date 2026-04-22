namespace RPSSL.Infrastructure.Abstractions.Users;

public interface ICurrentUserContext
{
    bool IsAuthenticated { get; }
    int UserId { get; }
    Guid UserGuid { get; }
    string Username { get; }
    string Email { get; }
}

