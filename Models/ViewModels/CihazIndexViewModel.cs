using Microsoft.AspNetCore.Mvc.Rendering;

namespace BilgiIslemEnvanterV2.Models.ViewModels;

public class CihazIndexViewModel
{
    public string? AramaMetni { get; set; }

    public int? KategoriId { get; set; }

    public List<SelectListItem> KategoriSecenekleri { get; set; } = new();

    public List<CihazListItemViewModel> Cihazlar { get; set; } = new();
}
