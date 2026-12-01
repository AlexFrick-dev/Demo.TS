using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ts.Data.Migrations
{
    /// <inheritdoc />
    public partial class SignalSetPanelCoordinates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "x",
                table: "signalsetpanel",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "y",
                table: "signalsetpanel",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "x",
                table: "signalsetpanel");

            migrationBuilder.DropColumn(
                name: "y",
                table: "signalsetpanel");
        }
    }
}
