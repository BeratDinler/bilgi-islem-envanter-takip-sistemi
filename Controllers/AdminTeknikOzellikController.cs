using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Helpers;
using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using BilgiIslemEnvanterV2.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Controllers;

[Authorize(Roles = nameof(KullaniciRolu.Admin))]
public class AdminTeknikOzellikController : Controller
{
    private readonly AppDbContext _context;

    public AdminTeknikOzellikController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int kategoriId)
    {
        var kategori = await _context.Kategoriler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == kategoriId);

        if (kategori == null)
        {
            return NotFound();
        }

        var model = new AdminTeknikOzellikIndexViewModel
        {
            KategoriId = kategori.Id,
            KategoriAdi = kategori.Ad,
            KategoriKodOnEki = kategori.KodOnEki,
            TeknikOzellikler = await _context.KategoriTeknikOzellikTanimlari
                .AsNoTracking()
                .Where(t => t.KategoriId == kategori.Id)
                .OrderByDescending(t => t.AktifMi)
                .ThenBy(t => t.SiraNo)
                .ThenBy(t => t.AlanAdi)
                .Select(t => new AdminTeknikOzellikListeItemViewModel
                {
                    Id = t.Id,
                    AlanAdi = t.AlanAdi,
                    YardimciMetin = t.YardimciMetin,
                    AlanTipi = EnumGorunumYardimcisi.TeknikOzellikAlanTipiEtiketi(t.AlanTipi),
                    Birim = t.Birim,
                    SiraNo = t.SiraNo,
                    ZorunluMu = t.ZorunluMu,
                    AktifMi = t.AktifMi,
                    SecenekSayisi = t.Secenekler.Count(s => s.AktifMi),
                    DegerSayisi = t.Degerler.Count(d => d.Deger != null && d.Deger != string.Empty)
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle(int kategoriId)
    {
        var kategori = await _context.Kategoriler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == kategoriId);

        if (kategori == null)
        {
            return NotFound();
        }

        var sonSiraNo = await _context.KategoriTeknikOzellikTanimlari
            .Where(t => t.KategoriId == kategori.Id)
            .MaxAsync(t => (int?)t.SiraNo) ?? 0;

        var model = new AdminTeknikOzellikFormViewModel
        {
            KategoriId = kategori.Id,
            KategoriAdi = kategori.Ad,
            KategoriKodOnEki = kategori.KodOnEki,
            AlanTipi = TeknikOzellikAlanTipi.Metin,
            SiraNo = sonSiraNo + 10,
            AktifMi = true
        };

        ModeliTamamla(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AdminTeknikOzellikFormViewModel model)
    {
        var kategori = await _context.Kategoriler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == model.KategoriId);

        if (kategori == null)
        {
            return NotFound();
        }

        await FormuDogrulaAsync(model);
        ModeliTamamla(model, kategori);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var tanim = new KategoriTeknikOzellikTanimi
        {
            KategoriId = kategori.Id,
            AlanAdi = model.AlanAdi,
            YardimciMetin = BosIseNull(model.YardimciMetin),
            AlanTipi = model.AlanTipi,
            Birim = model.AlanTipi == TeknikOzellikAlanTipi.Sayi ? BosIseNull(model.Birim) : null,
            SiraNo = model.SiraNo,
            ZorunluMu = model.ZorunluMu,
            AktifMi = true
        };

        SecenekleriGuncelle(tanim, SecenekleriAyristir(model.SeceneklerMetni));
        _context.KategoriTeknikOzellikTanimlari.Add(tanim);
        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = $"{tanim.AlanAdi} teknik özelliği eklendi.";
        return RedirectToAction(nameof(Index), new { kategoriId = kategori.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var tanim = await _context.KategoriTeknikOzellikTanimlari
            .AsNoTracking()
            .Include(t => t.Kategori)
            .Include(t => t.Secenekler)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tanim == null)
        {
            return NotFound();
        }

        var model = await FormModeliOlusturAsync(tanim);
        ModeliTamamla(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(AdminTeknikOzellikFormViewModel model)
    {
        var tanim = await _context.KategoriTeknikOzellikTanimlari
            .Include(t => t.Kategori)
            .Include(t => t.Secenekler)
            .FirstOrDefaultAsync(t => t.Id == model.Id);

        if (tanim == null)
        {
            return NotFound();
        }

        model.KategoriId = tanim.KategoriId;
        await FormuDogrulaAsync(model, tanim);
        ModeliTamamla(model, tanim.Kategori);

        if (!ModelState.IsValid)
        {
            model.DegerSayisi = await DegerSayisiniGetirAsync(tanim.Id);
            return View(model);
        }

        tanim.AlanAdi = model.AlanAdi;
        tanim.YardimciMetin = BosIseNull(model.YardimciMetin);
        tanim.AlanTipi = model.AlanTipi;
        tanim.Birim = model.AlanTipi == TeknikOzellikAlanTipi.Sayi ? BosIseNull(model.Birim) : null;
        tanim.SiraNo = model.SiraNo;
        tanim.ZorunluMu = model.ZorunluMu;
        tanim.AktifMi = model.AktifMi;

        SecenekleriGuncelle(tanim, SecenekleriAyristir(model.SeceneklerMetni));
        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = $"{tanim.AlanAdi} teknik özelliği güncellendi.";
        return RedirectToAction(nameof(Index), new { kategoriId = tanim.KategoriId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id)
    {
        var tanim = await _context.KategoriTeknikOzellikTanimlari
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tanim == null)
        {
            return NotFound();
        }

        tanim.AktifMi = !tanim.AktifMi;
        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = tanim.AktifMi
            ? $"{tanim.AlanAdi} teknik özelliği tekrar aktif edildi."
            : $"{tanim.AlanAdi} teknik özelliği pasif hale getirildi.";

        return RedirectToAction(nameof(Index), new { kategoriId = tanim.KategoriId });
    }

    private async Task<AdminTeknikOzellikFormViewModel> FormModeliOlusturAsync(KategoriTeknikOzellikTanimi tanim)
    {
        return new AdminTeknikOzellikFormViewModel
        {
            Id = tanim.Id,
            KategoriId = tanim.KategoriId,
            KategoriAdi = tanim.Kategori.Ad,
            KategoriKodOnEki = tanim.Kategori.KodOnEki,
            AlanAdi = tanim.AlanAdi,
            YardimciMetin = tanim.YardimciMetin,
            AlanTipi = tanim.AlanTipi,
            Birim = tanim.Birim,
            SiraNo = tanim.SiraNo,
            ZorunluMu = tanim.ZorunluMu,
            AktifMi = tanim.AktifMi,
            SeceneklerMetni = string.Join(
                Environment.NewLine,
                tanim.Secenekler
                    .Where(s => s.AktifMi)
                    .OrderBy(s => s.SiraNo)
                    .Select(s => s.Deger)),
            DegerSayisi = await DegerSayisiniGetirAsync(tanim.Id)
        };
    }

    private void ModeliTamamla(AdminTeknikOzellikFormViewModel model, Kategori? kategori = null)
    {
        if (kategori != null)
        {
            model.KategoriAdi = kategori.Ad;
            model.KategoriKodOnEki = kategori.KodOnEki;
        }

        model.AlanTipiSecenekleri = EnumGorunumYardimcisi.TeknikOzellikAlanTipiSecenekleri();
    }

    private async Task FormuDogrulaAsync(
        AdminTeknikOzellikFormViewModel model,
        KategoriTeknikOzellikTanimi? mevcutTanim = null)
    {
        FormMetinleriniDuzenle(model);

        if (model.AlanAdi.Length == 0 && ModelState[nameof(model.AlanAdi)]?.Errors.Count == 0)
        {
            ModelState.AddModelError(nameof(model.AlanAdi), "Alan adı zorunludur.");
        }

        var ayniAlanAdiVar = await _context.KategoriTeknikOzellikTanimlari
            .AsNoTracking()
            .AnyAsync(t =>
                t.KategoriId == model.KategoriId &&
                t.Id != model.Id &&
                t.AlanAdi == model.AlanAdi);

        if (ayniAlanAdiVar)
        {
            ModelState.AddModelError(nameof(model.AlanAdi), "Bu kategoride aynı alan adı zaten kullanılıyor.");
        }

        var secenekler = SecenekleriAyristir(model.SeceneklerMetni);
        if (model.AlanTipi == TeknikOzellikAlanTipi.Secim)
        {
            if (!secenekler.Any())
            {
                ModelState.AddModelError(nameof(model.SeceneklerMetni), "Seçim listesi için en az bir seçenek girilmelidir.");
            }

            if (secenekler.Any(s => s.Length > 80))
            {
                ModelState.AddModelError(nameof(model.SeceneklerMetni), "Seçeneklerin her biri en fazla 80 karakter olmalıdır.");
            }
        }

        if (mevcutTanim == null)
        {
            return;
        }

        var degerSayisi = await DegerSayisiniGetirAsync(mevcutTanim.Id);
        if (degerSayisi > 0 && mevcutTanim.AlanTipi != model.AlanTipi)
        {
            ModelState.AddModelError(
                nameof(model.AlanTipi),
                "Bu alan cihazlarda kullanıldığı için alan tipi değiştirilemez.");
        }

        await KullanilanSeceneklerKaldiriliyorMuAsync(model, mevcutTanim);
    }

    private async Task KullanilanSeceneklerKaldiriliyorMuAsync(
        AdminTeknikOzellikFormViewModel model,
        KategoriTeknikOzellikTanimi mevcutTanim)
    {
        if (mevcutTanim.AlanTipi != TeknikOzellikAlanTipi.Secim)
        {
            return;
        }

        var yeniSecenekler = SecenekleriAyristir(model.SeceneklerMetni)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var kaldirilacakSecenekler = mevcutTanim.Secenekler
            .Where(s => s.AktifMi && !yeniSecenekler.Contains(s.Deger))
            .Select(s => s.Deger)
            .ToList();

        if (!kaldirilacakSecenekler.Any())
        {
            return;
        }

        var kullanilanSecenekVar = await _context.CihazTeknikOzellikDegerleri
            .AnyAsync(d =>
                d.KategoriTeknikOzellikTanimiId == mevcutTanim.Id &&
                d.Deger != null &&
                kaldirilacakSecenekler.Contains(d.Deger));

        if (kullanilanSecenekVar)
        {
            ModelState.AddModelError(
                nameof(model.SeceneklerMetni),
                "Cihazlarda kullanılmış seçenekler listeden kaldırılamaz. Gerekirse önce ilgili cihazların değerleri güncellenmelidir.");
        }
    }

    private static void FormMetinleriniDuzenle(AdminTeknikOzellikFormViewModel model)
    {
        model.AlanAdi = (model.AlanAdi ?? string.Empty).Trim();
        model.YardimciMetin = BosIseNull(model.YardimciMetin);
        model.Birim = BosIseNull(model.Birim);
        model.SeceneklerMetni = BosIseNull(model.SeceneklerMetni);

        if (model.AlanTipi != TeknikOzellikAlanTipi.Sayi)
        {
            model.Birim = null;
        }
    }

    private static List<string> SecenekleriAyristir(string? seceneklerMetni)
    {
        if (string.IsNullOrWhiteSpace(seceneklerMetni))
        {
            return new List<string>();
        }

        return seceneklerMetni
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void SecenekleriGuncelle(KategoriTeknikOzellikTanimi tanim, List<string> secenekler)
    {
        if (tanim.AlanTipi != TeknikOzellikAlanTipi.Secim)
        {
            foreach (var mevcutSecenek in tanim.Secenekler)
            {
                mevcutSecenek.AktifMi = false;
            }

            return;
        }

        var siraNo = 10;
        foreach (var secenekDegeri in secenekler)
        {
            var mevcutSecenek = tanim.Secenekler
                .FirstOrDefault(s => string.Equals(s.Deger, secenekDegeri, StringComparison.OrdinalIgnoreCase));

            if (mevcutSecenek == null)
            {
                tanim.Secenekler.Add(new KategoriTeknikOzellikSecenegi
                {
                    Deger = secenekDegeri,
                    SiraNo = siraNo,
                    AktifMi = true
                });
            }
            else
            {
                mevcutSecenek.Deger = secenekDegeri;
                mevcutSecenek.SiraNo = siraNo;
                mevcutSecenek.AktifMi = true;
            }

            siraNo += 10;
        }

        var secenekSeti = secenekler.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var mevcutSecenek in tanim.Secenekler.Where(s => !secenekSeti.Contains(s.Deger)))
        {
            mevcutSecenek.AktifMi = false;
        }
    }

    private async Task<int> DegerSayisiniGetirAsync(int tanimId)
    {
        return await _context.CihazTeknikOzellikDegerleri
            .CountAsync(d =>
                d.KategoriTeknikOzellikTanimiId == tanimId &&
                d.Deger != null &&
                d.Deger != string.Empty);
    }

    private static string? BosIseNull(string? deger)
    {
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }
}
