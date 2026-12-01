using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ts.Data.Migrations
{
    /// <summary>
    /// Хранение рядов — 2 дня вместо 30.
    /// </summary>
    /// <remarks>
    /// Стенд работает непрерывно, сжатые ряды — несколько ГБ в сутки; на диске должно оставаться не больше 5–10 ГБ.
    /// Фоновое задание удаляет чанки старше срока целиком, место освобождается сразу.
    /// </remarks>
    public partial class SignalValueRetention : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
SELECT remove_retention_policy('signalvalue');
SELECT add_retention_policy('signalvalue', interval '2 days');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
SELECT remove_retention_policy('signalvalue');
SELECT add_retention_policy('signalvalue', interval '30 days');");
        }
    }
}
