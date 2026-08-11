using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class CihazCreateViewModel : IValidatableObject
{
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

    [Range(1, int.MaxValue, ErrorMessage = "Kategori seçilmelidir.")]
    [Display(Name = "Kategori")]
    public int KategoriId { get; set; }

    [Display(Name = "Durum")]
    public CihazDurumu Durum { get; set; } = CihazDurumu.Aktif;

    [Display(Name = "Garanti var mı?")]
    public bool GarantiVarMi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Garanti Bitiş Tarihi")]
    public DateTime? GarantiBitisTarihi { get; set; }

    [Display(Name = "Bağlı Olduğu Ana Cihaz")]
    public int? UstCihazId { get; set; }

    public List<SelectListItem> KategoriSecenekleri { get; set; } = new();

    public List<SelectListItem> DurumSecenekleri { get; set; } = new();

    public List<SelectListItem> UstCihazSecenekleri { get; set; } = new();

    public List<KategoriIliskiKuralViewModel> KategoriIliskiKurallari { get; set; } = new();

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
