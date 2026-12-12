using Microsoft.AspNetCore.SignalR;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.TiempoReal;

/// <summary>Envía a los clientes conectados la notificación de un nuevo movimiento.</summary>
public class NotificadorParqueo
{
    private readonly IHubContext<ParqueoHub> _hub;
    private readonly IParqueoRepositorio _repositorio;

    public NotificadorParqueo(IHubContext<ParqueoHub> hub, IParqueoRepositorio repositorio)
    {
        _hub = hub;
        _repositorio = repositorio;
    }

    public async Task NotificarAsync(PrqIngresoAutomovil ingreso, TipoMovimiento movimiento)
    {
        var automoviles = await _repositorio.ObtenerAutomovilesAsync();
        var tipo = automoviles.FirstOrDefault(a => a.Id == ingreso.IdAutomovil)?.Tipo ?? string.Empty;
        var fechaHora = movimiento == TipoMovimiento.Entrada
            ? ingreso.FechaHoraEntrada
            : ingreso.FechaHoraSalida ?? DateTime.Now;

        var mensaje = new MovimientoRegistrado(
            ingreso.IdParqueo, ingreso.Consecutivo, movimiento.ToString(), fechaHora, fechaHora.Hour, tipo);

        await _hub.Clients.Group(ParqueoHub.Grupo(ingreso.IdParqueo))
            .SendAsync(ParqueoHub.EventoMovimientoRegistrado, mensaje);
    }
}
