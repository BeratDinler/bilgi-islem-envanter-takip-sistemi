using BilgiIslemEnvanterV2.Controllers;
using BilgiIslemEnvanterV2.Models;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Tests;

public class IslemTalebiControllerTests
{
    private static IslemTalebi BekleyenTalepEkle(AppDbContextKapsami kapsam, IslemTipi islemTipi)
    {
        var talep = new IslemTalebi
        {
            CihazId = kapsam.Cihaz.Id,
            TalepEdenKullaniciId = TestVeritabani.PersonelBId,
            IslemTipi = islemTipi,
            Aciklama = "Yazıcı kağıt sıkıştırıyor.",
            CihazDurumunuGuncelle = true,
            TalepEdilenDurum = CihazDurumu.Arizali
        };

        kapsam.Context.IslemTalepleri.Add(talep);
        kapsam.Context.SaveChanges();
        return talep;
    }

    [Fact]
    public async Task Onaylanan_talep_islem_kaydina_donusur_ve_durumu_gunceller()
    {
        using var kapsam = new AppDbContextKapsami();
        var talep = BekleyenTalepEkle(kapsam, IslemTipi.ArizaKaydi);
        var controller = TestVeritabani.OturumAc(new IslemTalebiController(kapsam.Context), TestVeritabani.AdminId, KullaniciRolu.Admin);

        await controller.Onayla(talep.Id, "Uygun.");

        var guncelTalep = await kapsam.Context.IslemTalepleri.SingleAsync();
        var kayit = await kapsam.Context.IslemKayitlari.SingleAsync();
        Assert.Equal(IslemTalepDurumu.Onaylandi, guncelTalep.Durum);
        Assert.Equal(kayit.Id, guncelTalep.OlusanIslemKaydiId);
        Assert.Equal(TestVeritabani.PersonelBId, kayit.IslemYapanKullaniciId);
        Assert.Equal(CihazDurumu.Arizali, (await kapsam.Context.Cihazlar.FindAsync(kapsam.Cihaz.Id))!.Durum);
    }

    [Fact]
    public async Task Karar_notu_olmadan_talep_reddedilemez()
    {
        using var kapsam = new AppDbContextKapsami();
        var talep = BekleyenTalepEkle(kapsam, IslemTipi.PeriyodikBakim);
        var controller = TestVeritabani.OturumAc(new IslemTalebiController(kapsam.Context), TestVeritabani.AdminId, KullaniciRolu.Admin);

        await controller.Reddet(talep.Id, "   ");

        Assert.Equal(IslemTalepDurumu.Beklemede, (await kapsam.Context.IslemTalepleri.SingleAsync()).Durum);
        Assert.Empty(kapsam.Context.IslemKayitlari);
    }

    [Fact]
    public async Task Sonuclanmis_talep_ikinci_kez_onaylanmaz()
    {
        using var kapsam = new AppDbContextKapsami();
        var talep = BekleyenTalepEkle(kapsam, IslemTipi.ArizaKaydi);
        var controller = TestVeritabani.OturumAc(new IslemTalebiController(kapsam.Context), TestVeritabani.AdminId, KullaniciRolu.Admin);

        await controller.Onayla(talep.Id, null);
        await controller.Onayla(talep.Id, null);

        Assert.Single(kapsam.Context.IslemKayitlari);
    }

    // Personel A'nın eklediği bir cihaz için Personel B'nin açtığı talepleri test eder.
    public sealed class AppDbContextKapsami : IDisposable
    {
        public AppDbContextKapsami()
        {
            Context = TestVeritabani.Olustur();
            Cihaz = TestVeritabani.CihazEkle(Context, "KSA-000001", TestVeritabani.PersonelAId);
        }

        public Data.AppDbContext Context { get; }

        public Cihaz Cihaz { get; }

        public void Dispose() => Context.Dispose();
    }
}
