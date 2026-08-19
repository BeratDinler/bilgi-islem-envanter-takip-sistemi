using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilgiIslemEnvanterV2.Migrations
{
    /// <inheritdoc />
    public partial class AddIslemTalepleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IslemTalepleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CihazId = table.Column<int>(type: "int", nullable: false),
                    TalepEdenKullaniciId = table.Column<int>(type: "int", nullable: false),
                    IslemTipi = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CihazDurumunuGuncelle = table.Column<bool>(type: "bit", nullable: false),
                    TalepEdilenDurum = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Durum = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TalepTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KararVerenKullaniciId = table.Column<int>(type: "int", nullable: true),
                    KararTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KararNotu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OlusanIslemKaydiId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IslemTalepleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IslemTalepleri_Cihazlar_CihazId",
                        column: x => x.CihazId,
                        principalTable: "Cihazlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IslemTalepleri_IslemKayitlari_OlusanIslemKaydiId",
                        column: x => x.OlusanIslemKaydiId,
                        principalTable: "IslemKayitlari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IslemTalepleri_Kullanicilar_KararVerenKullaniciId",
                        column: x => x.KararVerenKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IslemTalepleri_Kullanicilar_TalepEdenKullaniciId",
                        column: x => x.TalepEdenKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IslemTalepleri_CihazId",
                table: "IslemTalepleri",
                column: "CihazId");

            migrationBuilder.CreateIndex(
                name: "IX_IslemTalepleri_KararVerenKullaniciId",
                table: "IslemTalepleri",
                column: "KararVerenKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_IslemTalepleri_OlusanIslemKaydiId",
                table: "IslemTalepleri",
                column: "OlusanIslemKaydiId");

            migrationBuilder.CreateIndex(
                name: "IX_IslemTalepleri_TalepEdenKullaniciId",
                table: "IslemTalepleri",
                column: "TalepEdenKullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IslemTalepleri");
        }
    }
}
