using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class AdminKullaniciIndexViewModel
{
    public string? AramaMetni { get; set; }

    public KullaniciRolu? Rol { get; set; }

    public bool? AktifMi { get; set; }

    public List<SelectListItem> RolSecenekleri { get; set; } = new();

    public List<AdminKullaniciListeItemViewModel> Kullanicilar { get; set; } = new();
}

public class AdminKullaniciListeItemViewModel
{
    public int Id { get; set; }

    public string KullaniciAdi { get; set; } = string.Empty;

    public string AdSoyad { get; set; } = string.Empty;

    public KullaniciRolu Rol { get; set; }

    public string RolEtiketi { get; set; } = string.Empty;

    public string RolCssSinifi { get; set; } = "bg-secondary";

    public bool AktifMi { get; set; }

    public bool KendisiMi { get; set; }

    public int EkledigiCihazSayisi { get; set; }

    public int IslemKaydiSayisi { get; set; }

    public DateTime OlusturulmaTarihi { get; set; }
}

public class AdminKullaniciFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    public bool YeniKayitMi { get; set; }

    public bool KendisiMi { get; set; }

    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Kullanıcı adı 3-50 karakter olmalıdır.")]
    [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "Kullanıcı adı sadece harf, rakam, nokta, tire veya alt çizgi içerebilir.")]
    [Display(Name = "Kullanıcı Adı")]
    public string KullaniciAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "Rol")]
    public KullaniciRolu Rol { get; set; } = KullaniciRolu.Personel;

    [Display(Name = "Aktif kullanıcı")]
    public bool AktifMi { get; set; } = true;

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Şifre")]
    public string? YeniSifre { get; set; }

    public List<SelectListItem> RolSecenekleri { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YeniKayitMi && string.IsNullOrWhiteSpace(YeniSifre))
        {
            yield return new ValidationResult(
                "Yeni kullanıcı için şifre zorunludur.",
                new[] { nameof(YeniSifre) });
        }
    }
}
