using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

// Bu ViewModel yeni ariza/bakim kaydi formundan gelen bilgileri tasir.
// Cihaz bilgilerini kullanici yazmaz; hangi cihaza islem yapildigi Controller tarafinda belirlenir.
public class IslemKaydiCreateViewModel : IValidatableObject
{
    public int CihazId { get; set; }

    public string CihazKodu { get; set; } = string.Empty;

    public string CihazAdi { get; set; } = string.Empty;

    public string KategoriAdi { get; set; } = string.Empty;

    public string MevcutDurum { get; set; } = string.Empty;

    [Display(Name = "İşlem Tipi")]
    public IslemTipi IslemTipi { get; set; } = IslemTipi.Kontrol;

    [Required(ErrorMessage = "İşlem açıklaması zorunludur.")]
    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string Aciklama { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Sonuç en fazla 500 karakter olabilir.")]
    [Display(Name = "Sonuç")]
    public string? Sonuc { get; set; }

    [Display(Name = "Cihaz durumunu güncelle")]
    public bool CihazDurumunuGuncelle { get; set; }

    [Display(Name = "İşlem Sonrası Durum")]
    public CihazDurumu? YeniDurum { get; set; }

    public List<SelectListItem> IslemTipiSecenekleri { get; set; } = new();

    public List<SelectListItem> DurumSecenekleri { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IslemTipi == IslemTipi.Ariza)
        {
            if (!CihazDurumunuGuncelle || YeniDurum != CihazDurumu.Arizali)
            {
                yield return new ValidationResult(
                    "Arıza kaydında cihaz durumu Arızalı olarak güncellenmelidir.",
                    new[] { nameof(YeniDurum) });
            }
        }

        if (CihazDurumunuGuncelle && YeniDurum == null)
        {
            yield return new ValidationResult(
                "Cihaz durumu güncellenecekse yeni durum seçilmelidir.",
                new[] { nameof(YeniDurum) });
        }
    }
}
