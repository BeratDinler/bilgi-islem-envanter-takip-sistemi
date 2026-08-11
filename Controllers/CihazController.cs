using System.Security.Claims;
using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using BilgiIslemEnvanterV2.Models.ViewModels;
using BilgiIslemEnvanterV2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Controllers;

[Authorize]
public class CihazController : Controller
{
    private readonly AppDbContext _context;
    private readonly ICihazKodService _cihazKodService;

    public CihazController(AppDbContext context, ICihazKodService cihazKodService)
    {
        _context = context;
        _cihazKodService = cihazKodService;
    }

    public async Task<IActionResult> Index(string? aramaMetni, int? kategoriId)
    {
        var sorgu = _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .Include(c => c.EkleyenKullanici)
            .Include(c => c.UstCihaz)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(aramaMetni))
        {
            var temizAramaMetni = aramaMetni.Trim();
            sorgu = sorgu.Where(c =>
                c.CihazKodu.Contains(temizAramaMetni) ||
                c.CihazAdi.Contains(temizAramaMetni) ||
                (c.SeriNo != null && c.SeriNo.Contains(temizAramaMetni)));
        }

        if (kategoriId.HasValue && kategoriId.Value > 0)
        {
            sorgu = sorgu.Where(c => c.KategoriId == kategoriId.Value);
        }

        var model = new CihazIndexViewModel
        {
            AramaMetni = aramaMetni,
            KategoriId = kategoriId,
            KategoriSecenekleri = await KategoriSecenekleriniGetirAsync(),
            Cihazlar = await sorgu
                .OrderByDescending(c => c.OlusturulmaTarihi)
                .Select(c => new CihazListItemViewModel
                {
                    Id = c.Id,
                    CihazKodu = c.CihazKodu,
                    CihazAdi = c.CihazAdi,
                    KategoriAdi = c.Kategori.Ad,
                    Durum = DurumEtiketi(c.Durum),
                    GarantiVarMi = c.GarantiVarMi,
                    GarantiBitisTarihi = c.GarantiBitisTarihi,
                    EkleyenKullaniciAdi = c.EkleyenKullanici.AdSoyad,
                    UstCihazAdi = c.UstCihaz != null ? c.UstCihaz.CihazAdi : null
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new CihazCreateViewModel();
        await SecimListeleriniDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CihazCreateViewModel model)
    {
        if (!model.GarantiVarMi)
        {
            model.GarantiBitisTarihi = null;
        }

        if (!ModelState.IsValid)
        {
            await SecimListeleriniDoldurAsync(model);
            return View(model);
        }

        var kullaniciId = OturumKullaniciIdGetir();
        var cihazKodu = await _cihazKodService.YeniKodOlusturAsync(model.KategoriId);

        var cihaz = new Cihaz
        {
            CihazKodu = cihazKodu,
            CihazAdi = model.CihazAdi.Trim(),
            Marka = BosIseNull(model.Marka),
            ModelAdi = BosIseNull(model.ModelAdi),
            SeriNo = BosIseNull(model.SeriNo),
            Durum = model.Durum,
            GarantiVarMi = model.GarantiVarMi,
            GarantiBitisTarihi = model.GarantiBitisTarihi,
            KategoriId = model.KategoriId,
            UstCihazId = model.UstCihazId,
            EkleyenKullaniciId = kullaniciId,
            OlusturulmaTarihi = DateTime.Now
        };

        _context.Cihazlar.Add(cihaz);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Cihaz kaydedilirken beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.");
            await SecimListeleriniDoldurAsync(model);
            return View(model);
        }

        TempData["BasariMesaji"] = $"{cihaz.CihazKodu} kodlu cihaz envantere eklendi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task SecimListeleriniDoldurAsync(CihazCreateViewModel model)
    {
        model.KategoriSecenekleri = await KategoriSecenekleriniGetirAsync();

        model.DurumSecenekleri = new List<SelectListItem>
        {
            new("Aktif", CihazDurumu.Aktif.ToString()),
            new("Depoda", CihazDurumu.Depoda.ToString()),
            new("Arızalı", CihazDurumu.Arizali.ToString()),
            new("Hurda", CihazDurumu.Hurda.ToString())
        };

        var anaCihazKodOnEkleri = new[] { "KSA", "SNC" };
        model.UstCihazSecenekleri = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .Where(c => anaCihazKodOnEkleri.Contains(c.Kategori.KodOnEki))
            .OrderBy(c => c.CihazKodu)
            .Select(c => new SelectListItem($"{c.CihazKodu} - {c.CihazAdi}", c.Id.ToString()))
            .ToListAsync();
    }

    private async Task<List<SelectListItem>> KategoriSecenekleriniGetirAsync()
    {
        return await _context.Kategoriler
            .AsNoTracking()
            .Where(k => k.AktifMi)
            .OrderBy(k => k.Ad)
            .Select(k => new SelectListItem($"{k.Ad} ({k.KodOnEki})", k.Id.ToString()))
            .ToListAsync();
    }

    private int OturumKullaniciIdGetir()
    {
        var idDegeri = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idDegeri, out var kullaniciId))
        {
            throw new InvalidOperationException("Oturum kullanıcı bilgisi okunamadı.");
        }

        return kullaniciId;
    }

    private static string? BosIseNull(string? deger)
    {
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }

    private static string DurumEtiketi(CihazDurumu durum)
    {
        return durum switch
        {
            CihazDurumu.Aktif => "Aktif",
            CihazDurumu.Depoda => "Depoda",
            CihazDurumu.Arizali => "Arızalı",
            CihazDurumu.Hurda => "Hurda",
            _ => durum.ToString()
        };
    }
}
