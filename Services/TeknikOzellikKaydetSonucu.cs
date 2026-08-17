namespace BilgiIslemEnvanterV2.Services;

public sealed record TeknikOzellikKaydetSonucu(bool Basarili, string? HataMesaji)
{
    public static TeknikOzellikKaydetSonucu BasariliSonuc()
    {
        return new TeknikOzellikKaydetSonucu(true, null);
    }

    public static TeknikOzellikKaydetSonucu HataliSonuc(string hataMesaji)
    {
        return new TeknikOzellikKaydetSonucu(false, hataMesaji);
    }
}
