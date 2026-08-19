using BilgiIslemEnvanterV2.Models.Enums;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class CihazDetayViewModel
{
    public int Id { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string KategoriAdi { get; set; } = string.Empty;

    public string Durum { get; set; } = string.Empty;

    public string DurumCssSinifi { get; set; } = "bg-secondary";

    public string? Marka { get; set; }

    public string? ModelAdi { get; set; }

    public string? SeriNo { get; set; }

    public bool GarantiVarMi { get; set; }

    public DateTime? GarantiBitisTarihi { get; set; }

    public DateTime OlusturulmaTarihi { get; set; }

    public string EkleyenKullaniciAdi { get; set; } = string.Empty;

    public int? UstCihazId { get; set; }

    public string? UstCihazBilgisi { get; set; }

    public bool DuzenleyebilirMi { get; set; }

    public bool IslemTalebiOlusturabilirMi { get; set; }

    public int? BekleyenIslemTalebiId { get; set; }

    public List<CihazAltParcaViewModel> AltCihazlar { get; set; } = new();

    public List<TeknikOzellikDegerViewModel> TeknikOzellikler { get; set; } = new();

    public List<IslemKaydiOzetViewModel> IslemKayitlari { get; set; } = new();
}

public class CihazAltParcaViewModel
{
    public int Id { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string KategoriAdi { get; set; } = string.Empty;
}

public class TeknikOzellikDegerViewModel
{
    public int TanimId { get; set; }

    public string AlanAdi { get; set; } = string.Empty;

    public string? YardimciMetin { get; set; }

    public TeknikOzellikAlanTipi AlanTipi { get; set; } = TeknikOzellikAlanTipi.Metin;

    public string? Birim { get; set; }

    public string? Deger { get; set; }

    public bool ZorunluMu { get; set; }

    public List<TeknikOzellikSecenekViewModel> Secenekler { get; set; } = new();
}

public class TeknikOzellikSecenekViewModel
{
    public string Deger { get; set; } = string.Empty;
}

public class IslemKaydiOzetViewModel
{
    public string IslemTipi { get; set; } = string.Empty;

    public string IslemTipiCssSinifi { get; set; } = "bg-secondary";

    public string Aciklama { get; set; } = string.Empty;

    public bool DurumDegistiMi { get; set; }

    public string? OncekiDurum { get; set; }

    public string? SonrakiDurum { get; set; }

    public string IslemYapanKullaniciAdi { get; set; } = string.Empty;

    public DateTime IslemTarihi { get; set; }
}
