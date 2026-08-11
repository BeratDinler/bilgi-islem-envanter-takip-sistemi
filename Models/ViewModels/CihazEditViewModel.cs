using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

// Duzenleme formunda sadece kullanicinin degistirebilecegi alanlari tasiyorum.
// Cihaz kodu, kategori ve ekleyen kullanici bilgisi ekranda gosterilir ama kayit sirasinda degistirilmez.
public class CihazEditViewModel : IValidatableObject
{
    public int Id { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string KategoriAdi { get; set; } = string.Empty;

    public string EkleyenKullaniciAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Cihaz adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Cihaz Adı")]
    public string CihazAdi { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Marka { get; set; }

    [StringLength(120)]
    [Display(Name = "Model")]
    public string? ModelAdi { get; set; }

    [StringLength(100)]
    [Display(Name = "Seri No")]
    public string? SeriNo { get; set; }

    [Display(Name = "Durum")]
    public CihazDurumu Durum { get; set; } = CihazDurumu.Aktif;

    [Display(Name = "Garanti var mı?")]
    public bool GarantiVarMi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Garanti Bitiş Tarihi")]
    public DateTime? GarantiBitisTarihi { get; set; }

    [Display(Name = "Bağlı Olduğu Ana Cihaz")]
    public int? UstCihazId { get; set; }

    public string? UstCihazBilgisi { get; set; }

    public bool UstCihazaBaglanabilirMi { get; set; }

    public List<SelectListItem> DurumSecenekleri { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (GarantiVarMi && GarantiBitisTarihi == null)
        {
            yield return new ValidationResult(
                "Garanti varsa garanti bitiş tarihi girilmelidir.",
                new[] { nameof(GarantiBitisTarihi) });
        }
    }
}
