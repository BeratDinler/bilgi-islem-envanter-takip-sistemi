using BilgiIslemEnvanterV2.Controllers;
using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Models.Enums;
using BilgiIslemEnvanterV2.Models.ViewModels;
using BilgiIslemEnvanterV2.Services;
using Microsoft.AspNetCore.Mvc;

namespace BilgiIslemEnvanterV2.Tests;

public class CihazControllerTests
{
    private static CihazController ControllerOlustur(AppDbContext context, int kullaniciId, KullaniciRolu rol)
    {
        var controller = new CihazController(context, new CihazKodService(context), new TeknikOzellikService(context));
        return TestVeritabani.OturumAc(controller, kullaniciId, rol);
    }

    [Fact]
    public async Task Genel_bilgi_duzenleme_cihaz_durumunu_degistirmez()
    {
        using var context = TestVeritabani.Olustur();
        var cihaz = TestVeritabani.CihazEkle(context, "KSA-000001", TestVeritabani.AdminId, CihazDurumu.Arizali);
        var controller = ControllerOlustur(context, TestVeritabani.AdminId, KullaniciRolu.Admin);

        var sonuc = await controller.Edit(new CihazEditViewModel
        {
            Id = cihaz.Id,
            CihazAdi = "Poliklinik PC",
            Marka = "Dell"
        });

        Assert.IsType<RedirectToActionResult>(sonuc);
        var guncel = (await context.Cihazlar.FindAsync(cihaz.Id))!;
        Assert.Equal("Poliklinik PC", guncel.CihazAdi);
        Assert.Equal("Dell", guncel.Marka);
        Assert.Equal(CihazDurumu.Arizali, guncel.Durum);
    }

    [Fact]
    public async Task Personel_baskasinin_cihazini_duzenleyemez()
    {
        using var context = TestVeritabani.Olustur();
        var cihaz = TestVeritabani.CihazEkle(context, "KSA-000001", TestVeritabani.PersonelAId);
        var controller = ControllerOlustur(context, TestVeritabani.PersonelBId, KullaniciRolu.Personel);

        var sonuc = await controller.Edit(new CihazEditViewModel { Id = cihaz.Id, CihazAdi = "Değiştirilmiş ad" });

        Assert.IsType<ForbidResult>(sonuc);
        Assert.Equal("Test cihazı KSA-000001", (await context.Cihazlar.FindAsync(cihaz.Id))!.CihazAdi);
    }
}
