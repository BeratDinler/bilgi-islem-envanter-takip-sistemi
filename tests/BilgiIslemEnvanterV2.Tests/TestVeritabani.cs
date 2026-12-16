using System.Security.Claims;
using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Tests;

// Her test kendi bellek içi veritabanıyla çalışır; testler birbirinin verisini görmez.
public static class TestVeritabani
{
    public const int AdminId = 1;
    public const int PersonelAId = 2;
    public const int PersonelBId = 3;
    public const int KasaKategoriId = 1;
    public const int RamKategoriId = 2;

    public static AppDbContext Olustur()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new AppDbContext(options);

        context.Kullanicilar.AddRange(
            new Kullanici { Id = AdminId, KullaniciAdi = "admin", AdSoyad = "Sistem Yöneticisi", SifreHash = "-", Rol = KullaniciRolu.Admin },
            new Kullanici { Id = PersonelAId, KullaniciAdi = "personel.a", AdSoyad = "Personel A", SifreHash = "-", Rol = KullaniciRolu.Personel },
            new Kullanici { Id = PersonelBId, KullaniciAdi = "personel.b", AdSoyad = "Personel B", SifreHash = "-", Rol = KullaniciRolu.Personel });

        context.Kategoriler.AddRange(
            new Kategori { Id = KasaKategoriId, Ad = "Kasa", KodOnEki = "KSA", AnaCihazOlabilirMi = true },
            new Kategori { Id = RamKategoriId, Ad = "RAM", KodOnEki = "RAM", UstCihazaBaglanabilirMi = true });

        context.SaveChanges();
        return context;
    }

    public static Cihaz CihazEkle(
        AppDbContext context,
        string cihazKodu,
        int ekleyenKullaniciId,
        CihazDurumu durum = CihazDurumu.Aktif,
        int kategoriId = KasaKategoriId)
    {
        var cihaz = new Cihaz
        {
            CihazKodu = cihazKodu,
            CihazAdi = $"Test cihazı {cihazKodu}",
            KategoriId = kategoriId,
            EkleyenKullaniciId = ekleyenKullaniciId,
            Durum = durum
        };

        context.Cihazlar.Add(cihaz);
        context.SaveChanges();
        return cihaz;
    }

    public static T OturumAc<T>(T controller, int kullaniciId, KullaniciRolu rol) where T : Controller
    {
        var kimlik = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, kullaniciId.ToString()),
            new Claim(ClaimTypes.Role, rol.ToString())
        }, "Test");

        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(kimlik) };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new BosTempDataSaglayici());
        return controller;
    }

    private sealed class BosTempDataSaglayici : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
