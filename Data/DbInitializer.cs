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
        EnsureDefaultTechnicalFeatureDefinitions(context);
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

    private static void EnsureDefaultTechnicalFeatureDefinitions(AppDbContext context)
    {
        // Teknik özellik alanlarını cihaza değil kategoriye bağlı tanımlıyorum.
        // Böylece yazıcıda toner tipi, kasada işlemci gibi anlamlı alanlar gösterilebilir.
        AddTechnicalFields(context, "KSA", new[]
        {
            ("İşlemci", "Örn: Intel Core i5-12400", 1),
            ("RAM Kapasitesi", "Örn: 16 GB DDR4", 2),
            ("Depolama", "Örn: 512 GB NVMe SSD", 3),
            ("Ekran Kartı", "Örn: Dahili / NVIDIA GT 1030", 4),
            ("İşletim Sistemi", "Örn: Windows 11 Pro", 5)
        });

        AddTechnicalFields(context, "SNC", new[]
        {
            ("İşlemci", "Örn: Intel Xeon Silver", 1),
            ("RAM Kapasitesi", "Örn: 64 GB ECC", 2),
            ("Depolama", "Örn: 4x 1 TB SSD RAID 10", 3),
            ("Ağ Kartı", "Örn: 2x 1 Gbps", 4),
            ("İşletim Sistemi", "Örn: Windows Server 2022", 5)
        });

        AddTechnicalFields(context, "YZC", new[]
        {
            ("Baskı Türü", "Örn: Lazer / Mürekkep püskürtmeli", 1),
            ("Bağlantı Tipi", "Örn: USB / Ethernet / Wi-Fi", 2),
            ("Toner veya Kartuş Tipi", "Örn: HP 85A", 3)
        });

        AddTechnicalFields(context, "MNT", new[]
        {
            ("Ekran Boyutu", "Örn: 24 inç", 1),
            ("Çözünürlük", "Örn: 1920x1080", 2),
            ("Bağlantı Tipi", "Örn: HDMI / DisplayPort / VGA", 3)
        });

        AddTechnicalFields(context, "BRK", new[]
        {
            ("Okuma Türü", "Örn: 1D / 2D", 1),
            ("Bağlantı Tipi", "Örn: USB / Bluetooth", 2)
        });

        AddTechnicalFields(context, "TRY", new[]
        {
            ("Tarama Çözünürlüğü", "Örn: 600 DPI", 1),
            ("Bağlantı Tipi", "Örn: USB / Ethernet", 2)
        });

        AddTechnicalFields(context, "UPS", new[]
        {
            ("Güç Kapasitesi", "Örn: 1000 VA", 1),
            ("Akü Durumu", "Örn: Sağlam / Değişmeli", 2)
        });

        AddTechnicalFields(context, "SWT", new[]
        {
            ("Port Sayısı", "Örn: 24 port", 1),
            ("Port Hızı", "Örn: 1 Gbps", 2),
            ("Yönetilebilir Mi", "Örn: Evet / Hayır", 3)
        });

        AddTechnicalFields(context, "RAM", new[]
        {
            ("Kapasite", "Örn: 8 GB", 1),
            ("Bellek Tipi", "Örn: DDR4", 2),
            ("Frekans", "Örn: 3200 MHz", 3)
        });

        AddTechnicalFields(context, "DSK", new[]
        {
            ("Kapasite", "Örn: 512 GB", 1),
            ("Disk Türü", "Örn: SSD / HDD / NVMe", 2),
            ("Bağlantı Tipi", "Örn: SATA / M.2", 3)
        });

        AddTechnicalFields(context, "GPU", new[]
        {
            ("Bellek Kapasitesi", "Örn: 4 GB", 1),
            ("Çıkış Portları", "Örn: HDMI, DisplayPort", 2)
        });

        context.SaveChanges();
    }

    private static void AddTechnicalFields(
        AppDbContext context,
        string kategoriKodOnEki,
        IEnumerable<(string AlanAdi, string YardimciMetin, int SiraNo)> fields)
    {
        var kategori = context.Kategoriler.FirstOrDefault(k => k.KodOnEki == kategoriKodOnEki);
        if (kategori == null)
        {
            return;
        }

        foreach (var field in fields)
        {
            var existingField = context.KategoriTeknikOzellikTanimlari
                .FirstOrDefault(t => t.KategoriId == kategori.Id && t.AlanAdi == field.AlanAdi);

            if (existingField != null)
            {
                existingField.YardimciMetin = field.YardimciMetin;
                existingField.SiraNo = field.SiraNo;
                existingField.AktifMi = true;
                continue;
            }

            context.KategoriTeknikOzellikTanimlari.Add(new KategoriTeknikOzellikTanimi
            {
                KategoriId = kategori.Id,
                AlanAdi = field.AlanAdi,
                YardimciMetin = field.YardimciMetin,
                SiraNo = field.SiraNo,
                AktifMi = true
            });
        }
    }
}
