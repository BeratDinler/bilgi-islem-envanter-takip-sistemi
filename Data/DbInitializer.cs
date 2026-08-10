using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        context.Database.Migrate();

        var admin = EnsureAdminUser(context);
        EnsureDefaultCategories(context, admin.Id);
    }

    private static Kullanici EnsureAdminUser(AppDbContext context)
    {
        var admin = context.Kullanicilar.FirstOrDefault(k => k.KullaniciAdi == "admin");
        if (admin != null)
        {
            return admin;
        }

        var passwordHasher = new PasswordHasher<Kullanici>();

        admin = new Kullanici
        {
            KullaniciAdi = "admin",
            AdSoyad = "Sistem Yoneticisi",
            Rol = KullaniciRolu.Admin,
            AktifMi = true,
            OlusturulmaTarihi = DateTime.Now
        };

        admin.SifreHash = passwordHasher.HashPassword(admin, "Admin123!");

        context.Kullanicilar.Add(admin);
        context.SaveChanges();

        return admin;
    }

    private static void EnsureDefaultCategories(AppDbContext context, int adminId)
    {
        var defaultCategories = new[]
        {
            new Kategori { Ad = "Kasa", KodOnEki = "KSA", Aciklama = "Masaustu bilgisayar kasalari" },
            new Kategori { Ad = "Sunucu", KodOnEki = "SNC", Aciklama = "Sunucu donanimlari" },
            new Kategori { Ad = "Yazici", KodOnEki = "YZC", Aciklama = "Dokuman ve etiket yazicilari" },
            new Kategori { Ad = "Monitor", KodOnEki = "MNT", Aciklama = "Bilgisayar monitorleri" },
            new Kategori { Ad = "Barkod Okuyucu", KodOnEki = "BRK", Aciklama = "Barkod okuyucu cihazlari" },
            new Kategori { Ad = "Tarayici", KodOnEki = "TRY", Aciklama = "Evrak tarama cihazlari" },
            new Kategori { Ad = "UPS", KodOnEki = "UPS", Aciklama = "Kesintisiz guc kaynaklari" },
            new Kategori { Ad = "Switch", KodOnEki = "SWT", Aciklama = "Ag anahtarlama cihazlari" },
            new Kategori { Ad = "RAM", KodOnEki = "RAM", Aciklama = "Bilgisayar bellek parcalari" },
            new Kategori { Ad = "Disk", KodOnEki = "DSK", Aciklama = "SSD ve HDD depolama birimleri" },
            new Kategori { Ad = "Ekran Karti", KodOnEki = "GPU", Aciklama = "Harici ekran kartlari" }
        };

        foreach (var category in defaultCategories)
        {
            var exists = context.Kategoriler.Any(k => k.Ad == category.Ad || k.KodOnEki == category.KodOnEki);
            if (exists)
            {
                continue;
            }

            category.AktifMi = true;
            category.OlusturanKullaniciId = adminId;
            context.Kategoriler.Add(category);
        }

        context.SaveChanges();
    }
}
