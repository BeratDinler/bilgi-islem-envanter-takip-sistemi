namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class TeknikOzellikKaydetViewModel
{
    public int CihazId { get; set; }

    public List<TeknikOzellikDegerInputViewModel> TeknikOzellikler { get; set; } = new();
}

public class TeknikOzellikDegerInputViewModel
{
    public int TanimId { get; set; }

    public string? Deger { get; set; }
}
