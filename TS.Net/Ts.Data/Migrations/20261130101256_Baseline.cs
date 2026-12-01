using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ts.Data.Migrations
{
    /// <summary>
    /// Схема базы TS, как её оставили миграции FluentMigrator старого модуля (последняя — SignalTemplate).
    /// </summary>
    /// <remarks>
    /// На базе, созданной старым модулем, миграция не выполняется, а помечается применённой (<see cref="TsDatabase"/>).
    /// Служебные таблицы платформы (generator, objecttype, propertyset, propertysetprop, propertytype) модулю не нужны и не создаются.
    /// Требует расширение timescaledb и роли ts_collector, ts_viewer — их создаёт init-скрипт базы.
    /// </remarks>
    public partial class Baseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mnemolevel",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<long>(type: "bigint", nullable: true),
                    shortname = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    datefrom = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    dateto = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    externalid = table.Column<int>(type: "integer", nullable: true),
                    mnemocode = table.Column<string>(type: "text", nullable: true),
                    isimmutable = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("mnemolevel_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "opcserver",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    endpoint = table.Column<string>(type: "text", nullable: false),
                    code = table.Column<long>(type: "bigint", nullable: true),
                    shortname = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    datefrom = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    dateto = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    externalid = table.Column<int>(type: "integer", nullable: true),
                    mnemocode = table.Column<string>(type: "text", nullable: true),
                    isimmutable = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("opcserver_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "signalset",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("signalset_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "signaltemplate",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    path = table.Column<string>(type: "text", nullable: false),
                    mnemomask = table.Column<string>(type: "text", nullable: true),
                    namemask = table.Column<string>(type: "text", nullable: true),
                    datatypes = table.Column<string>(type: "text", nullable: true),
                    exclude = table.Column<string>(type: "text", nullable: true),
                    period = table.Column<int>(type: "integer", nullable: false),
                    periodfromnode = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("signaltemplate_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "signalsetpanel",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    signalset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "text", nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    width = table.Column<int>(type: "integer", nullable: false),
                    height = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("signalsetpanel_pk", x => x.id);
                    table.ForeignKey(
                        name: "fk_signalsetpanel_signalset",
                        column: x => x.signalset_id,
                        principalTable: "signalset",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "opcservertemplate",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    opcserver_id = table.Column<Guid>(type: "uuid", nullable: false),
                    template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("opcservertemplate_pk", x => x.id);
                    table.ForeignKey(
                        name: "fk_opcservertemplate_opcserver",
                        column: x => x.opcserver_id,
                        principalTable: "opcserver",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_opcservertemplate_template",
                        column: x => x.template_id,
                        principalTable: "signaltemplate",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "signal",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    opcserver_id = table.Column<Guid>(type: "uuid", nullable: false),
                    address = table.Column<string>(type: "text", nullable: false),
                    period = table.Column<int>(type: "integer", nullable: false),
                    template_id = table.Column<Guid>(type: "uuid", nullable: true),
                    code = table.Column<long>(type: "bigint", nullable: true),
                    shortname = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    datefrom = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    dateto = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    externalid = table.Column<int>(type: "integer", nullable: true),
                    mnemocode = table.Column<string>(type: "text", nullable: true),
                    isimmutable = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("signal_pk", x => x.id);
                    table.ForeignKey(
                        name: "fk_signal_opcserver",
                        column: x => x.opcserver_id,
                        principalTable: "opcserver",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_signal_template",
                        column: x => x.template_id,
                        principalTable: "signaltemplate",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "measurement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    unitcode = table.Column<string>(type: "text", nullable: false),
                    unitname = table.Column<string>(type: "text", nullable: true),
                    operationcode = table.Column<string>(type: "text", nullable: false),
                    operationname = table.Column<string>(type: "text", nullable: true),
                    parametercode = table.Column<string>(type: "text", nullable: false),
                    parametername = table.Column<string>(type: "text", nullable: true),
                    unitmeasure = table.Column<string>(type: "text", nullable: true),
                    calculationmethod = table.Column<int>(type: "integer", nullable: false),
                    signal_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("measurement_pk", x => x.id);
                    table.ForeignKey(
                        name: "fk_measurement_signal",
                        column: x => x.signal_id,
                        principalTable: "signal",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "signalsetitem",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    signalset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    panel_id = table.Column<Guid>(type: "uuid", nullable: true),
                    signal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("signalsetitem_pk", x => x.id);
                    table.ForeignKey(
                        name: "fk_signalsetitem_panel",
                        column: x => x.panel_id,
                        principalTable: "signalsetpanel",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_signalsetitem_signal",
                        column: x => x.signal_id,
                        principalTable: "signal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_signalsetitem_signalset",
                        column: x => x.signalset_id,
                        principalTable: "signalset",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_measurement_signal",
                table: "measurement",
                column: "signal_id");

            migrationBuilder.CreateIndex(
                name: "uk_measurement_codes",
                table: "measurement",
                columns: new[] { "unitcode", "operationcode", "parametercode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uk_mnemolevel_mnemocode",
                table: "mnemolevel",
                column: "mnemocode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_opcservertemplate_template",
                table: "opcservertemplate",
                column: "template_id");

            migrationBuilder.CreateIndex(
                name: "uk_opcservertemplate",
                table: "opcservertemplate",
                columns: new[] { "opcserver_id", "template_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_signal_template",
                table: "signal",
                column: "template_id");

            migrationBuilder.CreateIndex(
                name: "uk_signal_code",
                table: "signal",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uk_signal_mnemocode",
                table: "signal",
                column: "mnemocode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uk_signal_opcserver_address",
                table: "signal",
                columns: new[] { "opcserver_id", "address" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_signalsetitem_panel",
                table: "signalsetitem",
                column: "panel_id");

            migrationBuilder.CreateIndex(
                name: "ix_signalsetitem_signal",
                table: "signalsetitem",
                column: "signal_id");

            migrationBuilder.CreateIndex(
                name: "uk_signalsetitem_signal",
                table: "signalsetitem",
                columns: new[] { "signalset_id", "signal_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_signalsetpanel_signalset",
                table: "signalsetpanel",
                column: "signalset_id");

            // Ряды: пишет Telegraf пачками через COPY, поэтому уникального индекса на точки нет — дубль сломал бы пачку.
            // signal — signal.code: ключ ряда не меняется при смене адреса или мнемокода.
            // Чанк 1 час, сжатие через 2 часа, хранение 30 дней — как на базе старого модуля.
            migrationBuilder.Sql(@"
CREATE TABLE signalvalue (
    time    timestamptz      NOT NULL,
    signal  bigint           NOT NULL,
    value   double precision NOT NULL,
    quality smallint         NULL
);
SELECT create_hypertable('signalvalue', 'time', chunk_time_interval => interval '1 hour');
CREATE INDEX ix_signalvalue_signal_time ON signalvalue (signal, time DESC);

ALTER TABLE signalvalue SET (
    timescaledb.compress,
    timescaledb.compress_segmentby = 'signal',
    timescaledb.compress_orderby = 'time DESC'
);
SELECT add_compression_policy('signalvalue', interval '2 hours');
SELECT add_retention_policy('signalvalue', interval '30 days');");

            // Telegraf пишет ряды; Grafana читает ряды и справочники для дашбордов
            migrationBuilder.Sql(@"
GRANT INSERT ON signalvalue TO ts_collector;
GRANT SELECT ON signalvalue, signal, opcserver, mnemolevel, measurement, signalset, signalsetpanel, signalsetitem TO ts_viewer;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS signalvalue;");

            migrationBuilder.DropTable(
                name: "measurement");

            migrationBuilder.DropTable(
                name: "mnemolevel");

            migrationBuilder.DropTable(
                name: "opcservertemplate");

            migrationBuilder.DropTable(
                name: "signalsetitem");

            migrationBuilder.DropTable(
                name: "signalsetpanel");

            migrationBuilder.DropTable(
                name: "signal");

            migrationBuilder.DropTable(
                name: "signalset");

            migrationBuilder.DropTable(
                name: "opcserver");

            migrationBuilder.DropTable(
                name: "signaltemplate");
        }
    }
}
