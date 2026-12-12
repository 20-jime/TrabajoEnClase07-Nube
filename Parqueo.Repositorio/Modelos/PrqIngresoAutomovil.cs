using System.Text.Json.Serialization;

namespace Parqueo.Repositorio.Modelos;

/// <summary>Tabla PRQ_IngresoAutomoviles.</summary>
public class PrqIngresoAutomovil
{
    public int Consecutivo { get; set; }
    public int IdParqueo { get; set; }
    public int IdAutomovil { get; set; }
    public DateTime FechaHoraEntrada { get; set; }
    public DateTime? FechaHoraSalida { get; set; }

    [JsonIgnore] public PrqParqueo? Parqueo { get; set; }
    [JsonIgnore] public PrqAutomovil? Automovil { get; set; }
}
