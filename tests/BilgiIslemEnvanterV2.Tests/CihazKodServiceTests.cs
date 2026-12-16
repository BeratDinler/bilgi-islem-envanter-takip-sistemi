using BilgiIslemEnvanterV2.Services;

namespace BilgiIslemEnvanterV2.Tests;

public class CihazKodServiceTests
{
    [Fact]
    public async Task Kategoride_cihaz_yoksa_ilk_kod_uretilir()
    {
        using var context = TestVeritabani.Olustur();
        var servis = new CihazKodService(context);

        var kod = await servis.YeniKodOlusturAsync(TestVeritabani.KasaKategoriId);

        Assert.Equal("KSA-000001", kod);
    }

    [Fact]
    public async Task Yeni_kod_en_buyuk_sira_numarasinin_bir_fazlasidir()
    {
        using var context = TestVeritabani.Olustur();
        TestVeritabani.CihazEkle(context, "KSA-000001", TestVeritabani.AdminId);
        TestVeritabani.CihazEkle(context, "KSA-000007", TestVeritabani.AdminId);
        var servis = new CihazKodService(context);

        var kod = await servis.YeniKodOlusturAsync(TestVeritabani.KasaKategoriId);

        Assert.Equal("KSA-000008", kod);
    }

    [Fact]
    public async Task Baska_kategorinin_kodlari_sirayi_etkilemez()
    {
        using var context = TestVeritabani.Olustur();
        TestVeritabani.CihazEkle(context, "RAM-000005", TestVeritabani.AdminId, kategoriId: TestVeritabani.RamKategoriId);
        var servis = new CihazKodService(context);

        var kod = await servis.YeniKodOlusturAsync(TestVeritabani.KasaKategoriId);

        Assert.Equal("KSA-000001", kod);
    }

    [Fact]
    public async Task Pasif_kategori_icin_kod_uretilmez()
    {
        using var context = TestVeritabani.Olustur();
        var kategori = await context.Kategoriler.FindAsync(TestVeritabani.KasaKategoriId);
        kategori!.AktifMi = false;
        await context.SaveChangesAsync();
        var servis = new CihazKodService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => servis.YeniKodOlusturAsync(TestVeritabani.KasaKategoriId));
    }
}
