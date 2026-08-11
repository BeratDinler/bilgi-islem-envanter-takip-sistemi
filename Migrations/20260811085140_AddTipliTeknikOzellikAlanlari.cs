using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilgiIslemEnvanterV2.Migrations
{
    /// <inheritdoc />
    public partial class AddTipliTeknikOzellikAlanlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AlanTipi",
                table: "KategoriTeknikOzellikTanimlari",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Metin");

            migrationBuilder.AddColumn<string>(
                name: "Birim",
                table: "KategoriTeknikOzellikTanimlari",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "KategoriTeknikOzellikSecenekleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KategoriTeknikOzellikTanimiId = table.Column<int>(type: "int", nullable: false),
                    Deger = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SiraNo = table.Column<int>(type: "int", nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KategoriTeknikOzellikSecenekleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KategoriTeknikOzellikSecenekleri_KategoriTeknikOzellikTanimlari_KategoriTeknikOzellikTanimiId",
                        column: x => x.KategoriTeknikOzellikTanimiId,
                        principalTable: "KategoriTeknikOzellikTanimlari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KategoriTeknikOzellikSecenekleri_KategoriTeknikOzellikTanimiId_Deger",
                table: "KategoriTeknikOzellikSecenekleri",
                columns: new[] { "KategoriTeknikOzellikTanimiId", "Deger" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KategoriTeknikOzellikSecenekleri");

            migrationBuilder.DropColumn(
                name: "AlanTipi",
                table: "KategoriTeknikOzellikTanimlari");

            migrationBuilder.DropColumn(
                name: "Birim",
                table: "KategoriTeknikOzellikTanimlari");
        }
    }
}
