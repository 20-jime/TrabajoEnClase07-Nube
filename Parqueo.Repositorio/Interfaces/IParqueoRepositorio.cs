using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Interfaces;

public interface IParqueoRepositorio
{
    /// <summary>Nombre de la fuente usada por esta implementación ("BaseDatos" o "Json").</summary>
    string NombreFuente { get; }

    Task<List<string>> ObtenerProvinciasAsync();
    Task<List<PrqParqueo>> ObtenerParqueosPorProvinciaAsync(string provincia);
    Task<PrqParqueo?> ObtenerParqueoAsync(int idParqueo);
    Task<List<PrqAutomovil>> ObtenerAutomovilesAsync();

    /// <summary>
    /// Estadísticas de entrada de vehículos de un parqueo en una fecha, agrupadas por hora de entrada.
    /// Siempre devuelve 24 filas (0-23), con ceros donde no hubo movimiento.
    /// </summary>
    Task<List<EstadisticaPorHora>> ObtenerEstadisticasEntradaPorHoraAsync(int idParqueo, DateTime fecha);

    /// <summary>
    /// Estadísticas de salida de vehículos de un parqueo en una fecha, agrupadas por hora de salida.
    /// Siempre devuelve 24 filas (0-23), con ceros donde no hubo movimiento.
    /// </summary>
    Task<List<EstadisticaPorHora>> ObtenerEstadisticasSalidaPorHoraAsync(int idParqueo, DateTime fecha);

    // ---- Mantenimiento (pantallas de Parqueos y Automóviles) ----
    Task<List<PrqParqueo>> ObtenerTodosLosParqueosAsync();
    Task<PrqAutomovil?> ObtenerAutomovilAsync(int idAutomovil);

    /// <summary>Si Id es 0 crea el parqueo; si no, lo actualiza.</summary>
    Task<PrqParqueo> GuardarParqueoAsync(PrqParqueo parqueo);

    /// <summary>Si Id es 0 crea el automóvil; si no, lo actualiza.</summary>
    Task<PrqAutomovil> GuardarAutomovilAsync(PrqAutomovil automovil);

    // ---- Caja (ingreso, salida y cobro) ----
    /// <summary>Ingresos de un parqueo que todavía no tienen salida.</summary>
    Task<List<PrqIngresoAutomovil>> ObtenerIngresosActivosAsync(int idParqueo);
    Task<PrqIngresoAutomovil?> ObtenerIngresoAsync(int consecutivo);

    Task<PrqIngresoAutomovil> RegistrarEntradaAsync(int idParqueo, int idAutomovil, DateTime fechaHoraEntrada);
    Task<PrqIngresoAutomovil?> RegistrarSalidaAsync(int consecutivo, DateTime fechaHoraSalida);
}
