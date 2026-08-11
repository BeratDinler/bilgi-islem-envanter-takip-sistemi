namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class KategoriIliskiKuralViewModel
{
    public int KategoriId { get; set; }

    public string KodOnEki { get; set; } = string.Empty;

    public bool AnaCihazOlabilirMi { get; set; }

    public bool UstCihazaBaglanabilirMi { get; set; }
}
