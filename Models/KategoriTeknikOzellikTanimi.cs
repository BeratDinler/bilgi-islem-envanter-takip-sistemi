using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;

namespace BilgiIslemEnvanterV2.Models;

public class KategoriTeknikOzellikTanimi
{
    public int Id { get; set; }

    public int KategoriId { get; set; }

    public Kategori Kategori { get; set; } = null!;

    [Required]
    [StringLength(80)]
    public string AlanAdi { get; set; } = string.Empty;

    [StringLength(160)]
    public string? YardimciMetin { get; set; }

    public TeknikOzellikAlanTipi AlanTipi { get; set; } = TeknikOzellikAlanTipi.Metin;

    [StringLength(20)]
    public string? Birim { get; set; }

    public int SiraNo { get; set; }

    public bool ZorunluMu { get; set; }

    public bool AktifMi { get; set; } = true;

    public ICollection<CihazTeknikOzellikDegeri> Degerler { get; set; } = new List<CihazTeknikOzellikDegeri>();

    public ICollection<KategoriTeknikOzellikSecenegi> Secenekler { get; set; } = new List<KategoriTeknikOzellikSecenegi>();
}
