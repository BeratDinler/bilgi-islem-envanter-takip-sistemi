using BilgiIslemEnvanterV2.Data;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Services;

public class CihazKodService : ICihazKodService
{
    private const int KodSiraBasamakSayisi = 6;
    private readonly AppDbContext _context;

    public CihazKodService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<string> YeniKodOlusturAsync(int kategoriId)
    {
        var kategori = await _context.Kategoriler
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == kategoriId && k.AktifMi);

        if (kategori == null)
        {
            throw new InvalidOperationException("Seçilen kategori bulunamadı veya pasif durumda.");
        }

        var kodOnEki = kategori.KodOnEki.Trim().ToUpperInvariant();
        var kodBaslangici = $"{kodOnEki}-";

        // Aynı kategori ön ekiyle başlamayan kodları dikkate almıyorum.
        // Böylece Yazıcı kodları ile Kasa kodları birbirinin sıra numarasını etkilemez.
        var mevcutKodlar = await _context.Cihazlar
            .AsNoTracking()
            .Where(c => c.CihazKodu.StartsWith(kodBaslangici))
            .Select(c => c.CihazKodu)
            .ToListAsync();

        var sonSiraNo = mevcutKodlar
            .Select(SiraNoOku)
            .DefaultIfEmpty(0)
            .Max();

        var yeniSiraNo = sonSiraNo + 1;
        return $"{kodBaslangici}{yeniSiraNo.ToString($"D{KodSiraBasamakSayisi}")}";
    }

    private static int SiraNoOku(string cihazKodu)
    {
        var parcalar = cihazKodu.Split('-', StringSplitOptions.RemoveEmptyEntries);
        if (parcalar.Length < 2)
        {
            return 0;
        }

        return int.TryParse(parcalar[^1], out var siraNo) ? siraNo : 0;
    }
}
