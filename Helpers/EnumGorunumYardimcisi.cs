using BilgiIslemEnvanterV2.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Helpers;

public static class EnumGorunumYardimcisi
{
    public static List<SelectListItem> CihazDurumSecenekleri()
    {
        return new List<SelectListItem>
        {
            new("Aktif", CihazDurumu.Aktif.ToString()),
            new("Depoda", CihazDurumu.Depoda.ToString()),
            new("Arızalı", CihazDurumu.Arizali.ToString()),
            new("Hurda", CihazDurumu.Hurda.ToString())
        };
    }

    public static List<SelectListItem> IslemTipiSecenekleri()
    {
        return new List<SelectListItem>
        {
            new("Arıza Kaydı", IslemTipi.ArizaKaydi.ToString()),
            new("Periyodik Bakım", IslemTipi.PeriyodikBakim.ToString()),
            new("Parça Değişimi / Yükseltme", IslemTipi.ParcaDegisimiYukseltme.ToString()),
            new("Format / Yazılım Kurulumu", IslemTipi.FormatYazilimKurulumu.ToString()),
            new("Hurdaya Ayırma", IslemTipi.HurdayaAyirma.ToString())
        };
    }

    public static string CihazDurumEtiketi(CihazDurumu durum)
    {
        return durum switch
        {
            CihazDurumu.Aktif => "Aktif",
            CihazDurumu.Depoda => "Depoda",
            CihazDurumu.Arizali => "Arızalı",
            CihazDurumu.Hurda => "Hurda",
            _ => durum.ToString()
        };
    }

    public static string CihazDurumCssSinifi(CihazDurumu durum)
    {
        return durum switch
        {
            CihazDurumu.Aktif => "bg-success",
            CihazDurumu.Depoda => "bg-warning text-dark",
            CihazDurumu.Arizali => "bg-danger",
            CihazDurumu.Hurda => "bg-dark",
            _ => "bg-secondary"
        };
    }

    public static string IslemTipiEtiketi(IslemTipi islemTipi)
    {
        return islemTipi switch
        {
            IslemTipi.ArizaKaydi => "Arıza Kaydı",
            IslemTipi.PeriyodikBakim => "Periyodik Bakım",
            IslemTipi.ParcaDegisimiYukseltme => "Parça Değişimi / Yükseltme",
            IslemTipi.FormatYazilimKurulumu => "Format / Yazılım Kurulumu",
            IslemTipi.HurdayaAyirma => "Hurdaya Ayırma",
            _ => islemTipi.ToString()
        };
    }

    public static string IslemTipiCssSinifi(IslemTipi islemTipi)
    {
        return islemTipi switch
        {
            IslemTipi.ArizaKaydi => "bg-danger",
            IslemTipi.PeriyodikBakim => "bg-success",
            IslemTipi.ParcaDegisimiYukseltme => "bg-warning text-dark",
            IslemTipi.FormatYazilimKurulumu => "bg-primary",
            IslemTipi.HurdayaAyirma => "bg-dark",
            _ => "bg-secondary"
        };
    }

    public static List<SelectListItem> TeknikOzellikAlanTipiSecenekleri()
    {
        return new List<SelectListItem>
        {
            new("Metin", TeknikOzellikAlanTipi.Metin.ToString()),
            new("Sayı", TeknikOzellikAlanTipi.Sayi.ToString()),
            new("Seçim Listesi", TeknikOzellikAlanTipi.Secim.ToString()),
            new("Evet / Hayır", TeknikOzellikAlanTipi.EvetHayir.ToString())
        };
    }

    public static string TeknikOzellikAlanTipiEtiketi(TeknikOzellikAlanTipi alanTipi)
    {
        return alanTipi switch
        {
            TeknikOzellikAlanTipi.Metin => "Metin",
            TeknikOzellikAlanTipi.Sayi => "Sayı",
            TeknikOzellikAlanTipi.Secim => "Seçim Listesi",
            TeknikOzellikAlanTipi.EvetHayir => "Evet / Hayır",
            _ => alanTipi.ToString()
        };
    }

    public static List<SelectListItem> KullaniciRoluSecenekleri()
    {
        return new List<SelectListItem>
        {
            new("Admin", KullaniciRolu.Admin.ToString()),
            new("Personel", KullaniciRolu.Personel.ToString())
        };
    }

    public static string KullaniciRoluEtiketi(KullaniciRolu rol)
    {
        return rol switch
        {
            KullaniciRolu.Admin => "Admin",
            KullaniciRolu.Personel => "Personel",
            _ => rol.ToString()
        };
    }

    public static string KullaniciRoluCssSinifi(KullaniciRolu rol)
    {
        return rol switch
        {
            KullaniciRolu.Admin => "bg-primary",
            KullaniciRolu.Personel => "bg-secondary",
            _ => "bg-secondary"
        };
    }

    public static List<SelectListItem> IslemTalepDurumuSecenekleri()
    {
        return new List<SelectListItem>
        {
            new("Beklemede", IslemTalepDurumu.Beklemede.ToString()),
            new("Onaylandı", IslemTalepDurumu.Onaylandi.ToString()),
            new("Reddedildi", IslemTalepDurumu.Reddedildi.ToString())
        };
    }

    public static string IslemTalepDurumuEtiketi(IslemTalepDurumu durum)
    {
        return durum switch
        {
            IslemTalepDurumu.Beklemede => "Beklemede",
            IslemTalepDurumu.Onaylandi => "Onaylandı",
            IslemTalepDurumu.Reddedildi => "Reddedildi",
            _ => durum.ToString()
        };
    }

    public static string IslemTalepDurumuCssSinifi(IslemTalepDurumu durum)
    {
        return durum switch
        {
            IslemTalepDurumu.Beklemede => "bg-warning text-dark",
            IslemTalepDurumu.Onaylandi => "bg-success",
            IslemTalepDurumu.Reddedildi => "bg-danger",
            _ => "bg-secondary"
        };
    }
}
