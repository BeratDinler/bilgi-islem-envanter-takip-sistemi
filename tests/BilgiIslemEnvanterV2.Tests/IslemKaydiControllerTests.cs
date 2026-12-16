using BilgiIslemEnvanterV2.Controllers;
using BilgiIslemEnvanterV2.Models.Enums;
using BilgiIslemEnvanterV2.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BilgiIslemEnvanterV2.Tests;

public class IslemKaydiControllerTests
{
    [Fact]
    public async Task Admin_baskasinin_ekledigi_cihaza_islem_kaydi_acabilir()
    {
        using var context = TestVeritabani.Olustur();
        var cihaz = TestVeritabani.CihazEkle(context, "KSA-000001", TestVeritabani.PersonelAId);
        var controller = TestVeritabani.OturumAc(new IslemKaydiController(context), TestVeritabani.AdminId, KullaniciRolu.Admin);

        var sonuc = await controller.Create(cihaz.Id);

        Assert.IsType<ViewResult>(sonuc);
    }

    [Fact]
    public async Task Personel_kendi_ekledigi_cihaza_islem_kaydi_acabilir()
    {
        using var context = TestVeritabani.Olustur();
        var cihaz = TestVeritabani.CihazEkle(context, "KSA-000001", TestVeritabani.PersonelAId);
        var controller = TestVeritabani.OturumAc(new IslemKaydiController(context), TestVeritabani.PersonelAId, KullaniciRolu.Personel);

        var sonuc = await controller.Create(cihaz.Id);

        Assert.IsType<ViewResult>(sonuc);
    }

    [Fact]
    public async Task Personel_baskasinin_cihazina_dogrudan_islem_kaydi_acamaz()
    {
        using var context = TestVeritabani.Olustur();
        var cihaz = TestVeritabani.CihazEkle(context, "KSA-000001", TestVeritabani.PersonelAId);
        var controller = TestVeritabani.OturumAc(new IslemKaydiController(context), TestVeritabani.PersonelBId, KullaniciRolu.Personel);

        var sonuc = await controller.Create(new IslemKaydiCreateViewModel
        {
            CihazId = cihaz.Id,
            IslemTipi = IslemTipi.PeriyodikBakim,
            Aciklama = "Toz temizliği yapıldı."
        });

        Assert.IsType<ForbidResult>(sonuc);
        Assert.Empty(context.IslemKayitlari);
    }

    [Theory]
    [InlineData(IslemTipi.ArizaKaydi, CihazDurumu.Arizali)]
    [InlineData(IslemTipi.HurdayaAyirma, CihazDurumu.Hurda)]
    public async Task Islem_tipi_cihaz_durumunu_otomatik_gunceller(IslemTipi islemTipi, CihazDurumu beklenenDurum)
    {
        using var context = TestVeritabani.Olustur();
        var cihaz = TestVeritabani.CihazEkle(context, "KSA-000001", TestVeritabani.AdminId);
        var controller = TestVeritabani.OturumAc(new IslemKaydiController(context), TestVeritabani.AdminId, KullaniciRolu.Admin);

        // Kullanıcı durum güncellemesini işaretlemese bile sistem zorunlu durumu uygular.
        var sonuc = await controller.Create(new IslemKaydiCreateViewModel
        {
            CihazId = cihaz.Id,
            IslemTipi = islemTipi,
            Aciklama = "Test işlemi",
            CihazDurumunuGuncelle = false
        });

        Assert.IsType<RedirectToActionResult>(sonuc);
        var kayit = await context.IslemKayitlari.SingleAsync();
        Assert.Equal(CihazDurumu.Aktif, kayit.OncekiDurum);
        Assert.Equal(beklenenDurum, kayit.SonrakiDurum);
        Assert.Equal(beklenenDurum, (await context.Cihazlar.FindAsync(cihaz.Id))!.Durum);
    }
}
