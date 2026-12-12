using Microsoft.AspNetCore.Mvc;
using Parqueo.Repositorio.TiempoReal;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Api.Controllers;

/// <summary>
/// Solo para la demostración: genera movimientos aleatorios "ahora mismo" para ver
/// cómo las gráficas del MVC se actualizan solas por SignalR.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SimuladorController : ControllerBase
{
    private readonly IParqueoRepositorio _repositorio;
    private readonly NotificadorParqueo _notificador;

    public SimuladorController(IParqueoRepositorio repositorio, NotificadorParqueo notificador)
    {
        _repositorio = repositorio;
        _notificador = notificador;
    }

    /// <summary>POST api/simulador/1?cantidad=5&amp;movimiento=Entrada</summary>
    [HttpPost("{idParqueo:int}")]
    public async Task<ActionResult<List<PrqIngresoAutomovil>>> Simular(
        int idParqueo, [FromQuery] int cantidad = 5, [FromQuery] TipoMovimiento movimiento = TipoMovimiento.Entrada)
    {
        if (await _repositorio.ObtenerParqueoAsync(idParqueo) is null)
            return NotFound($"No existe el parqueo {idParqueo}");

        var automoviles = await _repositorio.ObtenerAutomovilesAsync();
        if (automoviles.Count == 0) return BadRequest("No hay automóviles registrados.");

        var registrados = new List<PrqIngresoAutomovil>();
        for (var i = 0; i < Math.Clamp(cantidad, 1, 50); i++)
        {
            var auto = automoviles[Random.Shared.Next(automoviles.Count)];
            var ahora = DateTime.Now;

            if (movimiento == TipoMovimiento.Entrada)
            {
                var ingreso = await _repositorio.RegistrarEntradaAsync(idParqueo, auto.Id, ahora);
                await _notificador.NotificarAsync(ingreso, TipoMovimiento.Entrada);
                registrados.Add(ingreso);
            }
            else
            {
                // Entró hace 1 a 3 horas (sin pasar de la medianoche) y sale ahora.
                var entrada = ahora.AddMinutes(-Random.Shared.Next(60, 180));
                if (entrada.Date != ahora.Date) entrada = ahora.Date;

                var ingreso = await _repositorio.RegistrarEntradaAsync(idParqueo, auto.Id, entrada);
                var conSalida = await _repositorio.RegistrarSalidaAsync(ingreso.Consecutivo, ahora);
                await _notificador.NotificarAsync(conSalida!, TipoMovimiento.Salida);
                registrados.Add(conSalida!);
            }
        }

        return Ok(registrados);
    }
}
