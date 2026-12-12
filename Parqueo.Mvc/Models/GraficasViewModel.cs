using Microsoft.AspNetCore.Mvc.Rendering;

namespace Parqueo.Mvc.Models;

public class GraficasViewModel
{
    public List<SelectListItem> Provincias { get; set; } = new();
    public DateTime FechaHoy { get; set; }
    public DateTime AhoraServidor { get; set; }
    public string UrlHub { get; set; } = string.Empty;
    public string FuenteEstadisticas { get; set; } = string.Empty;
    public string FuenteProvincias { get; set; } = string.Empty;
    public string FuenteParqueos { get; set; } = string.Empty;
}
