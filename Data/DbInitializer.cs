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
            TechnicalField.Metin("İşlemci", "Örn: Intel Core i5-12400", 1),
            TechnicalField.Sayi("RAM Kapasitesi", "Örn: 16", 2, "GB"),
            TechnicalField.Metin("Depolama", "Örn: 512 GB NVMe SSD", 3),
            TechnicalField.Metin("Ekran Kartı", "Örn: Dahili / NVIDIA GT 1030", 4),
            TechnicalField.Metin("İşletim Sistemi", "Örn: Windows 11 Pro", 5)
        });

        AddTechnicalFields(context, "SNC", new[]
        {
            TechnicalField.Metin("İşlemci", "Örn: Intel Xeon Silver", 1),
            TechnicalField.Sayi("RAM Kapasitesi", "Örn: 64", 2, "GB"),
            TechnicalField.Metin("Depolama", "Örn: 4x 1 TB SSD RAID 10", 3),
            TechnicalField.Metin("Ağ Kartı", "Örn: 2x 1 Gbps", 4),
            TechnicalField.Metin("İşletim Sistemi", "Örn: Windows Server 2022", 5)
        });

        AddTechnicalFields(context, "YZC", new[]
        {
            TechnicalField.Secim("Baskı Türü", "Baskı teknolojisini seçiniz", 1, "Lazer", "Mürekkep Püskürtmeli", "Termal", "Nokta Vuruşlu"),
            TechnicalField.Secim("Bağlantı Tipi", "Bağlantı türünü seçiniz", 2, "USB", "Ethernet", "Wi-Fi", "USB + Ethernet"),
            TechnicalField.Metin("Toner veya Kartuş Tipi", "Örn: HP 85A", 3)
        });

        AddTechnicalFields(context, "MNT", new[]
        {
            TechnicalField.Sayi("Ekran Boyutu", "Örn: 24", 1, "inç"),
            TechnicalField.Secim("Çözünürlük", "Ekran çözünürlüğünü seçiniz", 2, "1366x768", "1600x900", "1920x1080", "2560x1440", "3840x2160"),
            TechnicalField.Secim("Bağlantı Tipi", "Bağlantı türünü seçiniz", 3, "HDMI", "DisplayPort", "VGA", "DVI")
        });

        AddTechnicalFields(context, "BRK", new[]
        {
            TechnicalField.Secim("Okuma Türü", "Barkod okuma türünü seçiniz", 1, "1D", "2D", "1D/2D"),
            TechnicalField.Secim("Bağlantı Tipi", "Bağlantı türünü seçiniz", 2, "USB", "Bluetooth", "Kablosuz")
        });

        AddTechnicalFields(context, "TRY", new[]
        {
            TechnicalField.Sayi("Tarama Çözünürlüğü", "Örn: 600", 1, "DPI"),
            TechnicalField.Secim("Bağlantı Tipi", "Bağlantı türünü seçiniz", 2, "USB", "Ethernet", "Wi-Fi")
        });

        AddTechnicalFields(context, "UPS", new[]
        {
            TechnicalField.Sayi("Güç Kapasitesi", "Örn: 1000", 1, "VA"),
            TechnicalField.Secim("Akü Durumu", "Akü durumunu seçiniz", 2, "Sağlam", "Zayıf", "Değişmeli")
        });

        AddTechnicalFields(context, "SWT", new[]
        {
            TechnicalField.Sayi("Port Sayısı", "Örn: 24", 1, "port"),
            TechnicalField.Secim("Port Hızı", "Port hızını seçiniz", 2, "100 Mbps", "1 Gbps", "10 Gbps"),
            TechnicalField.EvetHayir("Yönetilebilir Mi", "Switch yönetilebilir mi?", 3)
        });

        AddTechnicalFields(context, "RAM", new[]
        {
            TechnicalField.Sayi("Kapasite", "Örn: 8", 1, "GB"),
            TechnicalField.Secim("Bellek Tipi", "Bellek tipini seçiniz", 2, "DDR3", "DDR4", "DDR5"),
            TechnicalField.Sayi("Frekans", "Örn: 3200", 3, "MHz")
        });

        AddTechnicalFields(context, "DSK", new[]
        {
            TechnicalField.Sayi("Kapasite", "Örn: 512", 1, "GB"),
            TechnicalField.Secim("Disk Türü", "Disk türünü seçiniz", 2, "SSD", "HDD", "NVMe"),
            TechnicalField.Secim("Bağlantı Tipi", "Bağlantı türünü seçiniz", 3, "SATA", "M.2", "SAS", "USB")
        });

        AddTechnicalFields(context, "GPU", new[]
        {
            TechnicalField.Sayi("Bellek Kapasitesi", "Örn: 4", 1, "GB"),
            TechnicalField.Metin("Çıkış Portları", "Örn: HDMI, DisplayPort", 2)
        });

        context.SaveChanges();
    }

    private static void AddTechnicalFields(
        AppDbContext context,
        string kategoriKodOnEki,
        IEnumerable<TechnicalField> fields)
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
                existingField.AlanTipi = field.AlanTipi;
                existingField.Birim = field.Birim;
                existingField.SiraNo = field.SiraNo;
                existingField.AktifMi = true;
                SyncTechnicalFieldOptions(context, existingField, field.Secenekler);
                continue;
            }

            var newField = new KategoriTeknikOzellikTanimi
            {
                KategoriId = kategori.Id,
                AlanAdi = field.AlanAdi,
                YardimciMetin = field.YardimciMetin,
                AlanTipi = field.AlanTipi,
                Birim = field.Birim,
                SiraNo = field.SiraNo,
                AktifMi = true
            };

            foreach (var option in field.Secenekler.Select((value, index) => new { value, index }))
            {
                newField.Secenekler.Add(new KategoriTeknikOzellikSecenegi
                {
                    Deger = option.value,
                    SiraNo = option.index + 1,
                    AktifMi = true
                });
            }

            context.KategoriTeknikOzellikTanimlari.Add(newField);
        }
    }

    private static void SyncTechnicalFieldOptions(
        AppDbContext context,
        KategoriTeknikOzellikTanimi field,
        IReadOnlyList<string> options)
    {
        var existingOptions = context.KategoriTeknikOzellikSecenekleri
            .Where(s => s.KategoriTeknikOzellikTanimiId == field.Id)
            .ToList();

        foreach (var existingOption in existingOptions)
        {
            existingOption.AktifMi = false;
        }

        foreach (var option in options.Select((value, index) => new { value, index }))
        {
            var existingOption = existingOptions.FirstOrDefault(s => s.Deger == option.value);
            if (existingOption != null)
            {
                existingOption.SiraNo = option.index + 1;
                existingOption.AktifMi = true;
                continue;
            }

            context.KategoriTeknikOzellikSecenekleri.Add(new KategoriTeknikOzellikSecenegi
            {
                KategoriTeknikOzellikTanimiId = field.Id,
                Deger = option.value,
                SiraNo = option.index + 1,
                AktifMi = true
            });
        }
    }

    private sealed record TechnicalField(
        string AlanAdi,
        string YardimciMetin,
        int SiraNo,
        TeknikOzellikAlanTipi AlanTipi,
        string? Birim,
        IReadOnlyList<string> Secenekler)
    {
        public static TechnicalField Metin(string alanAdi, string yardimciMetin, int siraNo)
        {
            return new TechnicalField(alanAdi, yardimciMetin, siraNo, TeknikOzellikAlanTipi.Metin, null, Array.Empty<string>());
        }

        public static TechnicalField Sayi(string alanAdi, string yardimciMetin, int siraNo, string birim)
        {
            return new TechnicalField(alanAdi, yardimciMetin, siraNo, TeknikOzellikAlanTipi.Sayi, birim, Array.Empty<string>());
        }

        public static TechnicalField Secim(string alanAdi, string yardimciMetin, int siraNo, params string[] secenekler)
        {
            return new TechnicalField(alanAdi, yardimciMetin, siraNo, TeknikOzellikAlanTipi.Secim, null, secenekler);
        }

        public static TechnicalField EvetHayir(string alanAdi, string yardimciMetin, int siraNo)
        {
            return new TechnicalField(alanAdi, yardimciMetin, siraNo, TeknikOzellikAlanTipi.EvetHayir, null, Array.Empty<string>());
        }
    }
}
