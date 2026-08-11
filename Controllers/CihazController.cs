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
                    Aciklama = i.Aciklama,
                    Sonuc = i.Sonuc,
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

        model.DurumSecenekleri = new List<SelectListItem>
        {
            new("Aktif", CihazDurumu.Aktif.ToString()),
            new("Depoda", CihazDurumu.Depoda.ToString()),
            new("Arızalı", CihazDurumu.Arizali.ToString()),
            new("Hurda", CihazDurumu.Hurda.ToString())
        };

        model.UstCihazSecenekleri = await _context.Cihazlar
            .AsNoTracking()
            .Include(c => c.Kategori)
            .Where(c => c.Kategori.AktifMi && c.Kategori.AnaCihazOlabilirMi)
            .OrderBy(c => c.CihazKodu)
            .Select(c => new SelectListItem($"{c.CihazKodu} - {c.CihazAdi} ({c.Kategori.Ad})", c.Id.ToString()))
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
