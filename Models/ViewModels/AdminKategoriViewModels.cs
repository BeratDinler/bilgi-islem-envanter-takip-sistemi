using System.ComponentModel.DataAnnotations;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class AdminKategoriIndexViewModel
{
    public string? AramaMetni { get; set; }

    public bool? AktifMi { get; set; }

    public List<AdminKategoriListeItemViewModel> Kategoriler { get; set; } = new();
}

public class AdminKategoriListeItemViewModel
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string KodOnEki { get; set; } = string.Empty;

    public string? Aciklama { get; set; }

    public bool AnaCihazOlabilirMi { get; set; }

    public bool UstCihazaBaglanabilirMi { get; set; }

    public bool AktifMi { get; set; }

    public int CihazSayisi { get; set; }

    public int TeknikOzellikSayisi { get; set; }
}

public class AdminKategoriFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Kategori Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kod ön eki zorunludur.")]
    [StringLength(10)]
    [RegularExpression("^[A-Za-z0-9]{2,10}$", ErrorMessage = "Kod ön eki 2-10 karakter olmalı ve sadece harf/rakam içermelidir.")]
    [Display(Name = "Kod Ön Eki")]
    public string KodOnEki { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Display(Name = "Ana cihaz olabilir mi?")]
    public bool AnaCihazOlabilirMi { get; set; }

    [Display(Name = "Üst cihaza bağlanabilir mi?")]
    public bool UstCihazaBaglanabilirMi { get; set; }

    public bool AktifMi { get; set; } = true;

    public int CihazSayisi { get; set; }
}
