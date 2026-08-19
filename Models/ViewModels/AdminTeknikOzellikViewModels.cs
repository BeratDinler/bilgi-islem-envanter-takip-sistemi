using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class AdminTeknikOzellikIndexViewModel
{
    public int KategoriId { get; set; }

    public string KategoriAdi { get; set; } = string.Empty;

    public string KategoriKodOnEki { get; set; } = string.Empty;

    public List<AdminTeknikOzellikListeItemViewModel> TeknikOzellikler { get; set; } = new();
}

public class AdminTeknikOzellikListeItemViewModel
{
    public int Id { get; set; }

    public string AlanAdi { get; set; } = string.Empty;

    public string? YardimciMetin { get; set; }

    public string AlanTipi { get; set; } = string.Empty;

    public string? Birim { get; set; }

    public int SiraNo { get; set; }

    public bool ZorunluMu { get; set; }

    public bool AktifMi { get; set; }

    public int SecenekSayisi { get; set; }

    public int DegerSayisi { get; set; }
}

public class AdminTeknikOzellikFormViewModel
{
    public int Id { get; set; }

    public int KategoriId { get; set; }

    public string KategoriAdi { get; set; } = string.Empty;

    public string KategoriKodOnEki { get; set; } = string.Empty;

    [Required(ErrorMessage = "Alan adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Alan Adı")]
    public string AlanAdi { get; set; } = string.Empty;

    [StringLength(160)]
    [Display(Name = "Yardımcı Metin")]
    public string? YardimciMetin { get; set; }

    [Display(Name = "Alan Tipi")]
    public TeknikOzellikAlanTipi AlanTipi { get; set; } = TeknikOzellikAlanTipi.Metin;

    [StringLength(20)]
    [Display(Name = "Birim")]
    public string? Birim { get; set; }

    [Range(1, 999, ErrorMessage = "Sıra numarası 1 ile 999 arasında olmalıdır.")]
    [Display(Name = "Sıra No")]
    public int SiraNo { get; set; } = 10;

    [Display(Name = "Zorunlu mu?")]
    public bool ZorunluMu { get; set; }

    public bool AktifMi { get; set; } = true;

    [Display(Name = "Seçenekler")]
    public string? SeceneklerMetni { get; set; }

    public int DegerSayisi { get; set; }

    public List<SelectListItem> AlanTipiSecenekleri { get; set; } = new();
}
