using System.Security.Claims;
using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using BilgiIslemEnvanterV2.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
                i.Aciklama.Contains(temizAramaMetni) ||
                (i.Sonuc != null && i.Sonuc.Contains(temizAramaMetni)));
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
                    IslemTipi = IslemTipiEtiketi(i.IslemTipi),
                    IslemTipiCssSinifi = IslemTipiCssSinifi(i.IslemTipi),
                    Aciklama = i.Aciklama,
                    Sonuc = i.Sonuc,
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
            MevcutDurum = DurumEtiketi(cihaz.Durum),
            IslemTipi = IslemTipi.Kontrol,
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

        if (!model.CihazDurumunuGuncelle)
        {
            model.YeniDurum = null;
        }

        if (!ModelState.IsValid)
        {
            ModeliTamamla(model, cihaz);
            return View(model);
        }

        var eskiDurum = cihaz.Durum;
        var sonucMetni = SonucMetniniHazirla(model.Sonuc, eskiDurum, model.YeniDurum);

        var islemKaydi = new IslemKaydi
        {
            CihazId = cihaz.Id,
            IslemYapanKullaniciId = OturumKullaniciIdGetir(),
            IslemTipi = model.IslemTipi,
            Aciklama = model.Aciklama.Trim(),
            Sonuc = sonucMetni,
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
            model.MevcutDurum = DurumEtiketi(cihaz.Durum);
        }

        model.IslemTipiSecenekleri = IslemTipiSecenekleriniGetir();
        model.DurumSecenekleri = DurumSecenekleriniGetir();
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

    private bool CihazIslemEkleyebilirMi(Cihaz cihaz)
    {
        return AdminMi() || cihaz.EkleyenKullaniciId == OturumKullaniciIdGetir();
    }

    private bool AdminMi()
    {
        return User.IsInRole(KullaniciRolu.Admin.ToString());
    }

    private static string? BosIseNull(string? deger)
    {
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }

    private static string? SonucMetniniHazirla(string? sonuc, CihazDurumu eskiDurum, CihazDurumu? yeniDurum)
    {
        var temizSonuc = BosIseNull(sonuc);
        if (!yeniDurum.HasValue || yeniDurum.Value == eskiDurum)
        {
            return temizSonuc;
        }

        var durumNotu = $"Cihaz durumu {DurumEtiketi(eskiDurum)} durumundan {DurumEtiketi(yeniDurum.Value)} durumuna güncellendi.";
        return temizSonuc == null
            ? durumNotu
            : $"{temizSonuc} {durumNotu}";
    }

    private static List<SelectListItem> IslemTipiSecenekleriniGetir()
    {
        return new List<SelectListItem>
        {
            new("Arıza", IslemTipi.Ariza.ToString()),
            new("Bakım", IslemTipi.Bakim.ToString()),
            new("Parça Değişimi", IslemTipi.ParcaDegisimi.ToString()),
            new("Yazılım Kurulumu", IslemTipi.YazilimKurulumu.ToString()),
            new("Kontrol", IslemTipi.Kontrol.ToString())
        };
    }

    private static List<SelectListItem> DurumSecenekleriniGetir()
    {
        return new List<SelectListItem>
        {
            new("Aktif", CihazDurumu.Aktif.ToString()),
            new("Depoda", CihazDurumu.Depoda.ToString()),
            new("Arızalı", CihazDurumu.Arizali.ToString()),
            new("Hurda", CihazDurumu.Hurda.ToString())
        };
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

    private static string IslemTipiEtiketi(IslemTipi islemTipi)
    {
        return islemTipi switch
        {
            IslemTipi.Ariza => "Arıza",
            IslemTipi.Bakim => "Bakım",
            IslemTipi.ParcaDegisimi => "Parça Değişimi",
            IslemTipi.YazilimKurulumu => "Yazılım Kurulumu",
            IslemTipi.Kontrol => "Kontrol",
            _ => islemTipi.ToString()
        };
    }

    private static string IslemTipiCssSinifi(IslemTipi islemTipi)
    {
        return islemTipi switch
        {
            IslemTipi.Ariza => "bg-danger",
            IslemTipi.Bakim => "bg-success",
            IslemTipi.ParcaDegisimi => "bg-warning text-dark",
            IslemTipi.YazilimKurulumu => "bg-primary",
            IslemTipi.Kontrol => "bg-secondary",
            _ => "bg-secondary"
        };
    }
}
