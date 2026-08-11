namespace BilgiIslemEnvanterV2.Services;

public interface ICihazKodService
{
    Task<string> YeniKodOlusturAsync(int kategoriId);
}
