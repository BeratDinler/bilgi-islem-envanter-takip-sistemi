using System.ComponentModel.DataAnnotations;

namespace BilgiIslemEnvanterV2.Models;

public class CihazTeknikOzellikDegeri
{
    public int Id { get; set; }

    public int CihazId { get; set; }

    public Cihaz Cihaz { get; set; } = null!;

    public int KategoriTeknikOzellikTanimiId { get; set; }

    public KategoriTeknikOzellikTanimi KategoriTeknikOzellikTanimi { get; set; } = null!;

    [StringLength(300)]
    public string? Deger { get; set; }

    public DateTime GuncellenmeTarihi { get; set; } = DateTime.Now;
}
