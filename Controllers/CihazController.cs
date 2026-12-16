using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Helpers;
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
    private readonly ITeknikOzellikService _teknikOzellikService;

    public CihazController(
        AppDbContext context,
        ICihazKodService cihazKodService,
        ITeknikOzellikService teknikOzellikService)
    {
        _context = context;
        _cihazKodService = cihazKodService;
        _teknikOzellikService = teknikOzellikService;
    }

    public async Task<IActionResult> Index(string? aramaMetni, int? kategoriId, string? kategoriAramaMetni, CihazDurumu? durum)
    {
        var durumSayilari = await _context.Cihazlar
            .AsNoTracking()
            .GroupBy(c => c.Durum)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        var toplamCihazSayisi = durumSayilari.Values.Sum();
        var kategoriSecenekleri = await KategoriSecenekleriniGetirAsync();
        var temizKategoriAramaMetni = BosIseNull(kategoriAramaMetni);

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
            temizKategoriAramaMetni = kategoriSecenekleri
                .FirstOrDefault(k => k.Value == kategoriId.Value.ToString())
                ?.Text;
        }
        else if (!string.IsNullOrWhiteSpace(temizKategoriAramaMetni))
        {
            sorgu = sorgu.Where(c =>
                c.Kategori.Ad.Contains(temizKategoriAramaMetni) ||
                c.Kategori.KodOnEki.Contains(temizKategoriAramaMetni));
        }

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(c => c.Durum == durum.Value);
        }

        var model = new CihazIndexViewModel
        {
            AramaMetni = aramaMetni,
            KategoriId = kategoriId,
            KategoriAramaMetni = temizKategoriAramaMetni,
            Durum = durum,
            ToplamCihazSayisi = toplamCihazSayisi,
            AktifCihazSayisi = DurumSayisiniGetir(durumSayilari, CihazDurumu.Aktif),
            ArizaliCihazSayisi = DurumSayisiniGetir(durumSayilari, CihazDurumu.Arizali),
            DepodakiCihazSayisi = DurumSayisiniGetir(durumSayilari, CihazDurumu.Depoda),
            KategoriSecenekleri = kategoriSecenekleri,
            DurumSecenekleri = EnumGorunumYardimcisi.CihazDurumSecenekleri(),
            Cihazlar = await sorgu
                .OrderByDescending(c => c.OlusturulmaTarihi)
                .Select(c => new CihazListItemViewModel
                {
                    Id = c.Id,
                    CihazKodu = c.CihazKodu,
                    CihazAdi = c.CihazAdi,
                    KategoriAdi = c.Kategori.Ad,
                    Durum = EnumGorunumYardimcisi.CihazDurumEtiketi(c.Durum),
                    DurumCssSinifi = EnumGorunumYardimcisi.CihazDurumCssSinifi(c.Durum),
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
    public async Task<IActionResult> Details(int id)
    {
        var cihaz = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .Include(c => c.EkleyenKullanici)
            .Include(c => c.UstCihaz)
                .ThenInclude(c => c!.Kategori)
            .Include(c => c.AltCihazlar)
                .ThenInclude(c => c.Kategori)
            .Include(c => c.IslemKayitlari)
                .ThenInclude(i => i.IslemYapanKullanici)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cihaz == null)
        {
            return NotFound();
        }

        var teknikOzellikler = await _teknikOzellikService.DegerleriHazirlaAsync(cihaz.Id, cihaz.KategoriId);
        var duzenleyebilirMi = CihazDuzenleyebilirMi(cihaz);
        var bekleyenIslemTalebiId = await BekleyenIslemTalebiIdGetirAsync(cihaz.Id, duzenleyebilirMi);

        var model = new CihazDetayViewModel
        {
            Id = cihaz.Id,
            CihazKodu = cihaz.CihazKodu,
            CihazAdi = cihaz.CihazAdi,
            KategoriAdi = cihaz.Kategori.Ad,
            Durum = EnumGorunumYardimcisi.CihazDurumEtiketi(cihaz.Durum),
            DurumCssSinifi = EnumGorunumYardimcisi.CihazDurumCssSinifi(cihaz.Durum),
            Marka = cihaz.Marka,
            ModelAdi = cihaz.ModelAdi,
            SeriNo = cihaz.SeriNo,
            GarantiVarMi = cihaz.GarantiVarMi,
            GarantiBitisTarihi = cihaz.GarantiBitisTarihi,
            OlusturulmaTarihi = cihaz.OlusturulmaTarihi,
            EkleyenKullaniciAdi = cihaz.EkleyenKullanici.AdSoyad,
            UstCihazId = cihaz.UstCihazId,
            UstCihazBilgisi = cihaz.UstCihaz != null
                ? $"{cihaz.UstCihaz.CihazKodu} - {cihaz.UstCihaz.CihazAdi} ({cihaz.UstCihaz.Kategori.Ad})"
                : null,
            DuzenleyebilirMi = duzenleyebilirMi,
            IslemTalebiOlusturabilirMi = !duzenleyebilirMi && !bekleyenIslemTalebiId.HasValue,
            BekleyenIslemTalebiId = bekleyenIslemTalebiId,
            TeknikOzellikler = teknikOzellikler,
            AltCihazlar = cihaz.AltCihazlar
                .OrderBy(c => c.CihazKodu)
                .Select(c => new CihazAltParcaViewModel
                {
                    Id = c.Id,
                    CihazKodu = c.CihazKodu,
                    CihazAdi = c.CihazAdi,
                    KategoriAdi = c.Kategori.Ad
                })
                .ToList(),
            IslemKayitlari = cihaz.IslemKayitlari
                .OrderByDescending(i => i.IslemTarihi)
                .Select(i => new IslemKaydiOzetViewModel
                {
                    IslemTipi = EnumGorunumYardimcisi.IslemTipiEtiketi(i.IslemTipi),
                    IslemTipiCssSinifi = EnumGorunumYardimcisi.IslemTipiCssSinifi(i.IslemTipi),
                    Aciklama = i.Aciklama,
                    DurumDegistiMi = i.OncekiDurum.HasValue && i.SonrakiDurum.HasValue,
                    OncekiDurum = i.OncekiDurum.HasValue ? EnumGorunumYardimcisi.CihazDurumEtiketi(i.OncekiDurum.Value) : null,
                    SonrakiDurum = i.SonrakiDurum.HasValue ? EnumGorunumYardimcisi.CihazDurumEtiketi(i.SonrakiDurum.Value) : null,
                    IslemYapanKullaniciAdi = i.IslemYapanKullanici.AdSoyad,
                    IslemTarihi = i.IslemTarihi
                })
                .ToList()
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

        await CihazIliskiKurallariniDogrulaAsync(model);

        if (!ModelState.IsValid)
        {
            await SecimListeleriniDoldurAsync(model);
            return View(model);
        }

        var kullaniciId = User.KullaniciIdGetir();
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
        return RedirectToAction(nameof(Details), new { id = cihaz.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var cihaz = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .Include(c => c.EkleyenKullanici)
            .Include(c => c.UstCihaz)
                .ThenInclude(c => c!.Kategori)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cihaz == null)
        {
            return NotFound();
        }

        if (!CihazDuzenleyebilirMi(cihaz))
        {
            return Forbid();
        }

        var model = new CihazEditViewModel
        {
            Id = cihaz.Id,
            CihazKodu = cihaz.CihazKodu,
            KategoriAdi = cihaz.Kategori.Ad,
            EkleyenKullaniciAdi = cihaz.EkleyenKullanici.AdSoyad,
            CihazAdi = cihaz.CihazAdi,
            Marka = cihaz.Marka,
            ModelAdi = cihaz.ModelAdi,
            SeriNo = cihaz.SeriNo,
            MevcutDurum = EnumGorunumYardimcisi.CihazDurumEtiketi(cihaz.Durum),
            GarantiVarMi = cihaz.GarantiVarMi,
            GarantiBitisTarihi = cihaz.GarantiBitisTarihi,
            UstCihazId = cihaz.UstCihazId,
            UstCihazBilgisi = UstCihazBilgisiGetir(cihaz.UstCihaz),
            UstCihazaBaglanabilirMi = cihaz.Kategori.UstCihazaBaglanabilirMi
        };

        CihazEditModeliniTamamla(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CihazEditViewModel model)
    {
        // Formdan gelen Id ile gerçek cihaz kaydını yeniden okuyorum.
        // Böylece kullanıcı formda olmayan sistem alanlarını değiştirmeye çalışsa bile dikkate almıyorum.
        var cihaz = await _context.Cihazlar
            .Include(c => c.Kategori)
            .Include(c => c.EkleyenKullanici)
            .Include(c => c.UstCihaz)
                .ThenInclude(c => c!.Kategori)
            .FirstOrDefaultAsync(c => c.Id == model.Id);

        if (cihaz == null)
        {
            return NotFound();
        }

        if (!CihazDuzenleyebilirMi(cihaz))
        {
            return Forbid();
        }

        if (!model.GarantiVarMi)
        {
            model.GarantiBitisTarihi = null;
        }

        if (!cihaz.Kategori.UstCihazaBaglanabilirMi)
        {
            model.UstCihazId = null;
        }

        await CihazEditIliskisiniDogrulaAsync(cihaz, model.UstCihazId);

        if (!ModelState.IsValid)
        {
            CihazEditModeliniTamamla(model, cihaz);
            return View(model);
        }

        cihaz.CihazAdi = model.CihazAdi.Trim();
        cihaz.Marka = BosIseNull(model.Marka);
        cihaz.ModelAdi = BosIseNull(model.ModelAdi);
        cihaz.SeriNo = BosIseNull(model.SeriNo);
        cihaz.GarantiVarMi = model.GarantiVarMi;
        cihaz.GarantiBitisTarihi = model.GarantiBitisTarihi;
        cihaz.UstCihazId = model.UstCihazId;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Cihaz güncellenirken beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.");
            CihazEditModeliniTamamla(model, cihaz);
            return View(model);
        }

        TempData["BasariMesaji"] = $"{cihaz.CihazKodu} kodlu cihaz bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = cihaz.Id });
    }

    [HttpGet]
    public async Task<IActionResult> UstCihazAra(string? arama, int? haricCihazId)
    {
        // Üst cihaz listesini sayfaya komple basmak yerine arama geldikçe küçük sonuç listesi döndürüyorum.
        // Envanter büyüdüğünde hem ekran daha kullanışlı kalır hem de gereksiz veri taşınmaz.
        if (string.IsNullOrWhiteSpace(arama) || arama.Trim().Length < 2)
        {
            return Json(Array.Empty<object>());
        }

        var temizArama = arama.Trim();
        var sonuc = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .Where(c => c.Kategori.AktifMi && c.Kategori.AnaCihazOlabilirMi)
            .Where(c => !haricCihazId.HasValue || c.Id != haricCihazId.Value)
            .Where(c =>
                c.CihazKodu.Contains(temizArama) ||
                c.CihazAdi.Contains(temizArama) ||
                (c.SeriNo != null && c.SeriNo.Contains(temizArama)))
            .OrderBy(c => c.CihazKodu)
            .Take(20)
            .Select(c => new
            {
                id = c.Id,
                text = $"{c.CihazKodu} - {c.CihazAdi} ({c.Kategori.Ad})"
            })
            .ToListAsync();

        return Json(sonuc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TeknikOzellikKaydet(TeknikOzellikKaydetViewModel model)
    {
        var cihaz = await _context.Cihazlar
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == model.CihazId);

        if (cihaz == null)
        {
            return NotFound();
        }

        if (!CihazDuzenleyebilirMi(cihaz))
        {
            return Forbid();
        }

        var kaydetSonucu = await _teknikOzellikService.KaydetAsync(model, cihaz.KategoriId);
        if (!kaydetSonucu.Basarili)
        {
            TempData["HataMesaji"] = kaydetSonucu.HataMesaji;
            return RedirectToAction(nameof(Details), new { id = cihaz.Id });
        }
        TempData["BasariMesaji"] = "Teknik özellikler güncellendi.";

        return RedirectToAction(nameof(Details), new { id = cihaz.Id });
    }

    private async Task SecimListeleriniDoldurAsync(CihazCreateViewModel model)
    {
        model.KategoriSecenekleri = await KategoriSecenekleriniGetirAsync();
        model.KategoriIliskiKurallari = await KategoriIliskiKurallariniGetirAsync();
        model.DurumSecenekleri = EnumGorunumYardimcisi.CihazDurumSecenekleri();
    }

    private void CihazEditModeliniTamamla(CihazEditViewModel model, Cihaz? cihaz = null)
    {
        if (cihaz != null)
        {
            model.CihazKodu = cihaz.CihazKodu;
            model.KategoriAdi = cihaz.Kategori.Ad;
            model.EkleyenKullaniciAdi = cihaz.EkleyenKullanici.AdSoyad;
            model.UstCihazaBaglanabilirMi = cihaz.Kategori.UstCihazaBaglanabilirMi;
            model.UstCihazBilgisi = UstCihazBilgisiGetir(cihaz.UstCihaz);
            model.MevcutDurum = EnumGorunumYardimcisi.CihazDurumEtiketi(cihaz.Durum);
        }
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

    private async Task<List<KategoriIliskiKuralViewModel>> KategoriIliskiKurallariniGetirAsync()
    {
        return await _context.Kategoriler
            .AsNoTracking()
            .Where(k => k.AktifMi)
            .Select(k => new KategoriIliskiKuralViewModel
            {
                KategoriId = k.Id,
                KodOnEki = k.KodOnEki,
                AnaCihazOlabilirMi = k.AnaCihazOlabilirMi,
                UstCihazaBaglanabilirMi = k.UstCihazaBaglanabilirMi
            })
            .ToListAsync();
    }

    private async Task CihazIliskiKurallariniDogrulaAsync(CihazCreateViewModel model)
    {
        if (model.KategoriId <= 0)
        {
            return;
        }

        var kategori = await _context.Kategoriler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == model.KategoriId && k.AktifMi);

        if (kategori == null)
        {
            ModelState.AddModelError(nameof(model.KategoriId), "Seçilen kategori bulunamadı.");
            return;
        }

        if (!model.UstCihazId.HasValue)
        {
            return;
        }

        // Form devre dışı bıraksa bile POST isteği dışarıdan değiştirilebilir.
        // Bu yüzden cihaz ilişkisi sunucu tarafında da tekrar kontrol edilir.
        if (!kategori.UstCihazaBaglanabilirMi)
        {
            ModelState.AddModelError(nameof(model.UstCihazId), "Seçilen kategori bir ana cihaza bağlanamaz.");
            return;
        }

        var ustCihaz = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .FirstOrDefaultAsync(c => c.Id == model.UstCihazId.Value);

        if (ustCihaz == null)
        {
            ModelState.AddModelError(nameof(model.UstCihazId), "Seçilen ana cihaz bulunamadı.");
            return;
        }

        if (!ustCihaz.Kategori.AnaCihazOlabilirMi)
        {
            ModelState.AddModelError(nameof(model.UstCihazId), "Seçilen cihaz ana cihaz olarak kullanılamaz.");
        }
    }

    private async Task CihazEditIliskisiniDogrulaAsync(Cihaz cihaz, int? ustCihazId)
    {
        // Arayüzde alan kapalı olsa bile son karar burada verilir.
        // MVC'de güvenilir kontrol Controller/ModelState tarafında yapılmalı.
        if (!ustCihazId.HasValue)
        {
            return;
        }

        if (!cihaz.Kategori.UstCihazaBaglanabilirMi)
        {
            ModelState.AddModelError(nameof(CihazEditViewModel.UstCihazId), "Bu kategori için ana cihaz seçimi yapılamaz.");
            return;
        }

        if (ustCihazId.Value == cihaz.Id)
        {
            ModelState.AddModelError(nameof(CihazEditViewModel.UstCihazId), "Bir cihaz kendi üst cihazı olamaz.");
            return;
        }

        var ustCihaz = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .FirstOrDefaultAsync(c => c.Id == ustCihazId.Value);

        if (ustCihaz == null)
        {
            ModelState.AddModelError(nameof(CihazEditViewModel.UstCihazId), "Seçilen ana cihaz bulunamadı.");
            return;
        }

        if (!ustCihaz.Kategori.AnaCihazOlabilirMi)
        {
            ModelState.AddModelError(nameof(CihazEditViewModel.UstCihazId), "Seçilen cihaz ana cihaz olarak kullanılamaz.");
        }
    }

    private bool CihazDuzenleyebilirMi(Cihaz cihaz)
    {
        return User.AdminMi() || cihaz.EkleyenKullaniciId == User.KullaniciIdGetir();
    }

    private async Task<int?> BekleyenIslemTalebiIdGetirAsync(int cihazId, bool cihazDuzenleyebilirMi)
    {
        if (cihazDuzenleyebilirMi)
        {
            return null;
        }

        var kullaniciId = User.KullaniciIdGetir();
        return await _context.IslemTalepleri
            .AsNoTracking()
            .Where(t =>
                t.CihazId == cihazId &&
                t.TalepEdenKullaniciId == kullaniciId &&
                t.Durum == IslemTalepDurumu.Beklemede)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync();
    }

    private static int DurumSayisiniGetir(
        IReadOnlyDictionary<CihazDurumu, int> durumSayilari,
        CihazDurumu durum)
    {
        return durumSayilari.TryGetValue(durum, out var sayi) ? sayi : 0;
    }

    private static string? UstCihazBilgisiGetir(Cihaz? ustCihaz)
    {
        return ustCihaz == null
            ? null
            : $"{ustCihaz.CihazKodu} - {ustCihaz.CihazAdi} ({ustCihaz.Kategori.Ad})";
    }

    private static string? BosIseNull(string? deger)
    {
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }

}
