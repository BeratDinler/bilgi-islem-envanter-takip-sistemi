using BilgiIslemEnvanterV2.Models;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // DbSet alanları Entity Framework'e hangi sınıfların tabloya dönüşeceğini söyler.
    public DbSet<Cihaz> Cihazlar { get; set; }

    public DbSet<Kategori> Kategoriler { get; set; }

    public DbSet<Kullanici> Kullanicilar { get; set; }

    public DbSet<IslemKaydi> IslemKayitlari { get; set; }

    public DbSet<IslemTalebi> IslemTalepleri { get; set; }

    public DbSet<KategoriTeknikOzellikTanimi> KategoriTeknikOzellikTanimlari { get; set; }

    public DbSet<CihazTeknikOzellikDegeri> CihazTeknikOzellikDegerleri { get; set; }

    public DbSet<KategoriTeknikOzellikSecenegi> KategoriTeknikOzellikSecenekleri { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Kullanici>(entity =>
        {
            // Aynı kullanıcı adıyla iki hesap açılmasını engelliyorum.
            entity.HasIndex(k => k.KullaniciAdi).IsUnique();
            entity.Property(k => k.Rol).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Kategori>(entity =>
        {
            // Kategori adı ve kod ön eki benzersiz olmalı.
            // Aksi halde cihaz kodu üretirken aynı ön ek karışıklık çıkarabilir.
            entity.HasIndex(k => k.Ad).IsUnique();
            entity.HasIndex(k => k.KodOnEki).IsUnique();
            entity.Property(k => k.AnaCihazOlabilirMi).HasDefaultValue(false);
            entity.Property(k => k.UstCihazaBaglanabilirMi).HasDefaultValue(false);
        });

        modelBuilder.Entity<Cihaz>(entity =>
        {
            // Cihaz kodu gerçek hayatta etikete basılacağı için tekil olmalı.
            entity.HasIndex(c => c.CihazKodu).IsUnique();
            entity.Property(c => c.Durum).HasConversion<string>().HasMaxLength(20);

            entity.ToTable(table =>
            {
                // Garanti yoksa tarih tutulmamalı, garanti varsa tarih boş bırakılmamalı.
                // Bu kuralı sadece formda değil veritabanında da garanti altına alıyorum.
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
            entity.Property(i => i.OncekiDurum).HasConversion<string>().HasMaxLength(20);
            entity.Property(i => i.SonrakiDurum).HasConversion<string>().HasMaxLength(20);

            // İşlem kayıtları silinince cihazın ya da kullanıcının yanlışlıkla silinmesini istemiyorum.
            // Bu yüzden ilişkilerde silme davranışını Restrict olarak belirledim.
            entity.HasOne(i => i.Cihaz)
                .WithMany(c => c.IslemKayitlari)
                .HasForeignKey(i => i.CihazId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.IslemYapanKullanici)
                .WithMany(k => k.IslemKayitlari)
                .HasForeignKey(i => i.IslemYapanKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<IslemTalebi>(entity =>
        {
            entity.Property(t => t.IslemTipi).HasConversion<string>().HasMaxLength(30);
            entity.Property(t => t.TalepEdilenDurum).HasConversion<string>().HasMaxLength(20);
            entity.Property(t => t.Durum).HasConversion<string>().HasMaxLength(20);

            entity.HasOne(t => t.Cihaz)
                .WithMany(c => c.IslemTalepleri)
                .HasForeignKey(t => t.CihazId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.TalepEdenKullanici)
                .WithMany(k => k.IslemTalepleri)
                .HasForeignKey(t => t.TalepEdenKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.KararVerenKullanici)
                .WithMany(k => k.KararVerdigiIslemTalepleri)
                .HasForeignKey(t => t.KararVerenKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.OlusanIslemKaydi)
                .WithMany()
                .HasForeignKey(t => t.OlusanIslemKaydiId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<KategoriTeknikOzellikTanimi>(entity =>
        {
            entity.HasIndex(t => new { t.KategoriId, t.AlanAdi }).IsUnique();
            entity.Property(t => t.AlanTipi).HasConversion<string>().HasMaxLength(20);

            entity.HasOne(t => t.Kategori)
                .WithMany(k => k.TeknikOzellikTanimlari)
                .HasForeignKey(t => t.KategoriId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CihazTeknikOzellikDegeri>(entity =>
        {
            entity.HasIndex(d => new { d.CihazId, d.KategoriTeknikOzellikTanimiId }).IsUnique();

            entity.HasOne(d => d.Cihaz)
                .WithMany(c => c.TeknikOzellikDegerleri)
                .HasForeignKey(d => d.CihazId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.KategoriTeknikOzellikTanimi)
                .WithMany(t => t.Degerler)
                .HasForeignKey(d => d.KategoriTeknikOzellikTanimiId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<KategoriTeknikOzellikSecenegi>(entity =>
        {
            entity.HasIndex(s => new { s.KategoriTeknikOzellikTanimiId, s.Deger }).IsUnique();

            entity.HasOne(s => s.KategoriTeknikOzellikTanimi)
                .WithMany(t => t.Secenekler)
                .HasForeignKey(s => s.KategoriTeknikOzellikTanimiId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
