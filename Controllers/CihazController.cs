using System.Globalization;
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

    public async Task<IActionResult> Index(string? aramaMetni, int? kategoriId, CihazDurumu? durum)
    {
        var durumSayilari = await _context.Cihazlar
            .AsNoTracking()
            .GroupBy(c => c.Durum)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        var toplamCihazSayisi = durumSayilari.Values.Sum();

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

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(c => c.Durum == durum.Value);
        }

        var kullaniciId = OturumKullaniciIdGetir();
        var adminMi = AdminMi();

        var model = new CihazIndexViewModel
        {
            AramaMetni = aramaMetni,
            KategoriId = kategoriId,
            Durum = durum,
            ToplamCihazSayisi = toplamCihazSayisi,
            AktifCihazSayisi = DurumSayisiniGetir(durumSayilari, CihazDurumu.Aktif),
            ArizaliCihazSayisi = DurumSayisiniGetir(durumSayilari, CihazDurumu.Arizali),
            DepodakiCihazSayisi = DurumSayisiniGetir(durumSayilari, CihazDurumu.Depoda),
            KategoriSecenekleri = await KategoriSecenekleriniGetirAsync(),
            DurumSecenekleri = DurumSecenekleriniGetir(),
            Cihazlar = await sorgu
                .OrderByDescending(c => c.OlusturulmaTarihi)
                .Select(c => new CihazListItemViewModel
                {
                    Id = c.Id,
                    CihazKodu = c.CihazKodu,
                    CihazAdi = c.CihazAdi,
                    KategoriAdi = c.Kategori.Ad,
                    Durum = DurumEtiketi(c.Durum),
                    DurumCssSinifi = DurumCssSinifi(c.Durum),
                    GarantiVarMi = c.GarantiVarMi,
                    GarantiBitisTarihi = c.GarantiBitisTarihi,
                    EkleyenKullaniciAdi = c.EkleyenKullanici.AdSoyad,
                    UstCihazAdi = c.UstCihaz != null ? c.UstCihaz.CihazAdi : null,
                    DuzenleyebilirMi = adminMi || c.EkleyenKullaniciId == kullaniciId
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

        var teknikOzellikler = await TeknikOzellikleriHazirlaAsync(cihaz.Id, cihaz.KategoriId);

        var model = new CihazDetayViewModel
        {
            Id = cihaz.Id,
            CihazKodu = cihaz.CihazKodu,
            CihazAdi = cihaz.CihazAdi,
            KategoriAdi = cihaz.Kategori.Ad,
            Durum = DurumEtiketi(cihaz.Durum),
            DurumCssSinifi = DurumCssSinifi(cihaz.Durum),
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
            DuzenleyebilirMi = CihazDuzenleyebilirMi(cihaz),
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
                    IslemTipi = IslemTipiEtiketi(i.IslemTipi),
                    IslemTipiCssSinifi = IslemTipiCssSinifi(i.IslemTipi),
                    Aciklama = i.Aciklama,
                    DurumDegistiMi = i.OncekiDurum.HasValue && i.SonrakiDurum.HasValue,
                    OncekiDurum = i.OncekiDurum.HasValue ? DurumEtiketi(i.OncekiDurum.Value) : null,
                    SonrakiDurum = i.SonrakiDurum.HasValue ? DurumEtiketi(i.SonrakiDurum.Value) : null,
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
            Durum = cihaz.Durum,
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
        // Formdan gelen Id ile gercek cihaz kaydini yeniden okuyorum.
        // Boylece kullanici formda olmayan sistem alanlarini degistirmeye calissa bile dikkate almiyorum.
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
        cihaz.Durum = model.Durum;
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
        // Ust cihaz listesini sayfaya komple basmak yerine arama geldikce kucuk sonuc listesi donduruyorum.
        // Envanter buyudugunde hem ekran daha kullanisli kalir hem de gereksiz veri tasinmaz.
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

        var tanimlar = await _context.KategoriTeknikOzellikTanimlari
            .Include(t => t.Secenekler)
            .Where(t => t.KategoriId == cihaz.KategoriId && t.AktifMi)
            .OrderBy(t => t.SiraNo)
            .ToListAsync();

        var dogrulanmisDegerler = new Dictionary<int, string?>();
        foreach (var tanim in tanimlar)
        {
            var gelenDeger = model.TeknikOzellikler
                .FirstOrDefault(t => t.TanimId == tanim.Id)
                ?.Deger;

            var dogrulamaSonucu = TeknikOzellikDegeriniDogrula(tanim, gelenDeger);
            if (!dogrulamaSonucu.Gecerli)
            {
                TempData["HataMesaji"] = dogrulamaSonucu.HataMesaji;
                return RedirectToAction(nameof(Details), new { id = cihaz.Id });
            }

            dogrulanmisDegerler[tanim.Id] = dogrulamaSonucu.Deger;
        }

        var tanimIdleri = tanimlar.Select(t => t.Id).ToList();
        var mevcutDegerler = await _context.CihazTeknikOzellikDegerleri
            .Where(d => d.CihazId == cihaz.Id && tanimIdleri.Contains(d.KategoriTeknikOzellikTanimiId))
            .ToDictionaryAsync(d => d.KategoriTeknikOzellikTanimiId);

        foreach (var tanim in tanimlar)
        {
            var temizDeger = dogrulanmisDegerler[tanim.Id];
            mevcutDegerler.TryGetValue(tanim.Id, out var mevcutDeger);

            if (temizDeger == null)
            {
                if (mevcutDeger != null)
                {
                    _context.CihazTeknikOzellikDegerleri.Remove(mevcutDeger);
                }

                continue;
            }

            if (mevcutDeger != null)
            {
                mevcutDeger.Deger = temizDeger;
                mevcutDeger.GuncellenmeTarihi = DateTime.Now;
                continue;
            }

            _context.CihazTeknikOzellikDegerleri.Add(new CihazTeknikOzellikDegeri
            {
                CihazId = cihaz.Id,
                KategoriTeknikOzellikTanimiId = tanim.Id,
                Deger = temizDeger,
                GuncellenmeTarihi = DateTime.Now
            });
        }

        await _context.SaveChangesAsync();
        TempData["BasariMesaji"] = "Teknik özellikler güncellendi.";

        return RedirectToAction(nameof(Details), new { id = cihaz.Id });
    }

    private async Task SecimListeleriniDoldurAsync(CihazCreateViewModel model)
    {
        model.KategoriSecenekleri = await KategoriSecenekleriniGetirAsync();
        model.KategoriIliskiKurallari = await KategoriIliskiKurallariniGetirAsync();
        model.DurumSecenekleri = DurumSecenekleriniGetir();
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
        }

        model.DurumSecenekleri = DurumSecenekleriniGetir();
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

    private async Task<List<TeknikOzellikDegerViewModel>> TeknikOzellikleriHazirlaAsync(int cihazId, int kategoriId)
    {
        var tanimlar = await _context.KategoriTeknikOzellikTanimlari
            .AsNoTracking()
            .Include(t => t.Secenekler)
            .Where(t => t.KategoriId == kategoriId && t.AktifMi)
            .OrderBy(t => t.SiraNo)
            .ThenBy(t => t.AlanAdi)
            .ToListAsync();

        var tanimIdleri = tanimlar.Select(t => t.Id).ToList();
        var degerler = await _context.CihazTeknikOzellikDegerleri
            .AsNoTracking()
            .Where(d => d.CihazId == cihazId && tanimIdleri.Contains(d.KategoriTeknikOzellikTanimiId))
            .ToDictionaryAsync(d => d.KategoriTeknikOzellikTanimiId, d => d.Deger);

        return tanimlar
            .Select(t => new TeknikOzellikDegerViewModel
            {
                TanimId = t.Id,
                AlanAdi = t.AlanAdi,
                YardimciMetin = t.YardimciMetin,
                AlanTipi = t.AlanTipi,
                Birim = t.Birim,
                Deger = degerler.TryGetValue(t.Id, out var deger) ? deger : null,
                ZorunluMu = t.ZorunluMu,
                Secenekler = t.Secenekler
                    .Where(s => s.AktifMi)
                    .OrderBy(s => s.SiraNo)
                    .Select(s => new TeknikOzellikSecenekViewModel { Deger = s.Deger })
                    .ToList()
            })
            .ToList();
    }

    private static TeknikOzellikDogrulamaSonucu TeknikOzellikDegeriniDogrula(
        KategoriTeknikOzellikTanimi tanim,
        string? gelenDeger)
    {
        var temizDeger = BosIseNull(gelenDeger);
        if (temizDeger == null)
        {
            return TeknikOzellikDogrulamaSonucu.Basarili(null);
        }

        return tanim.AlanTipi switch
        {
            TeknikOzellikAlanTipi.Metin => TeknikOzellikDogrulamaSonucu.Basarili(temizDeger),
            TeknikOzellikAlanTipi.Sayi => SayiDegeriniDogrula(tanim, temizDeger),
            TeknikOzellikAlanTipi.Secim => SecimDegeriniDogrula(tanim, temizDeger),
            TeknikOzellikAlanTipi.EvetHayir => EvetHayirDegeriniDogrula(tanim, temizDeger),
            _ => TeknikOzellikDogrulamaSonucu.Hatali($"{tanim.AlanAdi} için geçersiz alan tipi tanımlanmış.")
        };
    }

    private static TeknikOzellikDogrulamaSonucu SayiDegeriniDogrula(
        KategoriTeknikOzellikTanimi tanim,
        string temizDeger)
    {
        var normalizeDeger = temizDeger.Replace(',', '.');
        if (!decimal.TryParse(normalizeDeger, NumberStyles.Number, CultureInfo.InvariantCulture, out var sayi))
        {
            return TeknikOzellikDogrulamaSonucu.Hatali($"{tanim.AlanAdi} sayısal bir değer olmalıdır.");
        }

        if (sayi < 0)
        {
            return TeknikOzellikDogrulamaSonucu.Hatali($"{tanim.AlanAdi} negatif olamaz.");
        }

        return TeknikOzellikDogrulamaSonucu.Basarili(sayi.ToString("0.##", CultureInfo.InvariantCulture));
    }

    private static TeknikOzellikDogrulamaSonucu SecimDegeriniDogrula(
        KategoriTeknikOzellikTanimi tanim,
        string temizDeger)
    {
        var secenek = tanim.Secenekler
            .Where(s => s.AktifMi)
            .FirstOrDefault(s => string.Equals(s.Deger, temizDeger, StringComparison.OrdinalIgnoreCase));

        if (secenek == null)
        {
            return TeknikOzellikDogrulamaSonucu.Hatali($"{tanim.AlanAdi} için listede olmayan bir değer seçilemez.");
        }

        return TeknikOzellikDogrulamaSonucu.Basarili(secenek.Deger);
    }

    private static TeknikOzellikDogrulamaSonucu EvetHayirDegeriniDogrula(
        KategoriTeknikOzellikTanimi tanim,
        string temizDeger)
    {
        if (string.Equals(temizDeger, "Evet", StringComparison.OrdinalIgnoreCase))
        {
            return TeknikOzellikDogrulamaSonucu.Basarili("Evet");
        }

        if (string.Equals(temizDeger, "Hayır", StringComparison.OrdinalIgnoreCase))
        {
            return TeknikOzellikDogrulamaSonucu.Basarili("Hayır");
        }

        return TeknikOzellikDogrulamaSonucu.Hatali($"{tanim.AlanAdi} için sadece Evet veya Hayır seçilebilir.");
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
        // Arayuzde alan kapali olsa bile son karar burada verilir.
        // MVC'de guvenilir kontrol Controller/ModelState tarafinda yapilmali.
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
        return AdminMi() || cihaz.EkleyenKullaniciId == OturumKullaniciIdGetir();
    }

    private bool AdminMi()
    {
        return User.IsInRole(KullaniciRolu.Admin.ToString());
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

    private static string DurumCssSinifi(CihazDurumu durum)
    {
        return durum switch
        {
            CihazDurumu.Aktif => "bg-success",
            CihazDurumu.Depoda => "bg-warning text-dark",
            CihazDurumu.Arizali => "bg-danger",
            CihazDurumu.Hurda => "bg-dark",
            _ => "bg-secondary"
        };
    }

    private static string IslemTipiEtiketi(IslemTipi islemTipi)
    {
        return islemTipi switch
        {
            IslemTipi.Ariza => "Arıza Bildirimi",
            IslemTipi.Bakim => "Bakım / Onarım",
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

    private sealed record TeknikOzellikDogrulamaSonucu(bool Gecerli, string? Deger, string? HataMesaji)
    {
        public static TeknikOzellikDogrulamaSonucu Basarili(string? deger)
        {
            return new TeknikOzellikDogrulamaSonucu(true, deger, null);
        }

        public static TeknikOzellikDogrulamaSonucu Hatali(string hataMesaji)
        {
            return new TeknikOzellikDogrulamaSonucu(false, null, hataMesaji);
        }
    }
}
