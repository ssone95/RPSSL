using RPSSL.Core.Entities.Users;

namespace RPSSL.Infrastructure.Abstractions.Users;

public interface ICurrentUserContextSetter
{
    void Set(UserEntity user);
}

