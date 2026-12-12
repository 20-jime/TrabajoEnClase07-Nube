using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Implementaciones;

/// <summary>
/// Implementación que se inyecta como IParqueoRepositorio en el API y en el MVC.
/// Según appsettings.json ("Repositorio:FuentesPorOperacion") envía cada consulta
/// al repositorio de base de datos o al repositorio JSON.
/// </summary>
public class ParqueoRepositorioSelector : IParqueoRepositorio
{
    private readonly IServiceProvider _servicios;
    private readonly OpcionesRepositorio _opciones;

    public ParqueoRepositorioSelector(IServiceProvider servicios, IOptions<OpcionesRepositorio> opciones)
    {
        _servicios = servicios;
        _opciones = opciones.Value;
    }

    public string NombreFuente => "Selector";

    /// <summary>Nombre de la fuente configurada para una operación.</summary>
    public string FuentePara(string operacion) => _opciones.FuentePara(operacion);

    private IParqueoRepositorio Repo(string operacion)
    {
        var fuente = FuentePara(operacion);
        // Se resuelve bajo demanda: si todo está en JSON, nunca se crea el DbContext.
        return _servicios.GetRequiredKeyedService<IParqueoRepositorio>(fuente);
    }

    public Task<List<string>> ObtenerProvinciasAsync() =>
        Repo(OperacionesRepositorio.Provincias).ObtenerProvinciasAsync();

    public Task<List<PrqParqueo>> ObtenerParqueosPorProvinciaAsync(string provincia) =>
        Repo(OperacionesRepositorio.Parqueos).ObtenerParqueosPorProvinciaAsync(provincia);

    public Task<PrqParqueo?> ObtenerParqueoAsync(int idParqueo) =>
        Repo(OperacionesRepositorio.Parqueos).ObtenerParqueoAsync(idParqueo);

    public Task<List<PrqAutomovil>> ObtenerAutomovilesAsync() =>
        Repo(OperacionesRepositorio.Automoviles).ObtenerAutomovilesAsync();

    public Task<List<EstadisticaPorHora>> ObtenerEstadisticasEntradaPorHoraAsync(int idParqueo, DateTime fecha) =>
        Repo(OperacionesRepositorio.Estadisticas).ObtenerEstadisticasEntradaPorHoraAsync(idParqueo, fecha);

    public Task<List<EstadisticaPorHora>> ObtenerEstadisticasSalidaPorHoraAsync(int idParqueo, DateTime fecha) =>
        Repo(OperacionesRepositorio.Estadisticas).ObtenerEstadisticasSalidaPorHoraAsync(idParqueo, fecha);

    public Task<List<PrqParqueo>> ObtenerTodosLosParqueosAsync() =>
        Repo(OperacionesRepositorio.Parqueos).ObtenerTodosLosParqueosAsync();

    public Task<PrqAutomovil?> ObtenerAutomovilAsync(int idAutomovil) =>
        Repo(OperacionesRepositorio.Automoviles).ObtenerAutomovilAsync(idAutomovil);

    public Task<PrqParqueo> GuardarParqueoAsync(PrqParqueo parqueo) =>
        Repo(OperacionesRepositorio.Parqueos).GuardarParqueoAsync(parqueo);

    public Task<PrqAutomovil> GuardarAutomovilAsync(PrqAutomovil automovil) =>
        Repo(OperacionesRepositorio.Automoviles).GuardarAutomovilAsync(automovil);

    public Task<List<PrqIngresoAutomovil>> ObtenerIngresosActivosAsync(int idParqueo) =>
        Repo(OperacionesRepositorio.Ingresos).ObtenerIngresosActivosAsync(idParqueo);

    public Task<PrqIngresoAutomovil?> ObtenerIngresoAsync(int consecutivo) =>
        Repo(OperacionesRepositorio.Ingresos).ObtenerIngresoAsync(consecutivo);

    public Task<PrqIngresoAutomovil> RegistrarEntradaAsync(int idParqueo, int idAutomovil, DateTime fechaHoraEntrada) =>
        Repo(OperacionesRepositorio.Ingresos).RegistrarEntradaAsync(idParqueo, idAutomovil, fechaHoraEntrada);

    public Task<PrqIngresoAutomovil?> RegistrarSalidaAsync(int consecutivo, DateTime fechaHoraSalida) =>
        Repo(OperacionesRepositorio.Ingresos).RegistrarSalidaAsync(consecutivo, fechaHoraSalida);
}
