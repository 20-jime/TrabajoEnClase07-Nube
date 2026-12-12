using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Parqueo.Repositorio.Modelos;
using Parqueo.Repositorio.Servicios;

namespace Parqueo.Mvc.Seguridad;

/// <summary>Nombres de los claims propios de la aplicación.</summary>
public static class ClaimsParqueo
{
    public const string IdUsuario = "parqueo:id_usuario";
    public const string Permiso = "parqueo:permiso";        // formato "Controlador:Nivel"
    public const string Proveedor = "parqueo:proveedor";
    public const string PermisosCargados = "parqueo:permisos_cargados";
}

/// <summary>
/// Protege un controlador o acción con un permiso de la tabla PRQ_RolPermisos.
/// Ejemplo: [Permiso(Recursos.Ingresos, NivelesAcceso.Escritura)]
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class PermisoAttribute : AuthorizeAttribute
{
    public const string Prefijo = "Permiso:";

    public PermisoAttribute(string controlador, string nivel) => Policy = NombrePolitica(controlador, nivel);

    public static string NombrePolitica(string controlador, string nivel) => $"{Prefijo}{controlador}:{nivel}";
}

public class PermisoRequirement : IAuthorizationRequirement
{
    public PermisoRequirement(string controlador, string nivel)
    {
        Controlador = controlador;
        Nivel = nivel;
    }

    public string Controlador { get; }
    public string Nivel { get; }
}

/// <summary>Crea al vuelo las políticas "Permiso:Controlador:Nivel" sin registrarlas una por una.</summary>
public class PermisoPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermisoPolicyProvider(IOptions<AuthorizationOptions> opciones) : base(opciones) { }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string nombre)
    {
        if (!nombre.StartsWith(PermisoAttribute.Prefijo))
            return await base.GetPolicyAsync(nombre);

        var partes = nombre[PermisoAttribute.Prefijo.Length..].Split(':');
        // Sin RequireAuthenticatedUser: un invitado puede pasar si el perfil ReadOnly tiene el permiso.
        return new AuthorizationPolicyBuilder()
            .AddRequirements(new PermisoRequirement(partes[0], partes[1]))
            .Build();
    }
}

/// <summary>
/// Decide si el usuario cumple el permiso.
/// - Autenticado: usa los claims "permiso" cargados por <see cref="TransformadorClaims"/>.
/// - Invitado (no autenticado): usa los permisos del perfil ReadOnly, es decir, solo lectura.
/// </summary>
public class PermisoHandler : AuthorizationHandler<PermisoRequirement>
{
    private readonly ServicioSeguridad _seguridad;

    public PermisoHandler(ServicioSeguridad seguridad) => _seguridad = seguridad;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext contexto, PermisoRequirement requisito)
    {
        var permisos = await ObtenerPermisosAsync(contexto.User, _seguridad);
        if (ServicioSeguridad.Permite(permisos, requisito.Controlador, requisito.Nivel))
            contexto.Succeed(requisito);
    }

    public static async Task<Dictionary<string, string>> ObtenerPermisosAsync(ClaimsPrincipal usuario, ServicioSeguridad seguridad)
    {
        if (usuario.Identity?.IsAuthenticated == true)
        {
            return usuario.FindAll(ClaimsParqueo.Permiso)
                .Select(c => c.Value.Split(':'))
                .Where(p => p.Length == 2)
                .GroupBy(p => p[0])
                .ToDictionary(g => g.Key, g => g.OrderByDescending(p => NivelesAcceso.Peso(p[1])).First()[1]);
        }

        return await seguridad.ObtenerPermisosAsync(new[] { Roles.ReadOnly });
    }
}

/// <summary>
/// En cada solicitud agrega al usuario autenticado sus roles y permisos leídos del repositorio.
/// Así, si el administrador le cambia el rol, el cambio aplica de inmediato sin volver a iniciar sesión.
/// </summary>
public class TransformadorClaims : Microsoft.AspNetCore.Authentication.IClaimsTransformation
{
    private readonly ServicioSeguridad _seguridad;

    public TransformadorClaims(ServicioSeguridad seguridad) => _seguridad = seguridad;

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true || principal.HasClaim(c => c.Type == ClaimsParqueo.PermisosCargados))
            return principal;

        var roles = new List<string>();
        if (int.TryParse(principal.FindFirstValue(ClaimsParqueo.IdUsuario), out var idUsuario))
            roles = await _seguridad.ObtenerRolesDeUsuarioAsync(idUsuario);
        if (roles.Count == 0) roles.Add(Roles.ReadOnly);   // nunca menos que un invitado

        var permisos = await _seguridad.ObtenerPermisosAsync(roles);

        var identidad = new ClaimsIdentity();
        identidad.AddClaim(new Claim(ClaimsParqueo.PermisosCargados, "1"));
        foreach (var rol in roles) identidad.AddClaim(new Claim(ClaimTypes.Role, rol));
        foreach (var (controlador, nivel) in permisos) identidad.AddClaim(new Claim(ClaimsParqueo.Permiso, $"{controlador}:{nivel}"));

        var copia = principal.Clone();
        copia.AddIdentity(identidad);
        return copia;
    }
}

/// <summary>Atajo para las vistas: mostrar u ocultar botones según el permiso.</summary>
public static class AutorizacionExtensiones
{
    public static async Task<bool> PuedeAsync(this IAuthorizationService servicio, ClaimsPrincipal usuario, string controlador, string nivel) =>
        (await servicio.AuthorizeAsync(usuario, PermisoAttribute.NombrePolitica(controlador, nivel))).Succeeded;
}
