using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VyshMarket.Payments.Migrations
{
    /// <inheritdoc />
    public partial class FixCreatedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CreareAt",
                table: "Accounts",
                newName: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Accounts",
                newName: "CreareAt");
        }
    }
}
