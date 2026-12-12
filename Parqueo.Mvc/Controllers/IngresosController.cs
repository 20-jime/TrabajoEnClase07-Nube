using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parqueo.Mvc.Models;
using Parqueo.Mvc.Seguridad;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;
using Parqueo.Repositorio.Servicios;
using Parqueo.Repositorio.TiempoReal;

namespace Parqueo.Mvc.Controllers;

/// <summary>
/// Pantalla de la caja: ingreso, salida y cobro de vehículos.
/// Ver la lista requiere Lectura (cualquiera, incluso invitado); registrar requiere Escritura (Cajero o Administrador).
/// </summary>
[Permiso(Recursos.Ingresos, NivelesAcceso.Lectura)]
public class IngresosController : Controller
{
    private readonly IParqueoRepositorio _repositorio;
    private readonly ServicioCaja _caja;
    private readonly IAuthorizationService _autorizacion;
    private readonly NotificadorParqueo _notificador;

    public IngresosController(IParqueoRepositorio repositorio, ServicioCaja caja, IAuthorizationService autorizacion,
        NotificadorParqueo notificador)
    {
        _repositorio = repositorio;
        _caja = caja;
        _autorizacion = autorizacion;
        _notificador = notificador;
    }

    // GET /Ingresos?idParqueo=1
    public async Task<IActionResult> Index(int? idParqueo)
    {
        var parqueos = await _repositorio.ObtenerTodosLosParqueosAsync();
        var seleccionado = parqueos.FirstOrDefault(p => p.Id == idParqueo) ?? parqueos.FirstOrDefault();

        return View(new CajaViewModel
        {
            Parqueos = parqueos,
            Parqueo = seleccionado,
            Vehiculos = seleccionado is null ? new() : await _caja.ObtenerVehiculosEnParqueoAsync(seleccionado.Id),
            PuedeRegistrar = await _autorizacion.PuedeAsync(User, Recursos.Ingresos, NivelesAcceso.Escritura)
        });
    }

    // GET /Ingresos/Entrada?idParqueo=1
    [Permiso(Recursos.Ingresos, NivelesAcceso.Escritura)]
    public async Task<IActionResult> Entrada(int idParqueo)
    {
        var parqueo = await _repositorio.ObtenerParqueoAsync(idParqueo);
        if (parqueo is null) return NotFound();
        return View(new EntradaViewModel { Parqueo = parqueo, Automoviles = await _repositorio.ObtenerAutomovilesAsync() });
    }

    // POST /Ingresos/Entrada
    [HttpPost]
    [Permiso(Recursos.Ingresos, NivelesAcceso.Escritura)]
    public async Task<IActionResult> Entrada(int idParqueo, int idAutomovil)
    {
        if (await _repositorio.ObtenerParqueoAsync(idParqueo) is null) return NotFound();
        var auto = await _repositorio.ObtenerAutomovilAsync(idAutomovil);
        if (auto is null)
        {
            TempData["Error"] = "Seleccione un automóvil válido.";
            return RedirectToAction(nameof(Entrada), new { idParqueo });
        }

        var ingreso = await _repositorio.RegistrarEntradaAsync(idParqueo, idAutomovil, DateTime.Now);
        await _notificador.NotificarAsync(ingreso, TipoMovimiento.Entrada);   // las gráficas de hoy se actualizan solas
        TempData["Mensaje"] = $"Entrada #{ingreso.Consecutivo} registrada: {auto.Fabricante} {auto.Tipo} {auto.Color} a las {ingreso.FechaHoraEntrada:HH:mm}.";
        return RedirectToAction(nameof(Index), new { idParqueo });
    }

    // GET /Ingresos/Salida/15  -> muestra cuánto se va a cobrar
    [Permiso(Recursos.Ingresos, NivelesAcceso.Escritura)]
    public async Task<IActionResult> Salida(int id)
    {
        var cobro = await _caja.CalcularCobroAsync(id, DateTime.Now);
        if (cobro is null) return NotFound();
        return View(cobro);
    }

    // POST /Ingresos/Salida/15  -> registra la salida y muestra el recibo
    [HttpPost, ActionName("Salida")]
    [Permiso(Recursos.Ingresos, NivelesAcceso.Escritura)]
    public async Task<IActionResult> ConfirmarSalida(int id)
    {
        var cobro = await _caja.RegistrarSalidaYCobrarAsync(id);
        if (cobro is null)
        {
            TempData["Error"] = "El ingreso no existe o ya tenía salida registrada.";
            return RedirectToAction(nameof(Index));
        }
        await _notificador.NotificarAsync(cobro.Ingreso, TipoMovimiento.Salida);
        return View("Recibo", cobro);
    }
}
