namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class CihazListItemViewModel
{
    public int Id { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string KategoriAdi { get; set; } = string.Empty;

    public string Durum { get; set; } = string.Empty;

    public string DurumCssSinifi { get; set; } = "bg-secondary";

    public bool GarantiVarMi { get; set; }

    public DateTime? GarantiBitisTarihi { get; set; }

    public string EkleyenKullaniciAdi { get; set; } = string.Empty;

    public string? UstCihazAdi { get; set; }

    public bool DuzenleyebilirMi { get; set; }
}
