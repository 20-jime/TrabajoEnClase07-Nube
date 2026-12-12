using System.Text.Json;
using Microsoft.Extensions.Options;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Implementaciones;

/// <summary>
/// Implementación del repositorio que lee y escribe archivos JSON
/// (prq_parqueos.json, prq_automoviles.json, prq_ingreso_automoviles.json).
/// </summary>
public class ParqueoRepositorioJson : IParqueoRepositorio
{
    private const string ArchivoParqueos = "prq_parqueos.json";
    private const string ArchivoAutomoviles = "prq_automoviles.json";
    private const string ArchivoIngresos = "prq_ingreso_automoviles.json";

    // Evita que dos solicitudes del mismo proceso escriban el archivo al mismo tiempo.
    private static readonly SemaphoreSlim Candado = new(1, 1);

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _carpeta;

    public ParqueoRepositorioJson(IOptions<OpcionesRepositorio> opciones)
    {
        _carpeta = opciones.Value.RutaArchivosJsonAbsoluta;
    }

    public string NombreFuente => FuentesDeDatos.Json;

    public async Task<List<string>> ObtenerProvinciasAsync() =>
        (await LeerAsync<PrqParqueo>(ArchivoParqueos))
            .Select(p => p.NombreProvincia)
            .Distinct()
            .OrderBy(p => p)
            .ToList();

