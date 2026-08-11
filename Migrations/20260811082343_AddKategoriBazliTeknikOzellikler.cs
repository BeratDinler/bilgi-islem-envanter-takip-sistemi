using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilgiIslemEnvanterV2.Migrations
{
    /// <inheritdoc />
    public partial class AddKategoriBazliTeknikOzellikler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KategoriTeknikOzellikTanimlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KategoriId = table.Column<int>(type: "int", nullable: false),
                    AlanAdi = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    YardimciMetin = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    SiraNo = table.Column<int>(type: "int", nullable: false),
                    ZorunluMu = table.Column<bool>(type: "bit", nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KategoriTeknikOzellikTanimlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KategoriTeknikOzellikTanimlari_Kategoriler_KategoriId",
                        column: x => x.KategoriId,
                        principalTable: "Kategoriler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CihazTeknikOzellikDegerleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CihazId = table.Column<int>(type: "int", nullable: false),
                    KategoriTeknikOzellikTanimiId = table.Column<int>(type: "int", nullable: false),
                    Deger = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    GuncellenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CihazTeknikOzellikDegerleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CihazTeknikOzellikDegerleri_Cihazlar_CihazId",
                        column: x => x.CihazId,
                        principalTable: "Cihazlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CihazTeknikOzellikDegerleri_KategoriTeknikOzellikTanimlari_KategoriTeknikOzellikTanimiId",
                        column: x => x.KategoriTeknikOzellikTanimiId,
                        principalTable: "KategoriTeknikOzellikTanimlari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CihazTeknikOzellikDegerleri_CihazId_KategoriTeknikOzellikTanimiId",
                table: "CihazTeknikOzellikDegerleri",
                columns: new[] { "CihazId", "KategoriTeknikOzellikTanimiId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CihazTeknikOzellikDegerleri_KategoriTeknikOzellikTanimiId",
                table: "CihazTeknikOzellikDegerleri",
                column: "KategoriTeknikOzellikTanimiId");

            migrationBuilder.CreateIndex(
                name: "IX_KategoriTeknikOzellikTanimlari_KategoriId_AlanAdi",
                table: "KategoriTeknikOzellikTanimlari",
                columns: new[] { "KategoriId", "AlanAdi" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CihazTeknikOzellikDegerleri");

            migrationBuilder.DropTable(
                name: "KategoriTeknikOzellikTanimlari");
        }
    }
}
