using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Helpers;
using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using BilgiIslemEnvanterV2.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Controllers;

[Authorize]
public class IslemKaydiController : Controller
{
    private readonly AppDbContext _context;

    public IslemKaydiController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? aramaMetni, int? cihazId)
    {
        var sorgu = _context.IslemKayitlari
            .AsNoTracking()
            .Include(i => i.Cihaz)
            .Include(i => i.IslemYapanKullanici)
            .AsQueryable();

        if (cihazId.HasValue && cihazId.Value > 0)
        {
            sorgu = sorgu.Where(i => i.CihazId == cihazId.Value);
        }

        if (!string.IsNullOrWhiteSpace(aramaMetni))
        {
            var temizAramaMetni = aramaMetni.Trim();
            sorgu = sorgu.Where(i =>
                i.Cihaz.CihazKodu.Contains(temizAramaMetni) ||
                i.Cihaz.CihazAdi.Contains(temizAramaMetni) ||
                i.Aciklama.Contains(temizAramaMetni));
        }

        var cihazBaslik = cihazId.HasValue
            ? await _context.Cihazlar
                .AsNoTracking()
                .Where(c => c.Id == cihazId.Value)
                .Select(c => $"{c.CihazKodu} - {c.CihazAdi}")
                .FirstOrDefaultAsync()
            : null;

        var model = new IslemKaydiIndexViewModel
        {
            AramaMetni = aramaMetni,
            CihazId = cihazId,
            CihazBaslik = cihazBaslik,
            IslemKayitlari = await sorgu
                .OrderByDescending(i => i.IslemTarihi)
                .Select(i => new IslemKaydiListeItemViewModel
                {
                    Id = i.Id,
                    CihazId = i.CihazId,
                    CihazKodu = i.Cihaz.CihazKodu,
                    CihazAdi = i.Cihaz.CihazAdi,
                    IslemTipi = EnumGorunumYardimcisi.IslemTipiEtiketi(i.IslemTipi),
                    IslemTipiCssSinifi = EnumGorunumYardimcisi.IslemTipiCssSinifi(i.IslemTipi),
                    Aciklama = i.Aciklama,
                    DurumDegistiMi = i.OncekiDurum.HasValue && i.SonrakiDurum.HasValue,
                    OncekiDurum = i.OncekiDurum.HasValue ? EnumGorunumYardimcisi.CihazDurumEtiketi(i.OncekiDurum.Value) : null,
                    SonrakiDurum = i.SonrakiDurum.HasValue ? EnumGorunumYardimcisi.CihazDurumEtiketi(i.SonrakiDurum.Value) : null,
                    IslemYapanKullaniciAdi = i.IslemYapanKullanici.AdSoyad,
                    IslemTarihi = i.IslemTarihi
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int cihazId)
    {
        var cihaz = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .FirstOrDefaultAsync(c => c.Id == cihazId);

        if (cihaz == null)
        {
            return NotFound();
        }

        if (!CihazIslemEkleyebilirMi(cihaz))
        {
            return Forbid();
        }

        var model = new IslemKaydiCreateViewModel
        {
            CihazId = cihaz.Id,
            CihazKodu = cihaz.CihazKodu,
            CihazAdi = cihaz.CihazAdi,
            KategoriAdi = cihaz.Kategori.Ad,
            MevcutDurum = EnumGorunumYardimcisi.CihazDurumEtiketi(cihaz.Durum),
            CihazDurumunuGuncelle = false
        };

        ModeliTamamla(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(IslemKaydiCreateViewModel model)
    {
        var cihaz = await _context.Cihazlar
            .Include(c => c.Kategori)
            .FirstOrDefaultAsync(c => c.Id == model.CihazId);

        if (cihaz == null)
        {
            return NotFound();
        }

        if (!CihazIslemEkleyebilirMi(cihaz))
        {
            return Forbid();
        }

        var zorunluDurum = IslemTipineGoreZorunluDurumGetir(model.IslemTipi);
        if (zorunluDurum.HasValue)
        {
            model.CihazDurumunuGuncelle = true;
            model.YeniDurum = zorunluDurum.Value;
            ModelState.Remove(nameof(model.CihazDurumunuGuncelle));
            ModelState.Remove(nameof(model.YeniDurum));
        }
        else if (!model.CihazDurumunuGuncelle)
        {
            model.YeniDurum = null;
        }

        if (!ModelState.IsValid)
        {
            ModeliTamamla(model, cihaz);
            return View(model);
        }

        var eskiDurum = cihaz.Durum;
        var durumGercektenDegistiMi = model.CihazDurumunuGuncelle &&
            model.YeniDurum.HasValue &&
            model.YeniDurum.Value != eskiDurum;

        var islemKaydi = new IslemKaydi
        {
            CihazId = cihaz.Id,
            IslemYapanKullaniciId = User.KullaniciIdGetir(),
            IslemTipi = model.IslemTipi!.Value,
            Aciklama = model.Aciklama.Trim(),
            OncekiDurum = durumGercektenDegistiMi ? eskiDurum : null,
            SonrakiDurum = durumGercektenDegistiMi ? model.YeniDurum : null,
            IslemTarihi = DateTime.Now
        };

        _context.IslemKayitlari.Add(islemKaydi);

        if (model.CihazDurumunuGuncelle && model.YeniDurum.HasValue)
        {
            cihaz.Durum = model.YeniDurum.Value;
        }

        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = "İşlem kaydı eklendi.";
        return RedirectToAction("Details", "Cihaz", new { id = cihaz.Id });
    }

    private void ModeliTamamla(IslemKaydiCreateViewModel model, Cihaz? cihaz = null)
    {
        if (cihaz != null)
        {
            model.CihazId = cihaz.Id;
            model.CihazKodu = cihaz.CihazKodu;
            model.CihazAdi = cihaz.CihazAdi;
            model.KategoriAdi = cihaz.Kategori.Ad;
            model.MevcutDurum = EnumGorunumYardimcisi.CihazDurumEtiketi(cihaz.Durum);
        }

        model.IslemTipiSecenekleri = EnumGorunumYardimcisi.IslemTipiSecenekleri();
        model.DurumSecenekleri = EnumGorunumYardimcisi.CihazDurumSecenekleri();
    }

    private bool CihazIslemEkleyebilirMi(Cihaz cihaz)
    {
        return User.AdminMi() || cihaz.EkleyenKullaniciId == User.KullaniciIdGetir();
    }

    private static CihazDurumu? IslemTipineGoreZorunluDurumGetir(IslemTipi? islemTipi)
    {
        return islemTipi switch
        {
            IslemTipi.ArizaKaydi => CihazDurumu.Arizali,
            IslemTipi.HurdayaAyirma => CihazDurumu.Hurda,
            _ => null
        };
    }
}
