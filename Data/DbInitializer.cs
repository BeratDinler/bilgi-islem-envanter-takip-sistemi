using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        // Uygulama açılırken bekleyen migration varsa veritabanına uygular.
        // Böylece proje ilk kurulumda boş veritabanıyla hata vermeden hazırlanır.
        context.Database.Migrate();

        var admin = EnsureAdminUser(context);
        EnsureDefaultCategories(context, admin.Id);
    }

    private static Kullanici EnsureAdminUser(AppDbContext context)
    {
        var admin = context.Kullanicilar.FirstOrDefault(k => k.KullaniciAdi == "admin");
        if (admin != null)
        {
            admin.AdSoyad = "Sistem Yöneticisi";
            admin.Rol = KullaniciRolu.Admin;
            admin.AktifMi = true;
            context.SaveChanges();

            return admin;
        }

        // Şifreyi veritabanında açık şekilde tutmamak için ASP.NET Core'un
        // PasswordHasher sınıfını kullanıyorum.
        var passwordHasher = new PasswordHasher<Kullanici>();

        admin = new Kullanici
        {
            KullaniciAdi = "admin",
            AdSoyad = "Sistem Yöneticisi",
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
        // Kod ön eki cihaz kodu üretirken kullanılacak sabit parçadır.
        // Örnek: Yazıcı kategorisi için YZC-000001 gibi kodlar üretilecek.
        var defaultCategories = new[]
        {
            new Kategori { Ad = "Kasa", KodOnEki = "KSA", Aciklama = "Masaüstü bilgisayar kasaları", AnaCihazOlabilirMi = true },
            new Kategori { Ad = "Sunucu", KodOnEki = "SNC", Aciklama = "Sunucu donanımları", AnaCihazOlabilirMi = true },
            new Kategori { Ad = "Yazıcı", KodOnEki = "YZC", Aciklama = "Doküman ve etiket yazıcıları" },
            new Kategori { Ad = "Monitör", KodOnEki = "MNT", Aciklama = "Bilgisayar monitörleri" },
            new Kategori { Ad = "Barkod Okuyucu", KodOnEki = "BRK", Aciklama = "Barkod okuyucu cihazları" },
            new Kategori { Ad = "Tarayıcı", KodOnEki = "TRY", Aciklama = "Evrak tarama cihazları" },
            new Kategori { Ad = "UPS", KodOnEki = "UPS", Aciklama = "Kesintisiz güç kaynakları" },
            new Kategori { Ad = "Switch", KodOnEki = "SWT", Aciklama = "Ağ anahtarlama cihazları" },
            new Kategori { Ad = "RAM", KodOnEki = "RAM", Aciklama = "Bilgisayar bellek parçaları", UstCihazaBaglanabilirMi = true },
            new Kategori { Ad = "Disk", KodOnEki = "DSK", Aciklama = "SSD ve HDD depolama birimleri", UstCihazaBaglanabilirMi = true },
            new Kategori { Ad = "Ekran Kartı", KodOnEki = "GPU", Aciklama = "Harici ekran kartları", UstCihazaBaglanabilirMi = true }
        };

        foreach (var category in defaultCategories)
        {
            var existingCategory = context.Kategoriler.FirstOrDefault(k => k.KodOnEki == category.KodOnEki);
            if (existingCategory != null)
            {
                // Daha önce Türkçe karaktersiz eklenen kayıtlar varsa,
                // uygulama açıldığında görünen kategori adlarını güncel tutar.
                existingCategory.Ad = category.Ad;
                existingCategory.Aciklama = category.Aciklama;
                existingCategory.AnaCihazOlabilirMi = category.AnaCihazOlabilirMi;
                existingCategory.UstCihazaBaglanabilirMi = category.UstCihazaBaglanabilirMi;
                existingCategory.AktifMi = true;
                existingCategory.OlusturanKullaniciId ??= adminId;
                continue;
            }

            category.AktifMi = true;
            category.OlusturanKullaniciId = adminId;
            context.Kategoriler.Add(category);
        }

        context.SaveChanges();
    }
}
