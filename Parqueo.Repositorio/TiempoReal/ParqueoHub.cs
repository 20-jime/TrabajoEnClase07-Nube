using Microsoft.AspNetCore.SignalR;

namespace Parqueo.Repositorio.TiempoReal;

/// <summary>
/// Hub de SignalR. Cada página de gráficas se une al grupo del parqueo que está mirando
/// y recibe "MovimientoRegistrado" cada vez que el API registra una entrada o salida.
/// </summary>
public class ParqueoHub : Hub
{
    public const string Ruta = "/hubs/parqueo";
    public const string EventoMovimientoRegistrado = "MovimientoRegistrado";

    public static string Grupo(int idParqueo) => $"parqueo-{idParqueo}";

    public Task UnirseAParqueo(int idParqueo) =>
        Groups.AddToGroupAsync(Context.ConnectionId, Grupo(idParqueo));

    public Task SalirDeParqueo(int idParqueo) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, Grupo(idParqueo));
}

/// <summary>Mensaje que se envía a los clientes.</summary>
public record MovimientoRegistrado(
    int IdParqueo,
    int Consecutivo,
    string Movimiento,
    DateTime FechaHora,
    int Hora,
    string TipoAutomovil);
