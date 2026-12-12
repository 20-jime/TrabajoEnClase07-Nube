using Microsoft.AspNetCore.Mvc;
using Parqueo.Repositorio.TiempoReal;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Api.Controllers;

/// <summary>Registra entradas y salidas. Cada registro avisa por SignalR a las gráficas abiertas.</summary>
[ApiController]
[Route("api/[controller]")]
public class IngresosController : ControllerBase
{
    private readonly IParqueoRepositorio _repositorio;
    private readonly NotificadorParqueo _notificador;

    public IngresosController(IParqueoRepositorio repositorio, NotificadorParqueo notificador)
    {
        _repositorio = repositorio;
        _notificador = notificador;
    }

    /// <summary>POST api/ingresos  { "idParqueo": 1, "idAutomovil": 3 }</summary>
    [HttpPost]
    public async Task<ActionResult<PrqIngresoAutomovil>> RegistrarEntrada([FromBody] RegistrarEntradaSolicitud solicitud)
    {
        if (await _repositorio.ObtenerParqueoAsync(solicitud.IdParqueo) is null)
            return NotFound($"No existe el parqueo {solicitud.IdParqueo}");

        var ingreso = await _repositorio.RegistrarEntradaAsync(
            solicitud.IdParqueo, solicitud.IdAutomovil, solicitud.FechaHoraEntrada ?? DateTime.Now);

        await _notificador.NotificarAsync(ingreso, TipoMovimiento.Entrada);
        return Ok(ingreso);
    }

    /// <summary>PUT api/ingresos/15/salida  { } o { "fechaHoraSalida": "2026-12-12T15:30:00" }</summary>
    [HttpPut("{consecutivo:int}/salida")]
    public async Task<ActionResult<PrqIngresoAutomovil>> RegistrarSalida(
        int consecutivo, [FromBody] RegistrarSalidaSolicitud? solicitud)
    {
        var ingreso = await _repositorio.RegistrarSalidaAsync(consecutivo, solicitud?.FechaHoraSalida ?? DateTime.Now);
        if (ingreso is null) return NotFound($"No existe el ingreso {consecutivo}");

        await _notificador.NotificarAsync(ingreso, TipoMovimiento.Salida);
        return Ok(ingreso);
    }
}
