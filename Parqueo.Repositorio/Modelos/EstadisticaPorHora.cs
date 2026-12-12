namespace Parqueo.Repositorio.Modelos;

/// <summary>Cantidad de vehículos que entraron o salieron en una hora del día (0-23).</summary>
public class EstadisticaPorHora
{
    public int Hora { get; set; }
    public int Total { get; set; }
    public int Sedan { get; set; }
    public int CuatroPorCuatro { get; set; }
    public int Otros { get; set; }
}

/// <summary>Respuesta completa de la consulta de estadísticas de un parqueo en una fecha.</summary>
public class EstadisticasParqueo
{
    public int IdParqueo { get; set; }
    public string NombreParqueo { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public string Movimiento { get; set; } = string.Empty;
    public string FuenteDatos { get; set; } = string.Empty;
    public List<EstadisticaPorHora> Horas { get; set; } = new();
}
