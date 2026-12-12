using Microsoft.AspNetCore.Mvc;
using Parqueo.Repositorio;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Api.Controllers;

/// <summary>Estadísticas de ingreso y salida de vehículos de un parqueo, agrupadas por hora.</summary>
[ApiController]
[Route("api/[controller]")]
public class EstadisticasController : ControllerBase
{
    private readonly IParqueoRepositorio _repositorio;

    public EstadisticasController(IParqueoRepositorio repositorio) => _repositorio = repositorio;

    /// <summary>
    /// GET api/estadisticas/1?fecha=2026-12-12&amp;movimiento=Entrada
    /// Devuelve 24 filas (hora 0 a 23) con el total y el detalle Sedán / 4x4 / Otros.
    /// </summary>
    [HttpGet("{idParqueo:int}")]
    public async Task<ActionResult<EstadisticasParqueo>> Obtener(
        int idParqueo,
        [FromQuery] DateTime? fecha,
        [FromQuery] TipoMovimiento movimiento = TipoMovimiento.Entrada)
    {
        var resultado = await _repositorio.ObtenerEstadisticasAsync(idParqueo, fecha ?? DateTime.Today, movimiento);
        return resultado is null ? NotFound($"No existe el parqueo {idParqueo}") : resultado;
    }

    /// <summary>GET api/estadisticas/1/entradas?fecha=2026-12-12 (agrupado por hora de entrada)</summary>
    [HttpGet("{idParqueo:int}/entradas")]
    public async Task<ActionResult<List<EstadisticaPorHora>>> Entradas(int idParqueo, [FromQuery] DateTime? fecha) =>
        await _repositorio.ObtenerEstadisticasEntradaPorHoraAsync(idParqueo, fecha ?? DateTime.Today);

    /// <summary>GET api/estadisticas/1/salidas?fecha=2026-12-12 (agrupado por hora de salida)</summary>
    [HttpGet("{idParqueo:int}/salidas")]
    public async Task<ActionResult<List<EstadisticaPorHora>>> Salidas(int idParqueo, [FromQuery] DateTime? fecha) =>
        await _repositorio.ObtenerEstadisticasSalidaPorHoraAsync(idParqueo, fecha ?? DateTime.Today);
}
