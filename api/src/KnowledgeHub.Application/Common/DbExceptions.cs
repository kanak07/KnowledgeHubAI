using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.Common;

internal static class DbExceptions
{
    public static bool IsUniqueViolation(DbUpdateException exception)
    {
        var text = exception.InnerException?.Message ?? exception.Message;
        return text.Contains("23505", StringComparison.Ordinal)
            || text.Contains("duplicate key", StringComparison.OrdinalIgnoreCase);
    }
}
