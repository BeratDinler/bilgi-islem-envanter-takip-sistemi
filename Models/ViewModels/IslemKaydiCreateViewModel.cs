using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

// Bu ViewModel yeni arıza/bakım kaydı formundan gelen bilgileri taşır.
// Cihaz bilgilerini kullanıcı yazmaz; hangi cihaza işlem yapıldığı Controller tarafında belirlenir.
public class IslemKaydiCreateViewModel : IValidatableObject
{
    public int CihazId { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string KategoriAdi { get; set; } = string.Empty;

    public string MevcutDurum { get; set; } = string.Empty;

    [Required(ErrorMessage = "İşlem tipi seçilmelidir.")]
    [Display(Name = "İşlem Tipi")]
    public IslemTipi? IslemTipi { get; set; }

    [Required(ErrorMessage = "İşlem açıklaması zorunludur.")]
    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string Aciklama { get; set; } = string.Empty;

    [Display(Name = "Cihaz durumunu güncelle")]
    public bool CihazDurumunuGuncelle { get; set; }

    [Display(Name = "İşlem Sonrası Durum")]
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
