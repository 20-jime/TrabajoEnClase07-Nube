using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Servicios;

/// <summary>Operaciones de la caja: vehículos dentro del parqueo, salida y cálculo del cobro.</summary>
public class ServicioCaja
{
    private readonly IParqueoRepositorio _repositorio;

    public ServicioCaja(IParqueoRepositorio repositorio) => _repositorio = repositorio;

    /// <summary>Se cobra por hora o fracción, con un mínimo de una hora.</summary>
    public static int CalcularHoras(DateTime entrada, DateTime salida) =>
        Math.Max(1, (int)Math.Ceiling((salida - entrada).TotalMinutes / 60.0));

    public async Task<List<VehiculoEnParqueo>> ObtenerVehiculosEnParqueoAsync(int idParqueo)
    {
        var parqueo = await _repositorio.ObtenerParqueoAsync(idParqueo);
        if (parqueo is null) return new();

        var autos = (await _repositorio.ObtenerAutomovilesAsync()).ToDictionary(a => a.Id);
        var ahora = DateTime.Now;

        return (await _repositorio.ObtenerIngresosActivosAsync(idParqueo))
            .Select(i =>
            {
                var horas = CalcularHoras(i.FechaHoraEntrada, ahora);
                return new VehiculoEnParqueo
                {
                    Ingreso = i,
                    Automovil = autos.GetValueOrDefault(i.IdAutomovil),
                    HorasTranscurridas = horas,
                    MontoActual = horas * parqueo.PrecioPorHora
                };
            })
            .ToList();
    }

    /// <summary>Calcula cuánto se cobraría si el vehículo saliera en este momento (sin registrar nada).</summary>
    public async Task<Cobro?> CalcularCobroAsync(int consecutivo, DateTime salida)
    {
        var ingreso = await _repositorio.ObtenerIngresoAsync(consecutivo);
        if (ingreso is null) return null;
        var parqueo = await _repositorio.ObtenerParqueoAsync(ingreso.IdParqueo);
        if (parqueo is null) return null;

        ingreso.FechaHoraSalida ??= salida;
        var horas = CalcularHoras(ingreso.FechaHoraEntrada, ingreso.FechaHoraSalida.Value);
        return new Cobro
        {
            Ingreso = ingreso,
            Parqueo = parqueo,
            Automovil = await _repositorio.ObtenerAutomovilAsync(ingreso.IdAutomovil),
            HorasCobradas = horas,
            Monto = horas * parqueo.PrecioPorHora
        };
    }

    /// <summary>Registra la salida y devuelve el cobro. Null si el ingreso no existe o ya había salido.</summary>
    public async Task<Cobro?> RegistrarSalidaYCobrarAsync(int consecutivo)
    {
        var ingreso = await _repositorio.ObtenerIngresoAsync(consecutivo);
        if (ingreso is null || ingreso.FechaHoraSalida is not null) return null;

        await _repositorio.RegistrarSalidaAsync(consecutivo, DateTime.Now);
        return await CalcularCobroAsync(consecutivo, DateTime.Now);
    }
}
