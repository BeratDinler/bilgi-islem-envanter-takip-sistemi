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
            new("Format / Yazılım Kurulumu", IslemTipi.FormatYazilimKurulumu.ToString())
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
            _ => "bg-secondary"
        };
    }
}
