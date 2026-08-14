using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilgiIslemEnvanterV2.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceIslemSonucWithDurumGecisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Sonuc",
                table: "IslemKayitlari");

            migrationBuilder.AddColumn<string>(
                name: "OncekiDurum",
                table: "IslemKayitlari",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SonrakiDurum",
                table: "IslemKayitlari",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OncekiDurum",
                table: "IslemKayitlari");

            migrationBuilder.DropColumn(
                name: "SonrakiDurum",
                table: "IslemKayitlari");

            migrationBuilder.AddColumn<string>(
                name: "Sonuc",
                table: "IslemKayitlari",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }
    }
}
