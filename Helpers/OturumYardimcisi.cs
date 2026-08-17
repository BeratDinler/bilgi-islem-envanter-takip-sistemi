using System.Security.Claims;
using BilgiIslemEnvanterV2.Models.Enums;

namespace BilgiIslemEnvanterV2.Helpers;

public static class OturumYardimcisi
{
    public static int KullaniciIdGetir(this ClaimsPrincipal user)
    {
        var idDegeri = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idDegeri, out var kullaniciId))
        {
            throw new InvalidOperationException("Oturum kullanıcı bilgisi okunamadı.");
        }

        return kullaniciId;
    }

    public static bool AdminMi(this ClaimsPrincipal user)
    {
        return user.IsInRole(KullaniciRolu.Admin.ToString());
    }
}
