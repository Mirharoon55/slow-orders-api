using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SlowOrders.Api;

/// <summary>Counts the SQL commands of one request. An N+1 is invisible in the code but obvious in this number.</summary>
public class QueryCounter : DbCommandInterceptor
{
    public int Count { get; private set; }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
    {
        Count++;
        return base.ReaderExecutingAsync(command, eventData, result, ct);
    }
}
