using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parqueo.Mvc.Seguridad;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Mvc.Controllers;

/// <summary>Mantenimiento de parqueos. Todos pueden ver; solo quien tenga Escritura (Administrador) puede crear o editar.</summary>
[Permiso(Recursos.Parqueos, NivelesAcceso.Lectura)]
public class ParqueosController : Controller
{
    private readonly IParqueoRepositorio _repositorio;
    private readonly IAuthorizationService _autorizacion;

    public ParqueosController(IParqueoRepositorio repositorio, IAuthorizationService autorizacion)
    {
        _repositorio = repositorio;
        _autorizacion = autorizacion;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["PuedeEditar"] = await _autorizacion.PuedeAsync(User, Recursos.Parqueos, NivelesAcceso.Escritura);
        return View(await _repositorio.ObtenerTodosLosParqueosAsync());
    }

    [Permiso(Recursos.Parqueos, NivelesAcceso.Escritura)]
    public async Task<IActionResult> Editar(int? id)
    {
        if (id is null) return View(new PrqParqueo());
        var parqueo = await _repositorio.ObtenerParqueoAsync(id.Value);
        return parqueo is null ? NotFound() : View(parqueo);
    }

    [HttpPost]
    [Permiso(Recursos.Parqueos, NivelesAcceso.Escritura)]
    public async Task<IActionResult> Editar(PrqParqueo parqueo)
    {
        if (string.IsNullOrWhiteSpace(parqueo.Nombre)) ModelState.AddModelError(nameof(parqueo.Nombre), "El nombre es obligatorio.");
        if (string.IsNullOrWhiteSpace(parqueo.NombreProvincia)) ModelState.AddModelError(nameof(parqueo.NombreProvincia), "La provincia es obligatoria.");
        if (parqueo.PrecioPorHora <= 0) ModelState.AddModelError(nameof(parqueo.PrecioPorHora), "El precio debe ser mayor que cero.");
        if (!ModelState.IsValid) return View(parqueo);

        await _repositorio.GuardarParqueoAsync(parqueo);
        TempData["Mensaje"] = $"Parqueo \"{parqueo.Nombre}\" guardado.";
        return RedirectToAction(nameof(Index));
    }
}
