using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;

namespace BilgiIslemEnvanterV2.Models;

public class Cihaz
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string CihazKodu { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string CihazAdi { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Marka { get; set; }

    [StringLength(120)]
    public string? ModelAdi { get; set; }

    [StringLength(100)]
    public string? SeriNo { get; set; }

    public CihazDurumu Durum { get; set; } = CihazDurumu.Aktif;

    public bool GarantiVarMi { get; set; }

    [DataType(DataType.Date)]
    public DateTime? GarantiBitisTarihi { get; set; }

    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;

    public int KategoriId { get; set; }

    public Kategori Kategori { get; set; } = null!;

    public int EkleyenKullaniciId { get; set; }

    public Kullanici EkleyenKullanici { get; set; } = null!;

    public int? UstCihazId { get; set; }

    public Cihaz? UstCihaz { get; set; }

    public ICollection<Cihaz> AltCihazlar { get; set; } = new List<Cihaz>();

    public ICollection<IslemKaydi> IslemKayitlari { get; set; } = new List<IslemKaydi>();
}
