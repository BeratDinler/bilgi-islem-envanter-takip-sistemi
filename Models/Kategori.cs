using System.ComponentModel.DataAnnotations;

namespace BilgiIslemEnvanterV2.Models;

public class Kategori
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    public string Ad { get; set; } = string.Empty;

    // Cihaz kodunun başlangıç kısmı bu alandan gelir.
    // Örnek: Yazıcı için YZC, Kasa için KSA.
    [Required]
    [StringLength(10)]
    public string KodOnEki { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Aciklama { get; set; }

    public bool AktifMi { get; set; } = true;

    public int? OlusturanKullaniciId { get; set; }

    public Kullanici? OlusturanKullanici { get; set; }

    public ICollection<Cihaz> Cihazlar { get; set; } = new List<Cihaz>();
}
