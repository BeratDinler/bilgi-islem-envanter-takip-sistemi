using System.ComponentModel.DataAnnotations;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
    [Display(Name = "Kullanıcı Adı")]
    public string KullaniciAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    // Kullanıcı giriş yapmadan korumalı bir sayfaya gitmek isterse,
    // başarılı girişten sonra onu tekrar istediği sayfaya yönlendirmek için kullanılır.
    public string? ReturnUrl { get; set; }
}
