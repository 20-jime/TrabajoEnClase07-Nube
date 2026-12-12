using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Interfaces;

/// <summary>Acceso a las tablas de seguridad: usuarios, roles, usuario-roles y permisos.</summary>
public interface IUsuarioRepositorio
{
    string NombreFuente { get; }

    // ---- Usuarios y su relación con roles (operación "Usuarios") ----
    Task<PrqUsuario?> BuscarUsuarioExternoAsync(string proveedor, string idExterno);
    Task<PrqUsuario?> ObtenerUsuarioAsync(int idUsuario);
    Task<List<PrqUsuario>> ObtenerUsuariosAsync();
    Task<PrqUsuario> CrearUsuarioAsync(PrqUsuario usuario, IEnumerable<int> idsRoles);
    Task ActualizarUltimoIngresoAsync(int idUsuario, DateTime fecha);
    Task<List<PrqUsuarioRol>> ObtenerUsuarioRolesAsync();
    Task ReemplazarRolesDeUsuarioAsync(int idUsuario, IEnumerable<int> idsRoles);

    // ---- Catálogo de roles y permisos (operación "Roles") ----
    Task<List<PrqRol>> ObtenerRolesAsync();
    Task<List<PrqRolPermiso>> ObtenerPermisosAsync();
}
