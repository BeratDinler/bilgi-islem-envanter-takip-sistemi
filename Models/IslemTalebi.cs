using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;

namespace BilgiIslemEnvanterV2.Models;

public class IslemTalebi
{
    public int Id { get; set; }

    public int CihazId { get; set; }

    public Cihaz Cihaz { get; set; } = null!;

    public int TalepEdenKullaniciId { get; set; }

    public Kullanici TalepEdenKullanici { get; set; } = null!;

    public IslemTipi IslemTipi { get; set; }

    [Required]
    [StringLength(1000)]
    public string Aciklama { get; set; } = string.Empty;

    public bool CihazDurumunuGuncelle { get; set; }

    public CihazDurumu? TalepEdilenDurum { get; set; }

    public IslemTalepDurumu Durum { get; set; } = IslemTalepDurumu.Beklemede;

    public DateTime TalepTarihi { get; set; } = DateTime.Now;

    public int? KararVerenKullaniciId { get; set; }

    public Kullanici? KararVerenKullanici { get; set; }

    public DateTime? KararTarihi { get; set; }

    [StringLength(500)]
    public string? KararNotu { get; set; }

    public int? OlusanIslemKaydiId { get; set; }

    public IslemKaydi? OlusanIslemKaydi { get; set; }
}
