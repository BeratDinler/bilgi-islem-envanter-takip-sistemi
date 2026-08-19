using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class IslemTalebiIndexViewModel
{
    public string? AramaMetni { get; set; }

    public IslemTalepDurumu? Durum { get; set; }

    public int? CihazId { get; set; }

    public string? CihazBaslik { get; set; }

    public bool AdminGorunumuMu { get; set; }

    public List<SelectListItem> DurumSecenekleri { get; set; } = new();

    public List<IslemTalebiListeItemViewModel> Talepler { get; set; } = new();
}

public class IslemTalebiListeItemViewModel
{
    public int Id { get; set; }

    public int CihazId { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string IslemTipi { get; set; } = string.Empty;

    public string IslemTipiCssSinifi { get; set; } = "bg-secondary";

    public string Aciklama { get; set; } = string.Empty;

    public bool CihazDurumunuGuncelle { get; set; }

    public string? TalepEdilenDurum { get; set; }

    public string Durum { get; set; } = string.Empty;

    public string DurumCssSinifi { get; set; } = "bg-secondary";

    public string TalepEdenKullaniciAdi { get; set; } = string.Empty;

    public string? KullaniciIliskisi { get; set; }

    public DateTime TalepTarihi { get; set; }
}

public class IslemTalebiCreateViewModel : IValidatableObject
{
    public int CihazId { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string KategoriAdi { get; set; } = string.Empty;

    public string MevcutDurum { get; set; } = string.Empty;

    [Required(ErrorMessage = "İşlem tipi seçilmelidir.")]
    [Display(Name = "İşlem Tipi")]
    public IslemTipi? IslemTipi { get; set; }

    [Required(ErrorMessage = "Talep açıklaması zorunludur.")]
    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string Aciklama { get; set; } = string.Empty;

    [Display(Name = "Cihaz durumunun güncellenmesini talep et")]
    public bool CihazDurumunuGuncelle { get; set; }

    [Display(Name = "Talep Edilen Durum")]
    public CihazDurumu? YeniDurum { get; set; }

    public List<SelectListItem> IslemTipiSecenekleri { get; set; } = new();

    public List<SelectListItem> DurumSecenekleri { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CihazDurumunuGuncelle && YeniDurum == null)
        {
            yield return new ValidationResult(
                "Cihaz durumu güncellenecekse yeni durum seçilmelidir.",
                new[] { nameof(YeniDurum) });
        }
    }
}

public class IslemTalebiDetayViewModel
{
    public int Id { get; set; }

    public int CihazId { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string KategoriAdi { get; set; } = string.Empty;

    public string MevcutCihazDurumu { get; set; } = string.Empty;

    public string MevcutCihazDurumuCssSinifi { get; set; } = "bg-secondary";

    public string TalepEdenKullaniciAdi { get; set; } = string.Empty;

    public string IslemTipi { get; set; } = string.Empty;

    public string IslemTipiCssSinifi { get; set; } = "bg-secondary";

    public string Aciklama { get; set; } = string.Empty;

    public bool CihazDurumunuGuncelle { get; set; }

    public string? TalepEdilenDurum { get; set; }

    public string Durum { get; set; } = string.Empty;

    public string DurumCssSinifi { get; set; } = "bg-secondary";

    public DateTime TalepTarihi { get; set; }

    public string? KararVerenKullaniciAdi { get; set; }

    public DateTime? KararTarihi { get; set; }

    public string? KararNotu { get; set; }

    public int? OlusanIslemKaydiId { get; set; }

    public bool KararVerebilirMi { get; set; }
}
