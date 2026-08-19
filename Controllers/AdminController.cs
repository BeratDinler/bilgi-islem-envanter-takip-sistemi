using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Helpers;
using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using BilgiIslemEnvanterV2.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Controllers;

[Authorize(Roles = nameof(KullaniciRolu.Admin))]
public class AdminController : Controller
{
    private readonly AppDbContext _context;
    private readonly PasswordHasher<Kullanici> _passwordHasher = new();

    public AdminController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Kullanicilar(string? aramaMetni, KullaniciRolu? rol, bool? aktifMi)
    {
        var oturumKullaniciId = User.KullaniciIdGetir();
        var sorgu = _context.Kullanicilar
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(aramaMetni))
        {
            var temizAramaMetni = aramaMetni.Trim();
            sorgu = sorgu.Where(k =>
                k.KullaniciAdi.Contains(temizAramaMetni) ||
                k.AdSoyad.Contains(temizAramaMetni));
        }

        if (rol.HasValue)
        {
            sorgu = sorgu.Where(k => k.Rol == rol.Value);
        }

        if (aktifMi.HasValue)
        {
            sorgu = sorgu.Where(k => k.AktifMi == aktifMi.Value);
        }

        var kullanicilar = await sorgu
            .OrderByDescending(k => k.AktifMi)
            .ThenBy(k => k.AdSoyad)
            .Select(k => new
            {
                k.Id,
                k.KullaniciAdi,
                k.AdSoyad,
                k.Rol,
                k.AktifMi,
                k.OlusturulmaTarihi,
                EkledigiCihazSayisi = k.EkledigiCihazlar.Count,
                IslemKaydiSayisi = k.IslemKayitlari.Count
            })
            .ToListAsync();

