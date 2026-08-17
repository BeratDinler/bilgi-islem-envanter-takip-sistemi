using BilgiIslemEnvanterV2.Models.ViewModels;

namespace BilgiIslemEnvanterV2.Services;

public interface ITeknikOzellikService
{
    Task<List<TeknikOzellikDegerViewModel>> DegerleriHazirlaAsync(int cihazId, int kategoriId);

    Task<TeknikOzellikKaydetSonucu> KaydetAsync(TeknikOzellikKaydetViewModel model, int kategoriId);
}
