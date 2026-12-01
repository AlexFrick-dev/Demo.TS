using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using Ts.Data.Migrations;

namespace Ts.Data;

/// <summary>
/// Приведение схемы базы TS к модели при старте модуля.
/// </summary>
public static class TsDatabase
{
    /// <summary>
    /// Накатывает миграции. База, созданная старым модулем (таблицы есть, истории EF нет),
    /// сначала получает отметку о базовой миграции: её схема там уже есть.
    /// </summary>
    public static async Task MigrateAsync(TsDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        var history = db.GetService<IHistoryRepository>();
        string baselineId = db.GetService<IMigrationsAssembly>().Migrations
            .Single(x => x.Value == typeof(Baseline)).Key;

        // IHistoryRepository.ExistsAsync здесь не годится: на базе без истории EF отвечает true
        bool historyExists = await TableExistsAsync(db, HistoryRepository.DefaultTableName, cancellationToken);
        if (!historyExists && await TableExistsAsync(db, "signal", cancellationToken))
        {
            logger.LogInformation("База создана старым модулем TS: базовая миграция {Migration} помечается применённой", baselineId);
            await db.Database.ExecuteSqlRawAsync(history.GetCreateIfNotExistsScript(), cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                history.GetInsertScript(new HistoryRow(baselineId, ProductInfo.GetVersion())), cancellationToken);
        }

        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count == 0)
            return;

        logger.LogInformation("Миграции базы TS: {Migrations}", string.Join(", ", pending));
        await db.Database.MigrateAsync(cancellationToken);
    }

    private static async Task<bool> TableExistsAsync(TsDbContext db, string table, CancellationToken cancellationToken)
    {
        return await db.Database
            .SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = current_schema() AND table_name = {table}) AS \"Value\"")
            .SingleAsync(cancellationToken);
    }
}
