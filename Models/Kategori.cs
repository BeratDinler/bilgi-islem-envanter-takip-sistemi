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

    // Bu kategorideki cihazlar başka cihazlara ana cihaz olarak seçilebilir mi?
    // Örnek: Kasa ve sunucu ana cihaz olabilir.
    public bool AnaCihazOlabilirMi { get; set; }

    // Bu kategorideki cihazlar bir ana cihazın altına bağlanabilir mi?
    // Örnek: RAM, disk ve ekran kartı bir kasaya/sunucuya bağlanabilir.
    public bool UstCihazaBaglanabilirMi { get; set; }

    public bool AktifMi { get; set; } = true;

    public int? OlusturanKullaniciId { get; set; }

    public Kullanici? OlusturanKullanici { get; set; }

    public ICollection<Cihaz> Cihazlar { get; set; } = new List<Cihaz>();

    public ICollection<KategoriTeknikOzellikTanimi> TeknikOzellikTanimlari { get; set; } = new List<KategoriTeknikOzellikTanimi>();
}
