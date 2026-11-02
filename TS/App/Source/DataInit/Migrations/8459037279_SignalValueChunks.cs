namespace Migration
{
    /// <summary>
    /// Чанк рядов — 1 час, сжатие через 2 часа
    /// </summary>
    /// <remarks>
    /// При полной нагрузке стенда (~8 300 значений/с) несжатые сутки — ~40 ГБ. С часовым чанком
    /// несжатыми остаются только последние часы. Новый интервал действует для новых чанков,
    /// уже созданные остаются суточными и сжимаются по новой политике.
    /// </remarks>
    [FluentMigrator.Migration(84590372790000010, "Name = SignalValueChunks; Date = 21.10.2026; Version = 8459037279; AutomaticVersion = 1")]
    public class Migration84590372790000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            Execute.Sql(@"
SELECT set_chunk_time_interval('signalvalue', interval '1 hour');
SELECT remove_compression_policy('signalvalue');
SELECT add_compression_policy('signalvalue', interval '2 hours');");
        }

        public override void Down()
        {
            Execute.Sql(@"
SELECT set_chunk_time_interval('signalvalue', interval '1 day');
SELECT remove_compression_policy('signalvalue');
SELECT add_compression_policy('signalvalue', interval '1 day');");
        }
    }
}
