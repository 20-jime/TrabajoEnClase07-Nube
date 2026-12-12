using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Parqueo.Mvc.Models;
using Parqueo.Mvc.Seguridad;
using Parqueo.Repositorio;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Implementaciones;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Mvc.Controllers;

/// <summary>
/// Pinta las gráficas de entradas/salidas por hora. Todas las consultas pasan por las
/// clases del proyecto Parqueo.Repositorio (que deciden si leer de la BD o de JSON).
/// La actualización en tiempo real llega por SignalR desde el hub del API.
/// </summary>
[Permiso(Recursos.Graficas, NivelesAcceso.Lectura)]
public class GraficasController : Controller
{
    private readonly IParqueoRepositorio _repositorio;
    private readonly ParqueoRepositorioSelector _selector;
    private readonly IConfiguration _configuracion;

    public GraficasController(IParqueoRepositorio repositorio, ParqueoRepositorioSelector selector, IConfiguration configuracion)
    {
        _repositorio = repositorio;
        _selector = selector;
        _configuracion = configuracion;
    }

    // GET /Graficas
    public async Task<IActionResult> Index()
    {
        var provincias = await _repositorio.ObtenerProvinciasAsync();

        var modelo = new GraficasViewModel
        {
            Provincias = provincias.Select(p => new SelectListItem(p, p)).ToList(),
            FechaHoy = DateTime.Today,
            AhoraServidor = DateTime.Now,
            UrlHub = _configuracion["SignalR:UrlHub"] ?? string.Empty,
            FuenteProvincias = _selector.FuentePara(OperacionesRepositorio.Provincias),
            FuenteParqueos = _selector.FuentePara(OperacionesRepositorio.Parqueos),
            FuenteEstadisticas = _selector.FuentePara(OperacionesRepositorio.Estadisticas)
        };
        return View(modelo);
    }

    // GET /Graficas/Parqueos?provincia=San José
    [HttpGet]
    public async Task<IActionResult> Parqueos(string provincia) =>
        Json(await _repositorio.ObtenerParqueosPorProvinciaAsync(provincia));

    // GET /Graficas/Datos?idParqueo=1&fecha=2026-12-12&movimiento=Entrada
    [HttpGet]
    public async Task<IActionResult> Datos(int idParqueo, DateTime fecha, TipoMovimiento movimiento = TipoMovimiento.Entrada)
    {
        var estadisticas = await _repositorio.ObtenerEstadisticasAsync(idParqueo, fecha, movimiento);
        return estadisticas is null ? NotFound() : Json(estadisticas);
    }
}
