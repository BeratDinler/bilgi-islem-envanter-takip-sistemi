using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BilgiIslemEnvanterV2.Migrations
{
    /// <inheritdoc />
    public partial class RenameIslemTipiValues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE IslemKayitlari SET IslemTipi = N'ArizaKaydi' WHERE IslemTipi = N'Ariza';
                UPDATE IslemKayitlari SET IslemTipi = N'PeriyodikBakim' WHERE IslemTipi IN (N'Bakim', N'Kontrol');
                UPDATE IslemKayitlari SET IslemTipi = N'ParcaDegisimiYukseltme' WHERE IslemTipi = N'ParcaDegisimi';
                UPDATE IslemKayitlari SET IslemTipi = N'FormatYazilimKurulumu' WHERE IslemTipi = N'YazilimKurulumu';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE IslemKayitlari SET IslemTipi = N'Ariza' WHERE IslemTipi = N'ArizaKaydi';
                UPDATE IslemKayitlari SET IslemTipi = N'Bakim' WHERE IslemTipi = N'PeriyodikBakim';
                UPDATE IslemKayitlari SET IslemTipi = N'ParcaDegisimi' WHERE IslemTipi = N'ParcaDegisimiYukseltme';
                UPDATE IslemKayitlari SET IslemTipi = N'YazilimKurulumu' WHERE IslemTipi = N'FormatYazilimKurulumu';
                """);
        }
    }
}
