using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace VisionBoard.Api.Data;

public static class DbErrors
{
    /// <summary>True when a unique index stopped a write that raced past an earlier check.</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
