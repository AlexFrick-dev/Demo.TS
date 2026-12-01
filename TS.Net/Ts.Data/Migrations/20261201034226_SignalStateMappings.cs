using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ts.Data.Migrations
{
    /// <inheritdoc />
    public partial class SignalStateMappings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "state_mappings",
                table: "signal",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "state_mappings",
                table: "signal");
        }
    }
}
