using System.ComponentModel.DataAnnotations;
using BilgiIslemEnvanterV2.Models.Enums;

namespace BilgiIslemEnvanterV2.Models;

public class Kullanici
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string KullaniciAdi { get; set; } = string.Empty;

    // Şifreyi açık metin olarak tutmuyorum; girişte hash karşılaştırması yapılacak.
    [Required]
    [StringLength(200)]
    public string SifreHash { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    public KullaniciRolu Rol { get; set; } = KullaniciRolu.Personel;

    public bool AktifMi { get; set; } = true;

    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;

    // Bu koleksiyonlar kullanıcının sisteme eklediği cihazları ve yaptığı işlemleri takip etmek için var.
    public ICollection<Cihaz> EkledigiCihazlar { get; set; } = new List<Cihaz>();

    public ICollection<IslemKaydi> IslemKayitlari { get; set; } = new List<IslemKaydi>();

    public ICollection<IslemTalebi> IslemTalepleri { get; set; } = new List<IslemTalebi>();

    public ICollection<IslemTalebi> KararVerdigiIslemTalepleri { get; set; } = new List<IslemTalebi>();
}
