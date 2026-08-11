using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilgiIslemEnvanterV2.Migrations
{
    /// <inheritdoc />
    public partial class AddKategoriCihazIliskiKurallari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AnaCihazOlabilirMi",
                table: "Kategoriler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "UstCihazaBaglanabilirMi",
                table: "Kategoriler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                "UPDATE Kategoriler SET AnaCihazOlabilirMi = 1 WHERE KodOnEki IN ('KSA', 'SNC')");

            migrationBuilder.Sql(
                "UPDATE Kategoriler SET UstCihazaBaglanabilirMi = 1 WHERE KodOnEki IN ('RAM', 'DSK', 'GPU')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnaCihazOlabilirMi",
                table: "Kategoriler");

            migrationBuilder.DropColumn(
                name: "UstCihazaBaglanabilirMi",
                table: "Kategoriler");
        }
    }
}
