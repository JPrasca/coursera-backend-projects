using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace WarehouseX.App.Data;

/// <summary>
/// Interceptor de EF Core para contabilizar las sentencias SQL ejecutadas contra la base de datos.
/// </summary>
public sealed class QueryCountInterceptor : DbCommandInterceptor
{
    private int _executedCommands;

    public int ExecutedCommands => Volatile.Read(ref _executedCommands);

    public void Reset() => Interlocked.Exchange(ref _executedCommands, 0);

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        Interlocked.Increment(ref _executedCommands);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _executedCommands);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        Interlocked.Increment(ref _executedCommands);
        return base.NonQueryExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _executedCommands);
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }
}
