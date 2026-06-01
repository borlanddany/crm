using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CRM.Persistence.Diagnostics;

public class SlowQueryInterceptor(ILogger<SlowQueryInterceptor> logger, TimeSpan threshold) : DbCommandInterceptor
{
    private static readonly TimeSpan DefaultThreshold = TimeSpan.FromMilliseconds(500);

    public SlowQueryInterceptor(ILogger<SlowQueryInterceptor> logger)
        : this(logger, DefaultThreshold) { }

    public override DbDataReader ReaderExecuted(
        DbCommand command, CommandExecutedEventData data, DbDataReader result)
    {
        LogIfSlow(command, data.Duration);
        return result;
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command, CommandExecutedEventData data, DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        LogIfSlow(command, data.Duration);
        return new ValueTask<DbDataReader>(result);
    }

    public override int NonQueryExecuted(
        DbCommand command, CommandExecutedEventData data, int result)
    {
        LogIfSlow(command, data.Duration);
        return result;
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command, CommandExecutedEventData data, int result,
        CancellationToken cancellationToken = default)
    {
        LogIfSlow(command, data.Duration);
        return new ValueTask<int>(result);
    }

    private void LogIfSlow(DbCommand command, TimeSpan duration)
    {
        if (duration < threshold) return;

        logger.LogWarning(
            "Slow SQL query ({Duration}ms):{NewLine}{Sql}",
            (int)duration.TotalMilliseconds,
            Environment.NewLine,
            command.CommandText);
    }
}