    public async Task<List<PrqParqueo>> ObtenerParqueosPorProvinciaAsync(string provincia) =>
        (await LeerAsync<PrqParqueo>(ArchivoParqueos))
            .Where(p => string.Equals(p.NombreProvincia, provincia, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Nombre)
            .ToList();

    public async Task<PrqParqueo?> ObtenerParqueoAsync(int idParqueo) =>
        (await LeerAsync<PrqParqueo>(ArchivoParqueos)).FirstOrDefault(p => p.Id == idParqueo);

    public async Task<List<PrqAutomovil>> ObtenerAutomovilesAsync() =>
        (await LeerAsync<PrqAutomovil>(ArchivoAutomoviles)).OrderBy(a => a.Id).ToList();

    public async Task<List<EstadisticaPorHora>> ObtenerEstadisticasEntradaPorHoraAsync(int idParqueo, DateTime fecha)
    {
        var tipos = await DiccionarioTiposAsync();
        var ingresos = await LeerAsync<PrqIngresoAutomovil>(ArchivoIngresos);

        var movimientos = ingresos
            .Where(i => i.IdParqueo == idParqueo && i.FechaHoraEntrada.Date == fecha.Date)
            .Select(i => (i.FechaHoraEntrada, tipos.GetValueOrDefault(i.IdAutomovil, string.Empty)));

        return CalculadoraEstadisticas.AgruparPorHora(movimientos);
    }

    public async Task<List<EstadisticaPorHora>> ObtenerEstadisticasSalidaPorHoraAsync(int idParqueo, DateTime fecha)
    {
        var tipos = await DiccionarioTiposAsync();
        var ingresos = await LeerAsync<PrqIngresoAutomovil>(ArchivoIngresos);

        var movimientos = ingresos
            .Where(i => i.IdParqueo == idParqueo && i.FechaHoraSalida.HasValue && i.FechaHoraSalida.Value.Date == fecha.Date)
            .Select(i => (i.FechaHoraSalida!.Value, tipos.GetValueOrDefault(i.IdAutomovil, string.Empty)));

        return CalculadoraEstadisticas.AgruparPorHora(movimientos);
    }

    public async Task<List<PrqParqueo>> ObtenerTodosLosParqueosAsync() =>
        (await LeerAsync<PrqParqueo>(ArchivoParqueos))
            .OrderBy(p => p.NombreProvincia).ThenBy(p => p.Nombre)
            .ToList();

    public async Task<PrqAutomovil?> ObtenerAutomovilAsync(int idAutomovil) =>
        (await LeerAsync<PrqAutomovil>(ArchivoAutomoviles)).FirstOrDefault(a => a.Id == idAutomovil);

    public Task<PrqParqueo> GuardarParqueoAsync(PrqParqueo parqueo) =>
        GuardarEnArchivoAsync(ArchivoParqueos, parqueo, p => p.Id, (p, id) => p.Id = id);

    public Task<PrqAutomovil> GuardarAutomovilAsync(PrqAutomovil automovil) =>
        GuardarEnArchivoAsync(ArchivoAutomoviles, automovil, a => a.Id, (a, id) => a.Id = id);

    public async Task<List<PrqIngresoAutomovil>> ObtenerIngresosActivosAsync(int idParqueo) =>
        (await LeerAsync<PrqIngresoAutomovil>(ArchivoIngresos))
            .Where(i => i.IdParqueo == idParqueo && i.FechaHoraSalida == null)
            .OrderByDescending(i => i.FechaHoraEntrada)
            .ToList();

    public async Task<PrqIngresoAutomovil?> ObtenerIngresoAsync(int consecutivo) =>
        (await LeerAsync<PrqIngresoAutomovil>(ArchivoIngresos)).FirstOrDefault(i => i.Consecutivo == consecutivo);

    /// <summary>Agrega (Id = 0) o reemplaza un registro en un archivo JSON.</summary>
    private async Task<T> GuardarEnArchivoAsync<T>(string archivo, T registro, Func<T, int> obtenerId, Action<T, int> asignarId)
    {
        await Candado.WaitAsync();
        try
        {
            var lista = await LeerAsync<T>(archivo);
            if (obtenerId(registro) == 0)
            {
                asignarId(registro, lista.Count == 0 ? 1 : lista.Max(obtenerId) + 1);
                lista.Add(registro);
            }
            else
            {
                var indice = lista.FindIndex(r => obtenerId(r) == obtenerId(registro));
                if (indice < 0) lista.Add(registro); else lista[indice] = registro;
            }
            await EscribirAsync(archivo, lista);
            return registro;
        }
        finally
        {
            Candado.Release();
        }
    }

    public async Task<PrqIngresoAutomovil> RegistrarEntradaAsync(int idParqueo, int idAutomovil, DateTime fechaHoraEntrada)
    {
        await Candado.WaitAsync();
        try
        {
            var ingresos = await LeerAsync<PrqIngresoAutomovil>(ArchivoIngresos);
            var nuevo = new PrqIngresoAutomovil
            {
                Consecutivo = ingresos.Count == 0 ? 1 : ingresos.Max(i => i.Consecutivo) + 1,
                IdParqueo = idParqueo,
                IdAutomovil = idAutomovil,
                FechaHoraEntrada = fechaHoraEntrada
            };
            ingresos.Add(nuevo);
            await EscribirAsync(ArchivoIngresos, ingresos);
            return nuevo;
        }
        finally
        {
            Candado.Release();
        }
    }

    public async Task<PrqIngresoAutomovil?> RegistrarSalidaAsync(int consecutivo, DateTime fechaHoraSalida)
    {
        await Candado.WaitAsync();
        try
        {
            var ingresos = await LeerAsync<PrqIngresoAutomovil>(ArchivoIngresos);
            var ingreso = ingresos.FirstOrDefault(i => i.Consecutivo == consecutivo);
            if (ingreso is null) return null;

            ingreso.FechaHoraSalida = fechaHoraSalida;
            await EscribirAsync(ArchivoIngresos, ingresos);
            return ingreso;
        }
        finally
        {
            Candado.Release();
        }
    }

    private async Task<Dictionary<int, string>> DiccionarioTiposAsync() =>
        (await LeerAsync<PrqAutomovil>(ArchivoAutomoviles)).ToDictionary(a => a.Id, a => a.Tipo);

    private async Task<List<T>> LeerAsync<T>(string archivo)
    {
        var ruta = Path.Combine(_carpeta, archivo);
        if (!File.Exists(ruta)) return new List<T>();

        // FileShare.ReadWrite: el API puede estar escribiendo mientras el MVC lee.
        await using var flujo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<List<T>>(flujo, OpcionesJson) ?? new List<T>();
    }

    private async Task EscribirAsync<T>(string archivo, List<T> datos)
    {
        Directory.CreateDirectory(_carpeta);
        var ruta = Path.Combine(_carpeta, archivo);
        var temporal = ruta + ".tmp";

        // Se escribe a un temporal y luego se reemplaza, para que el lector nunca vea un archivo a medias.
        await using (var flujo = File.Create(temporal))
        {
            await JsonSerializer.SerializeAsync(flujo, datos, OpcionesJson);
        }
        File.Move(temporal, ruta, overwrite: true);
    }
}
