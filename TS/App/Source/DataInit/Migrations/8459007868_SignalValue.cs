namespace Migration
{
    /// <summary>
    /// Ряды сигналов: hypertable <c>signalvalue</c>, уникальность сигнала и права ролей агента сбора и Grafana
    /// </summary>
    /// <remarks>
    /// <c>signalvalue</c> не сущность NHibernate — пишет Telegraf, читают модуль TS и Grafana SQL-запросом.
    /// Требует расширение timescaledb и роли <c>ts_collector</c>, <c>ts_viewer</c> — их создаёт init-скрипт базы.
    /// </remarks>
    [FluentMigrator.Migration(84590078680000010, "Name = SignalValue; Date = 21.10.2026; Version = 8459007868; AutomaticVersion = 1")]
    public class Migration84590078680000010 : FluentMigrator.Migration
    {
        public override void Up()
        {
            // signal — signal.code: ключ ряда не меняется при смене адреса или мнемокода.
            // Уникального индекса на точки нет: агент пишет пачками через COPY, дубль сломал бы всю пачку.
            Execute.Sql(@"
CREATE TABLE signalvalue (
    time    timestamptz      NOT NULL,
    signal  bigint           NOT NULL,
    value   double precision NOT NULL,
    quality smallint         NULL
);
SELECT create_hypertable('signalvalue', 'time', chunk_time_interval => interval '1 day');
CREATE INDEX ix_signalvalue_signal_time ON signalvalue (signal, time DESC);

ALTER TABLE signalvalue SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'signal',
    timescaledb.compress_orderby = 'time DESC'
);
SELECT add_compression_policy('signalvalue', interval '1 day');
SELECT add_retention_policy('signalvalue', interval '30 days');");

            // Уникальность справочника сигналов — в базе, а не только в контроллере
            Execute.Sql(@"
CREATE UNIQUE INDEX uk_signal_code ON signal (code);
CREATE UNIQUE INDEX uk_signal_mnemocode ON signal (mnemocode);
CREATE UNIQUE INDEX uk_signal_opcserver_address ON signal (opcserver_id, address);

GRANT INSERT ON signalvalue TO ts_collector;
GRANT SELECT ON signalvalue, signal, opcserver TO ts_viewer;");
        }

        public override void Down()
        {
            Execute.Sql(@"
DROP INDEX IF EXISTS uk_signal_opcserver_address;
DROP INDEX IF EXISTS uk_signal_mnemocode;
DROP INDEX IF EXISTS uk_signal_code;
DROP TABLE IF EXISTS signalvalue;");
        }
    }
}
