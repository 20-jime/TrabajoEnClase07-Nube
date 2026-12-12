using System.ComponentModel.DataAnnotations;

namespace Parqueo.Repositorio.Modelos;

public class RegistrarEntradaSolicitud
{
    [Required] public int IdParqueo { get; set; }
    [Required] public int IdAutomovil { get; set; }

    /// <summary>Si no se envía, se usa la fecha y hora actual.</summary>
    public DateTime? FechaHoraEntrada { get; set; }
}

public class RegistrarSalidaSolicitud
{
    /// <summary>Si no se envía, se usa la fecha y hora actual.</summary>
    public DateTime? FechaHoraSalida { get; set; }
}
