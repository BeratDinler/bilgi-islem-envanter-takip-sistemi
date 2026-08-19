using System.Globalization;
using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using BilgiIslemEnvanterV2.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Services;

public class TeknikOzellikService : ITeknikOzellikService
{
    private readonly AppDbContext _context;

    public TeknikOzellikService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<TeknikOzellikDegerViewModel>> DegerleriHazirlaAsync(int cihazId, int kategoriId)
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

    public async Task<TeknikOzellikKaydetSonucu> KaydetAsync(TeknikOzellikKaydetViewModel model, int kategoriId)
    {
        var tanimlar = await _context.KategoriTeknikOzellikTanimlari
            .Include(t => t.Secenekler)
            .Where(t => t.KategoriId == kategoriId && t.AktifMi)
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
                return TeknikOzellikKaydetSonucu.HataliSonuc(dogrulamaSonucu.HataMesaji!);
            }

            dogrulanmisDegerler[tanim.Id] = dogrulamaSonucu.Deger;
        }

        var tanimIdleri = tanimlar.Select(t => t.Id).ToList();
        var mevcutDegerler = await _context.CihazTeknikOzellikDegerleri
            .Where(d => d.CihazId == model.CihazId && tanimIdleri.Contains(d.KategoriTeknikOzellikTanimiId))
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
                CihazId = model.CihazId,
                KategoriTeknikOzellikTanimiId = tanim.Id,
                Deger = temizDeger,
                GuncellenmeTarihi = DateTime.Now
            });
        }

        await _context.SaveChangesAsync();
        return TeknikOzellikKaydetSonucu.BasariliSonuc();
    }

    private static TeknikOzellikDogrulamaSonucu TeknikOzellikDegeriniDogrula(
        KategoriTeknikOzellikTanimi tanim,
        string? gelenDeger)
    {
        var temizDeger = BosIseNull(gelenDeger);
        if (temizDeger == null)
        {
            if (tanim.ZorunluMu)
            {
                return TeknikOzellikDogrulamaSonucu.Hatali($"{tanim.AlanAdi} boş bırakılamaz.");
            }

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

    private static string? BosIseNull(string? deger)
    {
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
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
