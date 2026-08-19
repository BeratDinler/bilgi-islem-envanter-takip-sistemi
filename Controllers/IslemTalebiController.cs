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
public class IslemTalebiController : Controller
{
    private readonly AppDbContext _context;

    public IslemTalebiController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? aramaMetni, IslemTalepDurumu? durum, int? cihazId)
    {
        var adminMi = User.AdminMi();
        var kullaniciId = User.KullaniciIdGetir();

        var sorgu = _context.IslemTalepleri
            .AsNoTracking()
            .Include(t => t.Cihaz)
            .Include(t => t.TalepEdenKullanici)
            .AsQueryable();

        if (!adminMi)
        {
            sorgu = sorgu.Where(t =>
                t.TalepEdenKullaniciId == kullaniciId ||
                t.Cihaz.EkleyenKullaniciId == kullaniciId);
        }

        if (cihazId.HasValue && cihazId.Value > 0)
        {
            sorgu = sorgu.Where(t => t.CihazId == cihazId.Value);
        }

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(t => t.Durum == durum.Value);
        }

        if (!string.IsNullOrWhiteSpace(aramaMetni))
        {
            var temizAramaMetni = aramaMetni.Trim();
            sorgu = sorgu.Where(t =>
                t.Cihaz.CihazKodu.Contains(temizAramaMetni) ||
                t.Cihaz.CihazAdi.Contains(temizAramaMetni) ||
                t.Aciklama.Contains(temizAramaMetni) ||
                t.TalepEdenKullanici.AdSoyad.Contains(temizAramaMetni));
        }

        var cihazBaslik = cihazId.HasValue
            ? await _context.Cihazlar
                .AsNoTracking()
                .Where(c => c.Id == cihazId.Value)
                .Select(c => $"{c.CihazKodu} - {c.CihazAdi}")
                .FirstOrDefaultAsync()
            : null;

        var talepler = await sorgu
            .OrderBy(t => t.Durum == IslemTalepDurumu.Beklemede ? 0 : 1)
            .ThenByDescending(t => t.TalepTarihi)
            .Select(t => new
            {
                t.Id,
                t.CihazId,
                t.Cihaz.CihazKodu,
                t.Cihaz.CihazAdi,
                CihazEkleyenKullaniciId = t.Cihaz.EkleyenKullaniciId,
                t.TalepEdenKullaniciId,
                t.IslemTipi,
                t.Aciklama,
                t.CihazDurumunuGuncelle,
                t.TalepEdilenDurum,
                t.Durum,
                TalepEdenKullaniciAdi = t.TalepEdenKullanici.AdSoyad,
                t.TalepTarihi
            })
            .ToListAsync();

        var model = new IslemTalebiIndexViewModel
        {
            AramaMetni = aramaMetni,
            Durum = durum,
            CihazId = cihazId,
            CihazBaslik = cihazBaslik,
            AdminGorunumuMu = adminMi,
            DurumSecenekleri = EnumGorunumYardimcisi.IslemTalepDurumuSecenekleri(),
            Talepler = talepler.Select(t => new IslemTalebiListeItemViewModel
            {
                Id = t.Id,
                CihazId = t.CihazId,
                CihazKodu = t.CihazKodu,
                CihazAdi = t.CihazAdi,
                IslemTipi = EnumGorunumYardimcisi.IslemTipiEtiketi(t.IslemTipi),
                IslemTipiCssSinifi = EnumGorunumYardimcisi.IslemTipiCssSinifi(t.IslemTipi),
                Aciklama = t.Aciklama,
                CihazDurumunuGuncelle = t.CihazDurumunuGuncelle,
                TalepEdilenDurum = t.TalepEdilenDurum.HasValue
                    ? EnumGorunumYardimcisi.CihazDurumEtiketi(t.TalepEdilenDurum.Value)
                    : null,
                Durum = EnumGorunumYardimcisi.IslemTalepDurumuEtiketi(t.Durum),
                DurumCssSinifi = EnumGorunumYardimcisi.IslemTalepDurumuCssSinifi(t.Durum),
                TalepEdenKullaniciAdi = t.TalepEdenKullaniciAdi,
                KullaniciIliskisi = adminMi
                    ? null
                    : t.TalepEdenKullaniciId == kullaniciId
                        ? "Benim talebim"
                        : "Cihazıma gelen talep",
                TalepTarihi = t.TalepTarihi
            }).ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var talep = await TalebiDetayIcinGetirAsync(id);
        if (talep == null)
        {
            return NotFound();
        }

        if (!TalebiGorebilirMi(talep))
        {
            return Forbid();
        }

        return View(DetayModeliOlustur(talep));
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

        if (CihazdaDogrudanIslemAcabilirMi(cihaz))
        {
            TempData["HataMesaji"] = "Bu cihaz için doğrudan işlem kaydı açabilirsiniz.";
            return RedirectToAction("Details", "Cihaz", new { id = cihaz.Id });
        }

        if (await BekleyenAyniTalepVarMiAsync(cihaz.Id, User.KullaniciIdGetir()))
        {
            TempData["HataMesaji"] = "Bu cihaz için bekleyen bir talebiniz zaten var.";
            return RedirectToAction("Details", "Cihaz", new { id = cihaz.Id });
        }

        var model = new IslemTalebiCreateViewModel
        {
            CihazId = cihaz.Id,
            CihazKodu = cihaz.CihazKodu,
            CihazAdi = cihaz.CihazAdi,
            KategoriAdi = cihaz.Kategori.Ad,
            MevcutDurum = EnumGorunumYardimcisi.CihazDurumEtiketi(cihaz.Durum)
        };

        ModeliTamamla(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(IslemTalebiCreateViewModel model)
    {
        var cihaz = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .FirstOrDefaultAsync(c => c.Id == model.CihazId);

        if (cihaz == null)
        {
            return NotFound();
        }

        if (CihazdaDogrudanIslemAcabilirMi(cihaz))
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

        model.Aciklama = (model.Aciklama ?? string.Empty).Trim();

        if (await BekleyenAyniTalepVarMiAsync(cihaz.Id, User.KullaniciIdGetir()))
        {
            ModelState.AddModelError(string.Empty, "Bu cihaz için bekleyen bir talebiniz zaten var.");
        }

        if (!ModelState.IsValid)
        {
            ModeliTamamla(model, cihaz);
            return View(model);
        }

        var talep = new IslemTalebi
        {
            CihazId = cihaz.Id,
            TalepEdenKullaniciId = User.KullaniciIdGetir(),
            IslemTipi = model.IslemTipi!.Value,
            Aciklama = model.Aciklama,
            CihazDurumunuGuncelle = model.CihazDurumunuGuncelle,
            TalepEdilenDurum = model.CihazDurumunuGuncelle ? model.YeniDurum : null,
            Durum = IslemTalepDurumu.Beklemede,
            TalepTarihi = DateTime.Now
        };

        _context.IslemTalepleri.Add(talep);
        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = "İşlem talebi admin onayına gönderildi.";
        return RedirectToAction(nameof(Details), new { id = talep.Id });
    }

    [HttpPost]
    [Authorize(Roles = nameof(KullaniciRolu.Admin))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? kararNotu)
    {
        var talep = await _context.IslemTalepleri
            .Include(t => t.Cihaz)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (talep == null)
        {
            return NotFound();
        }

        var temizKararNotu = BosIseNull(kararNotu);
        if (temizKararNotu?.Length > 500)
        {
            TempData["HataMesaji"] = "Karar notu en fazla 500 karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id = talep.Id });
        }

        if (talep.Durum != IslemTalepDurumu.Beklemede)
        {
            TempData["HataMesaji"] = "Bu talep daha önce sonuçlandırılmış.";
            return RedirectToAction(nameof(Details), new { id = talep.Id });
        }

        var eskiDurum = talep.Cihaz.Durum;
        var durumDegistiMi =
            talep.CihazDurumunuGuncelle &&
            talep.TalepEdilenDurum.HasValue &&
            talep.TalepEdilenDurum.Value != eskiDurum;

        var islemKaydi = new IslemKaydi
        {
            CihazId = talep.CihazId,
            IslemYapanKullaniciId = talep.TalepEdenKullaniciId,
            IslemTipi = talep.IslemTipi,
            Aciklama = talep.Aciklama,
            OncekiDurum = durumDegistiMi ? eskiDurum : null,
            SonrakiDurum = durumDegistiMi ? talep.TalepEdilenDurum : null,
            IslemTarihi = DateTime.Now
        };

        _context.IslemKayitlari.Add(islemKaydi);

        if (talep.CihazDurumunuGuncelle && talep.TalepEdilenDurum.HasValue)
        {
            talep.Cihaz.Durum = talep.TalepEdilenDurum.Value;
        }

        talep.Durum = IslemTalepDurumu.Onaylandi;
        talep.KararVerenKullaniciId = User.KullaniciIdGetir();
        talep.KararTarihi = DateTime.Now;
        talep.KararNotu = temizKararNotu;
        talep.OlusanIslemKaydi = islemKaydi;

        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = "Talep onaylandı ve işlem kaydı oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = talep.Id });
    }

    [HttpPost]
    [Authorize(Roles = nameof(KullaniciRolu.Admin))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? kararNotu)
    {
        var talep = await _context.IslemTalepleri.FirstOrDefaultAsync(t => t.Id == id);
        if (talep == null)
        {
            return NotFound();
        }

        var temizKararNotu = BosIseNull(kararNotu);
        if (string.IsNullOrWhiteSpace(temizKararNotu))
        {
            TempData["HataMesaji"] = "Talep reddedilirken kısa bir karar notu yazılmalıdır.";
            return RedirectToAction(nameof(Details), new { id = talep.Id });
        }

        if (temizKararNotu.Length > 500)
        {
            TempData["HataMesaji"] = "Karar notu en fazla 500 karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id = talep.Id });
        }

        if (talep.Durum != IslemTalepDurumu.Beklemede)
        {
            TempData["HataMesaji"] = "Bu talep daha önce sonuçlandırılmış.";
            return RedirectToAction(nameof(Details), new { id = talep.Id });
        }

        talep.Durum = IslemTalepDurumu.Reddedildi;
        talep.KararVerenKullaniciId = User.KullaniciIdGetir();
        talep.KararTarihi = DateTime.Now;
        talep.KararNotu = temizKararNotu;

        await _context.SaveChangesAsync();

        TempData["BasariMesaji"] = "Talep reddedildi.";
        return RedirectToAction(nameof(Details), new { id = talep.Id });
    }

    private async Task<IslemTalebi?> TalebiDetayIcinGetirAsync(int id)
    {
        return await _context.IslemTalepleri
            .AsNoTracking()
            .Include(t => t.Cihaz)
                .ThenInclude(c => c.Kategori)
            .Include(t => t.TalepEdenKullanici)
            .Include(t => t.KararVerenKullanici)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    private IslemTalebiDetayViewModel DetayModeliOlustur(IslemTalebi talep)
    {
        return new IslemTalebiDetayViewModel
        {
            Id = talep.Id,
            CihazId = talep.CihazId,
            CihazKodu = talep.Cihaz.CihazKodu,
            CihazAdi = talep.Cihaz.CihazAdi,
            KategoriAdi = talep.Cihaz.Kategori.Ad,
            MevcutCihazDurumu = EnumGorunumYardimcisi.CihazDurumEtiketi(talep.Cihaz.Durum),
            MevcutCihazDurumuCssSinifi = EnumGorunumYardimcisi.CihazDurumCssSinifi(talep.Cihaz.Durum),
            TalepEdenKullaniciAdi = talep.TalepEdenKullanici.AdSoyad,
            IslemTipi = EnumGorunumYardimcisi.IslemTipiEtiketi(talep.IslemTipi),
            IslemTipiCssSinifi = EnumGorunumYardimcisi.IslemTipiCssSinifi(talep.IslemTipi),
            Aciklama = talep.Aciklama,
            CihazDurumunuGuncelle = talep.CihazDurumunuGuncelle,
            TalepEdilenDurum = talep.TalepEdilenDurum.HasValue
                ? EnumGorunumYardimcisi.CihazDurumEtiketi(talep.TalepEdilenDurum.Value)
                : null,
            Durum = EnumGorunumYardimcisi.IslemTalepDurumuEtiketi(talep.Durum),
            DurumCssSinifi = EnumGorunumYardimcisi.IslemTalepDurumuCssSinifi(talep.Durum),
            TalepTarihi = talep.TalepTarihi,
            KararVerenKullaniciAdi = talep.KararVerenKullanici?.AdSoyad,
            KararTarihi = talep.KararTarihi,
            KararNotu = talep.KararNotu,
            OlusanIslemKaydiId = talep.OlusanIslemKaydiId,
            KararVerebilirMi = User.AdminMi() && talep.Durum == IslemTalepDurumu.Beklemede
        };
    }

    private void ModeliTamamla(IslemTalebiCreateViewModel model, Cihaz? cihaz = null)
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

    private bool TalebiGorebilirMi(IslemTalebi talep)
    {
        var kullaniciId = User.KullaniciIdGetir();
        return User.AdminMi() ||
            talep.TalepEdenKullaniciId == kullaniciId ||
            talep.Cihaz.EkleyenKullaniciId == kullaniciId;
    }

    private bool CihazdaDogrudanIslemAcabilirMi(Cihaz cihaz)
    {
        return User.AdminMi() || cihaz.EkleyenKullaniciId == User.KullaniciIdGetir();
    }

    private async Task<bool> BekleyenAyniTalepVarMiAsync(int cihazId, int kullaniciId)
    {
        return await _context.IslemTalepleri
            .AsNoTracking()
            .AnyAsync(t =>
                t.CihazId == cihazId &&
                t.TalepEdenKullaniciId == kullaniciId &&
                t.Durum == IslemTalepDurumu.Beklemede);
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

    private static string? BosIseNull(string? deger)
    {
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }
}
