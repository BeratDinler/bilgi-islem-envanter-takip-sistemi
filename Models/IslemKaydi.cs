using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;

namespace BilgiIslemEnvanterV2.Models;

public class IslemKaydi
{
    public int Id { get; set; }

    // İşlem kaydı mutlaka bir cihaza bağlı olmalı.
    public int CihazId { get; set; }

    public Cihaz Cihaz { get; set; } = null!;

    // İşlemi yapan kişi, cihazı ekleyen kişiyle aynı olmak zorunda değildir.
    // Başkasının cihazında işlem yapma kısmı ileride izin/onay sistemiyle kontrol edilecek.
    public int IslemYapanKullaniciId { get; set; }

    public Kullanici IslemYapanKullanici { get; set; } = null!;

    public IslemTipi IslemTipi { get; set; }

    [Required]
    [StringLength(1000)]
    public string Aciklama { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Sonuc { get; set; }

    public DateTime IslemTarihi { get; set; } = DateTime.Now;
}
