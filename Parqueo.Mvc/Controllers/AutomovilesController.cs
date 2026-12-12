using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parqueo.Mvc.Seguridad;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Mvc.Controllers;

/// <summary>Mantenimiento de automóviles. Todos pueden ver; solo quien tenga Escritura (Administrador) puede crear o editar.</summary>
[Permiso(Recursos.Automoviles, NivelesAcceso.Lectura)]
public class AutomovilesController : Controller
{
    private static readonly string[] Tipos = { TiposAutomovil.Sedan, TiposAutomovil.CuatroPorCuatro, TiposAutomovil.Moto };

    private readonly IParqueoRepositorio _repositorio;
    private readonly IAuthorizationService _autorizacion;

    public AutomovilesController(IParqueoRepositorio repositorio, IAuthorizationService autorizacion)
    {
        _repositorio = repositorio;
        _autorizacion = autorizacion;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["PuedeEditar"] = await _autorizacion.PuedeAsync(User, Recursos.Automoviles, NivelesAcceso.Escritura);
        return View(await _repositorio.ObtenerAutomovilesAsync());
    }

    [Permiso(Recursos.Automoviles, NivelesAcceso.Escritura)]
    public async Task<IActionResult> Editar(int? id)
    {
        ViewData["Tipos"] = Tipos;
        if (id is null) return View(new PrqAutomovil { Anio = DateTime.Today.Year });
        var auto = await _repositorio.ObtenerAutomovilAsync(id.Value);
        return auto is null ? NotFound() : View(auto);
    }

    [HttpPost]
    [Permiso(Recursos.Automoviles, NivelesAcceso.Escritura)]
    public async Task<IActionResult> Editar(PrqAutomovil automovil)
    {
        if (string.IsNullOrWhiteSpace(automovil.Fabricante)) ModelState.AddModelError(nameof(automovil.Fabricante), "El fabricante es obligatorio.");
        if (string.IsNullOrWhiteSpace(automovil.Color)) ModelState.AddModelError(nameof(automovil.Color), "El color es obligatorio.");
        if (automovil.Anio < 1950 || automovil.Anio > DateTime.Today.Year + 1) ModelState.AddModelError(nameof(automovil.Anio), "Año inválido.");
        if (!Tipos.Contains(automovil.Tipo)) ModelState.AddModelError(nameof(automovil.Tipo), "Seleccione un tipo.");
        if (!ModelState.IsValid)
        {
            ViewData["Tipos"] = Tipos;
            return View(automovil);
        }

        await _repositorio.GuardarAutomovilAsync(automovil);
        TempData["Mensaje"] = $"Automóvil #{automovil.Id} guardado.";
        return RedirectToAction(nameof(Index));
    }
}
