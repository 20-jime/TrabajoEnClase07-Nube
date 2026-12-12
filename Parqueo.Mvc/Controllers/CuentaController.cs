using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Parqueo.Mvc.Models;
using Parqueo.Mvc.Seguridad;
using Parqueo.Repositorio.Modelos;
using Parqueo.Repositorio.Servicios;

namespace Parqueo.Mvc.Controllers;

/// <summary>Sign in / sign up con GitHub, cierre de sesión y perfil del usuario.</summary>
[AllowAnonymous]
public class CuentaController : Controller
{
    private readonly OpcionesAutenticacion _opciones;
    private readonly ServicioSeguridad _seguridad;
    private readonly IWebHostEnvironment _entorno;

    public CuentaController(IOptions<OpcionesAutenticacion> opciones, ServicioSeguridad seguridad, IWebHostEnvironment entorno)
    {
        _opciones = opciones.Value;
        _seguridad = seguridad;
        _entorno = entorno;
    }

    private bool IngresoDePruebaHabilitado => _opciones.PermitirIngresoDePrueba && _entorno.IsDevelopment();

    // GET /Cuenta/IniciarSesion
    [HttpGet]
    public IActionResult IniciarSesion(string? returnUrl = null) =>
        View(new IniciarSesionViewModel
        {
            ReturnUrl = UrlSegura(returnUrl),
            GitHubConfigurado = _opciones.GitHubConfigurado,
            PermitirIngresoDePrueba = IngresoDePruebaHabilitado
        });

    // GET /Cuenta/IngresarConGitHub  -> redirige a GitHub (OAuth). Al volver, el usuario queda registrado.
    [HttpGet]
    public IActionResult IngresarConGitHub(string? returnUrl = null)
    {
        if (!_opciones.GitHubConfigurado) return RedirectToAction(nameof(IniciarSesion));
        return Challenge(new AuthenticationProperties { RedirectUri = UrlSegura(returnUrl) }, AutenticacionGitHub.Esquema);
    }

    // POST /Cuenta/IngresoDePrueba  (solo Development) -> entra con un usuario de prueba del rol elegido
    [HttpPost]
    public async Task<IActionResult> IngresoDePrueba(string rol, string? returnUrl = null)
    {
        if (!IngresoDePruebaHabilitado) return NotFound();
        if (rol is not (Roles.ReadOnly or Roles.Cajero or Roles.Administrador)) return BadRequest();

        var usuario = await _seguridad.RegistrarIngresoExternoAsync(
            "Prueba", rol, $"prueba-{rol.ToLowerInvariant()}", $"Usuario de prueba ({rol})", null, Array.Empty<string>());
        await _seguridad.AsignarRolesAsync(usuario.Id, new[] { rol });

        var identidad = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.IdExterno),
            new Claim(ClaimTypes.Name, usuario.NombreUsuario),
            new Claim("urn:github:name", usuario.Nombre),
            new Claim(ClaimsParqueo.IdUsuario, usuario.Id.ToString()),
            new Claim(ClaimsParqueo.Proveedor, "Prueba")
        }, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));
        return LocalRedirect(UrlSegura(returnUrl));
    }

    // POST /Cuenta/CerrarSesion
    [HttpPost]
    public async Task<IActionResult> CerrarSesion()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Mensaje"] = "Sesión cerrada. Ahora navegas como invitado (solo lectura).";
        return RedirectToAction("Index", "Graficas");
    }

    // GET /Cuenta/AccesoDenegado
    [HttpGet]
    public IActionResult AccesoDenegado(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // GET /Cuenta/Perfil
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Perfil()
    {
        int.TryParse(User.FindFirstValue(ClaimsParqueo.IdUsuario), out var id);
        var permisos = await PermisoHandler.ObtenerPermisosAsync(User, _seguridad);
        return View(new PerfilViewModel
        {
            Usuario = await _seguridad.ObtenerUsuarioAsync(id),
            Proveedor = User.FindFirstValue(ClaimsParqueo.Proveedor) ?? "",
            Roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
            Permisos = permisos
        });
    }

    private string UrlSegura(string? url) => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : "/";
}
