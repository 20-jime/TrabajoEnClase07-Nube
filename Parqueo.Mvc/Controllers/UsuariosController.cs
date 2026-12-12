using Microsoft.AspNetCore.Mvc;
using Parqueo.Mvc.Models;
using Parqueo.Mvc.Seguridad;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Implementaciones;
using Parqueo.Repositorio.Modelos;
using Parqueo.Repositorio.Servicios;

namespace Parqueo.Mvc.Controllers;

/// <summary>Administración de usuarios y sus perfiles. Solo Administrador.</summary>
[Permiso(Recursos.Usuarios, NivelesAcceso.Escritura)]
public class UsuariosController : Controller
{
    private readonly ServicioSeguridad _seguridad;
    private readonly UsuarioRepositorioSelector _selector;

    public UsuariosController(ServicioSeguridad seguridad, UsuarioRepositorioSelector selector)
    {
        _seguridad = seguridad;
        _selector = selector;
    }

    public async Task<IActionResult> Index() =>
        View(new UsuariosViewModel
        {
            Usuarios = await _seguridad.ObtenerUsuariosConRolesAsync(),
            Roles = await _seguridad.ObtenerRolesAsync(),
            Permisos = await _seguridad.ObtenerTodosLosPermisosAsync(),
            FuenteUsuarios = _selector.FuentePara(OperacionesRepositorio.Usuarios),
            FuenteRoles = _selector.FuentePara(OperacionesRepositorio.Roles)
        });

    public async Task<IActionResult> Editar(int id)
    {
        var usuario = await _seguridad.ObtenerUsuarioAsync(id);
        if (usuario is null) return NotFound();
        return View(new EditarRolesViewModel
        {
            Usuario = usuario,
            Roles = await _seguridad.ObtenerRolesAsync(),
            RolesAsignados = await _seguridad.ObtenerRolesDeUsuarioAsync(id)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, string[] roles)
    {
        if (await _seguridad.ObtenerUsuarioAsync(id) is null) return NotFound();
        await _seguridad.AsignarRolesAsync(id, roles);
        TempData["Mensaje"] = "Perfiles actualizados. El cambio aplica de inmediato.";
        return RedirectToAction(nameof(Index));
    }
}
