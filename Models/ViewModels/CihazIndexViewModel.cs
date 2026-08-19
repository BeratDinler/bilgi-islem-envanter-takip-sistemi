using Microsoft.AspNetCore.Mvc.Rendering;
using BilgiIslemEnvanterV2.Models.Enums;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class CihazIndexViewModel
{
    public string? AramaMetni { get; set; }

    public int? KategoriId { get; set; }

    public string? KategoriAramaMetni { get; set; }

    public CihazDurumu? Durum { get; set; }

    public int ToplamCihazSayisi { get; set; }

    public int AktifCihazSayisi { get; set; }

    public int ArizaliCihazSayisi { get; set; }

    public int DepodakiCihazSayisi { get; set; }

    public List<SelectListItem> KategoriSecenekleri { get; set; } = new();

    public List<SelectListItem> DurumSecenekleri { get; set; } = new();

    public List<CihazListItemViewModel> Cihazlar { get; set; } = new();
}