        var model = new AdminKullaniciIndexViewModel
        {
            AramaMetni = aramaMetni,
            Rol = rol,
            AktifMi = aktifMi,
            RolSecenekleri = EnumGorunumYardimcisi.KullaniciRoluSecenekleri(),
            Kullanicilar = kullanicilar
                .Select(k => new AdminKullaniciListeItemViewModel
                {
                    Id = k.Id,
                    KullaniciAdi = k.KullaniciAdi,
                    AdSoyad = k.AdSoyad,
                    Rol = k.Rol,
                    RolEtiketi = EnumGorunumYardimcisi.KullaniciRoluEtiketi(k.Rol),
                    RolCssSinifi = EnumGorunumYardimcisi.KullaniciRoluCssSinifi(k.Rol),
                    AktifMi = k.AktifMi,
                    KendisiMi = k.Id == oturumKullaniciId,
                    EkledigiCihazSayisi = k.EkledigiCihazSayisi,
                    IslemKaydiSayisi = k.IslemKaydiSayisi,
                    OlusturulmaTarihi = k.OlusturulmaTarihi
                })
                .ToList()
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult KullaniciEkle()
    {
        var model = new AdminKullaniciFormViewModel
        {
            YeniKayitMi = true,
            AktifMi = true,
            Rol = KullaniciRolu.Personel
        };

        KullaniciFormunuTamamla(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KullaniciEkle(AdminKullaniciFormViewModel model)
    {
        model.YeniKayitMi = true;
        KullaniciFormMetinleriniDuzenle(model);
        await KullaniciBenzersizliginiDogrulaAsync(model);

        if (!ModelState.IsValid)
        {
            KullaniciFormunuTamamla(model);
            return View(model);
        }

        var kullanici = new Kullanici
        {
            KullaniciAdi = model.KullaniciAdi,
            AdSoyad = model.AdSoyad,
            Rol = model.Rol,
            AktifMi = model.AktifMi,
            OlusturulmaTarihi = DateTime.Now
        };

        // Sifre formdan gelir ama veritabanina acik metin olarak yazilmaz.
        kullanici.SifreHash = _passwordHasher.HashPassword(kullanici, model.YeniSifre!);

        _context.Kullanicilar.Add(kullanici);
        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = $"{kullanici.AdSoyad} kullanıcısı eklendi.";
        return RedirectToAction(nameof(Kullanicilar));
    }

    [HttpGet]
    public async Task<IActionResult> KullaniciDuzenle(int id)
    {
        var kullanici = await _context.Kullanicilar
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);

        if (kullanici == null)
        {
            return NotFound();
        }

        var model = new AdminKullaniciFormViewModel
        {
            Id = kullanici.Id,
            KullaniciAdi = kullanici.KullaniciAdi,
            AdSoyad = kullanici.AdSoyad,
            Rol = kullanici.Rol,
            AktifMi = kullanici.AktifMi,
            YeniKayitMi = false,
            KendisiMi = kullanici.Id == User.KullaniciIdGetir()
        };

        KullaniciFormunuTamamla(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KullaniciDuzenle(AdminKullaniciFormViewModel model)
    {
        model.YeniKayitMi = false;

        var kullanici = await _context.Kullanicilar.FirstOrDefaultAsync(k => k.Id == model.Id);
        if (kullanici == null)
        {
            return NotFound();
        }

        model.KendisiMi = kullanici.Id == User.KullaniciIdGetir();
        KullaniciFormMetinleriniDuzenle(model);
        await KullaniciBenzersizliginiDogrulaAsync(model);
        await KullaniciYetkiDegisikliginiDogrulaAsync(model, kullanici);

        if (!ModelState.IsValid)
        {
            KullaniciFormunuTamamla(model);
            return View(model);
        }

        kullanici.KullaniciAdi = model.KullaniciAdi;
        kullanici.AdSoyad = model.AdSoyad;
        kullanici.Rol = model.Rol;
        kullanici.AktifMi = model.AktifMi;

        if (!string.IsNullOrWhiteSpace(model.YeniSifre))
        {
            kullanici.SifreHash = _passwordHasher.HashPassword(kullanici, model.YeniSifre.Trim());
        }

        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = $"{kullanici.AdSoyad} kullanıcısı güncellendi.";
        return RedirectToAction(nameof(Kullanicilar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KullaniciDurumDegistir(int id)
    {
        var kullanici = await _context.Kullanicilar.FirstOrDefaultAsync(k => k.Id == id);
        if (kullanici == null)
        {
            return NotFound();
        }

        if (kullanici.Id == User.KullaniciIdGetir())
        {
            TempData["HataMesaji"] = "Kendi hesabınızı pasif hale getiremezsiniz.";
            return RedirectToAction(nameof(Kullanicilar));
        }

        if (kullanici.AktifMi &&
            kullanici.Rol == KullaniciRolu.Admin &&
            !await BaskaAktifAdminVarMiAsync(kullanici.Id))
        {
            TempData["HataMesaji"] = "Sistemde en az bir aktif admin kalmalıdır.";
            return RedirectToAction(nameof(Kullanicilar));
        }

        kullanici.AktifMi = !kullanici.AktifMi;
        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = kullanici.AktifMi
            ? $"{kullanici.AdSoyad} tekrar aktif edildi."
            : $"{kullanici.AdSoyad} pasif hale getirildi.";

        return RedirectToAction(nameof(Kullanicilar));
    }

    [HttpGet]
    public async Task<IActionResult> Kategoriler(string? aramaMetni, bool? aktifMi)
    {
        var sorgu = _context.Kategoriler
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(aramaMetni))
        {
            var temizAramaMetni = aramaMetni.Trim();
            sorgu = sorgu.Where(k =>
                k.Ad.Contains(temizAramaMetni) ||
                k.KodOnEki.Contains(temizAramaMetni) ||
                (k.Aciklama != null && k.Aciklama.Contains(temizAramaMetni)));
        }

        if (aktifMi.HasValue)
        {
            sorgu = sorgu.Where(k => k.AktifMi == aktifMi.Value);
        }

        var model = new AdminKategoriIndexViewModel
        {
            AramaMetni = aramaMetni,
            AktifMi = aktifMi,
            Kategoriler = await sorgu
                .OrderByDescending(k => k.AktifMi)
                .ThenBy(k => k.Ad)
                .Select(k => new AdminKategoriListeItemViewModel
                {
                    Id = k.Id,
                    Ad = k.Ad,
                    KodOnEki = k.KodOnEki,
                    Aciklama = k.Aciklama,
                    AnaCihazOlabilirMi = k.AnaCihazOlabilirMi,
                    UstCihazaBaglanabilirMi = k.UstCihazaBaglanabilirMi,
                    AktifMi = k.AktifMi,
                    CihazSayisi = k.Cihazlar.Count,
                    TeknikOzellikSayisi = k.TeknikOzellikTanimlari.Count(t => t.AktifMi)
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult KategoriEkle()
    {
        return View(new AdminKategoriFormViewModel { AktifMi = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KategoriEkle(AdminKategoriFormViewModel model)
    {
        FormMetinleriniDuzenle(model);
        KategoriIliskiKuraliniDogrula(model);
        await KategoriBenzersizliginiDogrulaAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kategori = new Kategori
        {
            Ad = model.Ad,
            KodOnEki = model.KodOnEki,
            Aciklama = BosIseNull(model.Aciklama),
            AnaCihazOlabilirMi = model.AnaCihazOlabilirMi,
            UstCihazaBaglanabilirMi = model.UstCihazaBaglanabilirMi,
            AktifMi = true,
            OlusturanKullaniciId = User.KullaniciIdGetir()
        };

        _context.Kategoriler.Add(kategori);
        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = $"{kategori.Ad} kategorisi eklendi.";
        return RedirectToAction(nameof(Kategoriler));
    }

    [HttpGet]
    public async Task<IActionResult> KategoriDuzenle(int id)
    {
        var kategori = await _context.Kategoriler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);

        if (kategori == null)
        {
            return NotFound();
        }

        return View(await KategoriFormModeliOlusturAsync(kategori));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KategoriDuzenle(AdminKategoriFormViewModel model)
    {
        var kategori = await _context.Kategoriler
            .FirstOrDefaultAsync(k => k.Id == model.Id);

        if (kategori == null)
        {
            return NotFound();
        }

        FormMetinleriniDuzenle(model);
        KategoriIliskiKuraliniDogrula(model);
        await KategoriBenzersizliginiDogrulaAsync(model);
        await MevcutKayitlarlaCakismaDogrulaAsync(model, kategori);

        if (!ModelState.IsValid)
        {
            model.CihazSayisi = await _context.Cihazlar.CountAsync(c => c.KategoriId == kategori.Id);
            return View(model);
        }

        kategori.Ad = model.Ad;
        kategori.KodOnEki = model.KodOnEki;
        kategori.Aciklama = BosIseNull(model.Aciklama);
        kategori.AnaCihazOlabilirMi = model.AnaCihazOlabilirMi;
        kategori.UstCihazaBaglanabilirMi = model.UstCihazaBaglanabilirMi;
        kategori.AktifMi = model.AktifMi;

        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = $"{kategori.Ad} kategorisi güncellendi.";
        return RedirectToAction(nameof(Kategoriler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KategoriDurumDegistir(int id)
    {
        var kategori = await _context.Kategoriler.FirstOrDefaultAsync(k => k.Id == id);
        if (kategori == null)
        {
            return NotFound();
        }

        kategori.AktifMi = !kategori.AktifMi;
        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = kategori.AktifMi
            ? $"{kategori.Ad} kategorisi tekrar aktif edildi."
            : $"{kategori.Ad} kategorisi pasif hale getirildi.";

        return RedirectToAction(nameof(Kategoriler));
    }

    private async Task<AdminKategoriFormViewModel> KategoriFormModeliOlusturAsync(Kategori kategori)
    {
        return new AdminKategoriFormViewModel
        {
            Id = kategori.Id,
            Ad = kategori.Ad,
            KodOnEki = kategori.KodOnEki,
            Aciklama = kategori.Aciklama,
            AnaCihazOlabilirMi = kategori.AnaCihazOlabilirMi,
            UstCihazaBaglanabilirMi = kategori.UstCihazaBaglanabilirMi,
            AktifMi = kategori.AktifMi,
            CihazSayisi = await _context.Cihazlar.CountAsync(c => c.KategoriId == kategori.Id)
        };
    }

    private static void FormMetinleriniDuzenle(AdminKategoriFormViewModel model)
    {
        model.Ad = (model.Ad ?? string.Empty).Trim();
        model.KodOnEki = (model.KodOnEki ?? string.Empty).Trim().ToUpperInvariant();
        model.Aciklama = BosIseNull(model.Aciklama);
    }

    private void KategoriIliskiKuraliniDogrula(AdminKategoriFormViewModel model)
    {
        if (model.Ad.Length == 0 && ModelState[nameof(model.Ad)]?.Errors.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Ad), "Kategori adı zorunludur.");
        }

        if (model.KodOnEki.Length == 0 && ModelState[nameof(model.KodOnEki)]?.Errors.Count == 0)
        {
            ModelState.AddModelError(nameof(model.KodOnEki), "Kod ön eki zorunludur.");
        }

        if (model.AnaCihazOlabilirMi && model.UstCihazaBaglanabilirMi)
        {
            ModelState.AddModelError(
                nameof(model.UstCihazaBaglanabilirMi),
                "Bir kategori aynı anda hem ana cihaz hem de alt parça kategorisi olarak işaretlenemez.");
        }
    }

    private async Task KategoriBenzersizliginiDogrulaAsync(AdminKategoriFormViewModel model)
    {
        var ayniAdVar = await _context.Kategoriler
            .AsNoTracking()
            .AnyAsync(k => k.Id != model.Id && k.Ad == model.Ad);

        if (ayniAdVar)
        {
            ModelState.AddModelError(nameof(model.Ad), "Bu kategori adı zaten kullanılıyor.");
        }

        var ayniKodOnEkiVar = await _context.Kategoriler
            .AsNoTracking()
            .AnyAsync(k => k.Id != model.Id && k.KodOnEki == model.KodOnEki);

        if (ayniKodOnEkiVar)
        {
            ModelState.AddModelError(nameof(model.KodOnEki), "Bu kod ön eki zaten kullanılıyor.");
        }
    }

    private async Task MevcutKayitlarlaCakismaDogrulaAsync(AdminKategoriFormViewModel model, Kategori kategori)
    {
        var cihazSayisi = await _context.Cihazlar.CountAsync(c => c.KategoriId == kategori.Id);
        if (cihazSayisi > 0 && kategori.KodOnEki != model.KodOnEki)
        {
            ModelState.AddModelError(
                nameof(model.KodOnEki),
                "Bu kategoriyle cihaz kaydı olduğu için kod ön eki değiştirilemez.");
        }

        if (kategori.AnaCihazOlabilirMi && !model.AnaCihazOlabilirMi)
        {
            var anaCihazOlarakKullaniliyor = await _context.Cihazlar
                .AnyAsync(c => c.KategoriId == kategori.Id && c.AltCihazlar.Any());

            if (anaCihazOlarakKullaniliyor)
            {
                ModelState.AddModelError(
                    nameof(model.AnaCihazOlabilirMi),
                    "Bu kategoride ana cihaz olarak kullanılan kayıtlar olduğu için bu seçenek kapatılamaz.");
            }
        }

        if (kategori.UstCihazaBaglanabilirMi && !model.UstCihazaBaglanabilirMi)
        {
            var ustCihazaBagliKayitVar = await _context.Cihazlar
                .AnyAsync(c => c.KategoriId == kategori.Id && c.UstCihazId != null);

            if (ustCihazaBagliKayitVar)
            {
                ModelState.AddModelError(
                    nameof(model.UstCihazaBaglanabilirMi),
                    "Bu kategoride ana cihaza bağlı kayıtlar olduğu için bu seçenek kapatılamaz.");
            }
        }
    }

    private void KullaniciFormunuTamamla(AdminKullaniciFormViewModel model)
    {
        model.RolSecenekleri = EnumGorunumYardimcisi.KullaniciRoluSecenekleri();
    }

    private static void KullaniciFormMetinleriniDuzenle(AdminKullaniciFormViewModel model)
    {
        model.KullaniciAdi = (model.KullaniciAdi ?? string.Empty).Trim();
        model.AdSoyad = (model.AdSoyad ?? string.Empty).Trim();
        model.YeniSifre = BosIseNull(model.YeniSifre);
    }

    private async Task KullaniciBenzersizliginiDogrulaAsync(AdminKullaniciFormViewModel model)
    {
        var ayniKullaniciAdiVar = await _context.Kullanicilar
            .AsNoTracking()
            .AnyAsync(k => k.Id != model.Id && k.KullaniciAdi == model.KullaniciAdi);

        if (ayniKullaniciAdiVar)
        {
            ModelState.AddModelError(nameof(model.KullaniciAdi), "Bu kullanıcı adı zaten kullanılıyor.");
        }
    }

    private async Task KullaniciYetkiDegisikliginiDogrulaAsync(AdminKullaniciFormViewModel model, Kullanici kullanici)
    {
        if (model.KendisiMi && !model.AktifMi)
        {
            ModelState.AddModelError(nameof(model.AktifMi), "Kendi hesabınızı pasif hale getiremezsiniz.");
        }

        if (model.KendisiMi && model.Rol != KullaniciRolu.Admin)
        {
            ModelState.AddModelError(nameof(model.Rol), "Kendi admin yetkinizi kaldıramazsınız.");
        }

        var adminYetkisiKalkiyor =
            kullanici.Rol == KullaniciRolu.Admin &&
            (model.Rol != KullaniciRolu.Admin || !model.AktifMi);

        if (adminYetkisiKalkiyor && !await BaskaAktifAdminVarMiAsync(kullanici.Id))
        {
            ModelState.AddModelError(nameof(model.Rol), "Sistemde en az bir aktif admin kalmalıdır.");
        }
    }

    private async Task<bool> BaskaAktifAdminVarMiAsync(int haricKullaniciId)
    {
        return await _context.Kullanicilar
            .AsNoTracking()
            .AnyAsync(k =>
                k.Id != haricKullaniciId &&
                k.AktifMi &&
                k.Rol == KullaniciRolu.Admin);
    }

    private static string? BosIseNull(string? deger)
    {
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }
}
