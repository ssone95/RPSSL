using Npgsql;
using RPSSL.Core.Exceptions;

namespace RPSSL.Application.Data.Database;

internal static class PostgresErrorMapper
{
    private const string UniqueViolationState = "23505";

    internal static Exception Map(PostgresException ex, string uniqueViolationCode)
        => ex.SqlState == UniqueViolationState
            ? new ConflictException(uniqueViolationCode, ex.Message)
            : ex;
}
