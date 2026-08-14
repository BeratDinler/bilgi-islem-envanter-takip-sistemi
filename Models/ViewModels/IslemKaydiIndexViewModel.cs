namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class IslemKaydiIndexViewModel
{
    public string? AramaMetni { get; set; }

    public int? CihazId { get; set; }

    public string? CihazBaslik { get; set; }

    public List<IslemKaydiListeItemViewModel> IslemKayitlari { get; set; } = new();
}

public class IslemKaydiListeItemViewModel
{
    public int Id { get; set; }

    public int CihazId { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string IslemTipi { get; set; } = string.Empty;

    public string IslemTipiCssSinifi { get; set; } = "bg-secondary";

    public string Aciklama { get; set; } = string.Empty;

    public bool DurumDegistiMi { get; set; }

    public string? OncekiDurum { get; set; }

    public string? SonrakiDurum { get; set; }

    public string IslemYapanKullaniciAdi { get; set; } = string.Empty;

    public DateTime IslemTarihi { get; set; }
}
