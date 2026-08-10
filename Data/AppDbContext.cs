using BilgiIslemEnvanterV2.Models;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Cihaz> Cihazlar { get; set; }

    public DbSet<Kategori> Kategoriler { get; set; }

    public DbSet<Kullanici> Kullanicilar { get; set; }

    public DbSet<IslemKaydi> IslemKayitlari { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Kullanici>(entity =>
        {
            entity.HasIndex(k => k.KullaniciAdi).IsUnique();
            entity.Property(k => k.Rol).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Kategori>(entity =>
        {
            entity.HasIndex(k => k.Ad).IsUnique();
            entity.HasIndex(k => k.KodOnEki).IsUnique();
        });

        modelBuilder.Entity<Cihaz>(entity =>
        {
            entity.HasIndex(c => c.CihazKodu).IsUnique();
            entity.Property(c => c.Durum).HasConversion<string>().HasMaxLength(20);

            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Cihazlar_GarantiBilgisi",
                    "([GarantiVarMi] = CAST(1 AS bit) AND [GarantiBitisTarihi] IS NOT NULL) OR ([GarantiVarMi] = CAST(0 AS bit) AND [GarantiBitisTarihi] IS NULL)");
            });

            entity.HasOne(c => c.Kategori)
                .WithMany(k => k.Cihazlar)
                .HasForeignKey(c => c.KategoriId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.EkleyenKullanici)
                .WithMany(k => k.EkledigiCihazlar)
                .HasForeignKey(c => c.EkleyenKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.UstCihaz)
                .WithMany(c => c.AltCihazlar)
                .HasForeignKey(c => c.UstCihazId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<IslemKaydi>(entity =>
        {
            entity.Property(i => i.IslemTipi).HasConversion<string>().HasMaxLength(30);

            entity.HasOne(i => i.Cihaz)
                .WithMany(c => c.IslemKayitlari)
                .HasForeignKey(i => i.CihazId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.IslemYapanKullanici)
                .WithMany(k => k.IslemKayitlari)
                .HasForeignKey(i => i.IslemYapanKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
