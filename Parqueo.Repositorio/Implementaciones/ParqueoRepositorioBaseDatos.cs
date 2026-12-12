using Microsoft.EntityFrameworkCore;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Contexto;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Implementaciones;

/// <summary>Implementación del repositorio contra SQL Server usando Entity Framework Core.</summary>
public class ParqueoRepositorioBaseDatos : IParqueoRepositorio
{
    private readonly ParqueoDbContext _contexto;

    public ParqueoRepositorioBaseDatos(ParqueoDbContext contexto) => _contexto = contexto;

    public string NombreFuente => FuentesDeDatos.BaseDatos;

    public Task<List<string>> ObtenerProvinciasAsync() =>
        _contexto.Parqueos.AsNoTracking()
            .Select(p => p.NombreProvincia)
            .Distinct()
            .OrderBy(p => p)
            .ToListAsync();

    public Task<List<PrqParqueo>> ObtenerParqueosPorProvinciaAsync(string provincia) =>
        _contexto.Parqueos.AsNoTracking()
            .Where(p => p.NombreProvincia == provincia)
            .OrderBy(p => p.Nombre)
            .ToListAsync();

    public Task<PrqParqueo?> ObtenerParqueoAsync(int idParqueo) =>
        _contexto.Parqueos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == idParqueo);

    public Task<List<PrqAutomovil>> ObtenerAutomovilesAsync() =>
        _contexto.Automoviles.AsNoTracking().OrderBy(a => a.Id).ToListAsync();

    public async Task<List<EstadisticaPorHora>> ObtenerEstadisticasEntradaPorHoraAsync(int idParqueo, DateTime fecha)
    {
        var inicio = fecha.Date;
        var fin = inicio.AddDays(1);

        // SELECT DATEPART(hour, FechaHoraEntrada), COUNT(*), SUM(CASE ...) ... GROUP BY DATEPART(hour, FechaHoraEntrada)
        var agrupadas = await (
                from i in _contexto.IngresoAutomoviles
                join a in _contexto.Automoviles on i.IdAutomovil equals a.Id
                where i.IdParqueo == idParqueo
                      && i.FechaHoraEntrada >= inicio
                      && i.FechaHoraEntrada < fin
                select new { Hora = i.FechaHoraEntrada.Hour, a.Tipo })
            .GroupBy(x => x.Hora)
            .Select(g => new EstadisticaPorHora
            {
                Hora = g.Key,
                Total = g.Count(),
                Sedan = g.Count(x => x.Tipo == TiposAutomovil.Sedan),
                CuatroPorCuatro = g.Count(x => x.Tipo == TiposAutomovil.CuatroPorCuatro),
                Otros = g.Count(x => x.Tipo != TiposAutomovil.Sedan && x.Tipo != TiposAutomovil.CuatroPorCuatro)
            })
            .ToListAsync();

        return CalculadoraEstadisticas.CompletarHorasDelDia(agrupadas);
    }

    public async Task<List<EstadisticaPorHora>> ObtenerEstadisticasSalidaPorHoraAsync(int idParqueo, DateTime fecha)
    {
        var inicio = fecha.Date;
        var fin = inicio.AddDays(1);

        var agrupadas = await (
                from i in _contexto.IngresoAutomoviles
                join a in _contexto.Automoviles on i.IdAutomovil equals a.Id
                where i.IdParqueo == idParqueo
                      && i.FechaHoraSalida != null
                      && i.FechaHoraSalida >= inicio
                      && i.FechaHoraSalida < fin
                select new { Hora = i.FechaHoraSalida!.Value.Hour, a.Tipo })
            .GroupBy(x => x.Hora)
            .Select(g => new EstadisticaPorHora
            {
                Hora = g.Key,
                Total = g.Count(),
                Sedan = g.Count(x => x.Tipo == TiposAutomovil.Sedan),
                CuatroPorCuatro = g.Count(x => x.Tipo == TiposAutomovil.CuatroPorCuatro),
                Otros = g.Count(x => x.Tipo != TiposAutomovil.Sedan && x.Tipo != TiposAutomovil.CuatroPorCuatro)
            })
            .ToListAsync();

        return CalculadoraEstadisticas.CompletarHorasDelDia(agrupadas);
    }

    public Task<List<PrqParqueo>> ObtenerTodosLosParqueosAsync() =>
        _contexto.Parqueos.AsNoTracking()
            .OrderBy(p => p.NombreProvincia).ThenBy(p => p.Nombre)
            .ToListAsync();

    public Task<PrqAutomovil?> ObtenerAutomovilAsync(int idAutomovil) =>
        _contexto.Automoviles.AsNoTracking().FirstOrDefaultAsync(a => a.Id == idAutomovil);

    public async Task<PrqParqueo> GuardarParqueoAsync(PrqParqueo parqueo)
    {
        if (parqueo.Id == 0) _contexto.Parqueos.Add(parqueo);
        else _contexto.Parqueos.Update(parqueo);
        await _contexto.SaveChangesAsync();
        return parqueo;
    }

    public async Task<PrqAutomovil> GuardarAutomovilAsync(PrqAutomovil automovil)
    {
        if (automovil.Id == 0) _contexto.Automoviles.Add(automovil);
        else _contexto.Automoviles.Update(automovil);
        await _contexto.SaveChangesAsync();
        return automovil;
    }

    public Task<List<PrqIngresoAutomovil>> ObtenerIngresosActivosAsync(int idParqueo) =>
        _contexto.IngresoAutomoviles.AsNoTracking()
            .Where(i => i.IdParqueo == idParqueo && i.FechaHoraSalida == null)
            .OrderByDescending(i => i.FechaHoraEntrada)
            .ToListAsync();

    public Task<PrqIngresoAutomovil?> ObtenerIngresoAsync(int consecutivo) =>
        _contexto.IngresoAutomoviles.AsNoTracking().FirstOrDefaultAsync(i => i.Consecutivo == consecutivo);

    public async Task<PrqIngresoAutomovil> RegistrarEntradaAsync(int idParqueo, int idAutomovil, DateTime fechaHoraEntrada)
    {
        var ingreso = new PrqIngresoAutomovil
        {
            IdParqueo = idParqueo,
            IdAutomovil = idAutomovil,
            FechaHoraEntrada = fechaHoraEntrada
        };
        _contexto.IngresoAutomoviles.Add(ingreso);
        await _contexto.SaveChangesAsync();
        return ingreso;
    }

    public async Task<PrqIngresoAutomovil?> RegistrarSalidaAsync(int consecutivo, DateTime fechaHoraSalida)
    {
        var ingreso = await _contexto.IngresoAutomoviles.FirstOrDefaultAsync(i => i.Consecutivo == consecutivo);
        if (ingreso is null) return null;

        ingreso.FechaHoraSalida = fechaHoraSalida;
        await _contexto.SaveChangesAsync();
        return ingreso;
    }
}
