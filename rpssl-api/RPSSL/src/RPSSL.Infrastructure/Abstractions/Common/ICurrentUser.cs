namespace RPSSL.Infrastructure.Abstractions.Common;

public interface ICurrentUser
{
    Guid Sub { get; }
    string Username { get; }
    string? Email { get; }
}

