using System.ComponentModel.DataAnnotations;

namespace BilgiIslemEnvanterV2.Models;

public class KategoriTeknikOzellikSecenegi
{
    public int Id { get; set; }

    public int KategoriTeknikOzellikTanimiId { get; set; }

    public KategoriTeknikOzellikTanimi KategoriTeknikOzellikTanimi { get; set; } = null!;

    [Required]
    [StringLength(80)]
    public string Deger { get; set; } = string.Empty;

    public int SiraNo { get; set; }

    public bool AktifMi { get; set; } = true;
}
