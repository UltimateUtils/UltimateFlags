using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UltimateFlags.EF.IntegrationTests.Db.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueKeyIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Flags_Key",
                table: "Flags",
                column: "Key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Flags_Key",
                table: "Flags");
        }
    }
}
