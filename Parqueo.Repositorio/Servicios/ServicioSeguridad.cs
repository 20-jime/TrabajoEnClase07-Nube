using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Servicios;

/// <summary>
/// Reglas de seguridad sobre el repositorio de usuarios:
/// alta de usuarios externos con el perfil por defecto, roles de un usuario y permisos efectivos.
/// </summary>
public class ServicioSeguridad
{
    private readonly IUsuarioRepositorio _repositorio;

    public ServicioSeguridad(IUsuarioRepositorio repositorio) => _repositorio = repositorio;

    /// <summary>
    /// Se llama después de autenticarse con el proveedor externo (sign in / sign up).
    /// Si el usuario no existe lo crea con el perfil ReadOnly (y además Administrador si su
    /// nombre de usuario está en la lista de administradores iniciales de appsettings.json).
    /// </summary>
    public async Task<PrqUsuario> RegistrarIngresoExternoAsync(
        string proveedor, string idExterno, string nombreUsuario, string nombre, string? correo,
        IEnumerable<string> administradoresIniciales)
    {
        var usuario = await _repositorio.BuscarUsuarioExternoAsync(proveedor, idExterno);
        var ahora = DateTime.Now;

        if (usuario is null)
        {
            var roles = await _repositorio.ObtenerRolesAsync();
            var idsRoles = roles.Where(r => r.Nombre == Roles.ReadOnly).Select(r => r.Id).ToList();

            if (administradoresIniciales.Contains(nombreUsuario, StringComparer.OrdinalIgnoreCase))
                idsRoles.AddRange(roles.Where(r => r.Nombre == Roles.Administrador).Select(r => r.Id));

            usuario = await _repositorio.CrearUsuarioAsync(new PrqUsuario
            {
                Proveedor = proveedor,
                IdExterno = idExterno,
                NombreUsuario = nombreUsuario,
                Nombre = string.IsNullOrWhiteSpace(nombre) ? nombreUsuario : nombre,
                Correo = correo,
                FechaRegistro = ahora,
                UltimoIngreso = ahora
            }, idsRoles);
        }
        else
        {
            await _repositorio.ActualizarUltimoIngresoAsync(usuario.Id, ahora);
        }

        return usuario;
    }

    public async Task<List<string>> ObtenerRolesDeUsuarioAsync(int idUsuario)
    {
        var roles = await _repositorio.ObtenerRolesAsync();
        var relaciones = await _repositorio.ObtenerUsuarioRolesAsync();
        var ids = relaciones.Where(r => r.IdUsuario == idUsuario).Select(r => r.IdRol).ToHashSet();
        return roles.Where(r => ids.Contains(r.Id)).Select(r => r.Nombre).ToList();
    }

    /// <summary>
    /// Permisos efectivos de un conjunto de roles: para cada controlador, el nivel más alto
    /// que otorgue alguno de los roles (Escritura incluye Lectura).
    /// </summary>
    public async Task<Dictionary<string, string>> ObtenerPermisosAsync(IEnumerable<string> nombresRoles)
    {
        var roles = await _repositorio.ObtenerRolesAsync();
        var permisos = await _repositorio.ObtenerPermisosAsync();
        var ids = roles.Where(r => nombresRoles.Contains(r.Nombre)).Select(r => r.Id).ToHashSet();

        return permisos
            .Where(p => ids.Contains(p.IdRol))
            .GroupBy(p => p.Controlador)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(p => NivelesAcceso.Peso(p.NivelAcceso)).First().NivelAcceso);
    }

    public static bool Permite(IReadOnlyDictionary<string, string> permisos, string controlador, string nivel) =>
        permisos.TryGetValue(controlador, out var tiene) && NivelesAcceso.Peso(tiene) >= NivelesAcceso.Peso(nivel);

    public async Task<List<UsuarioConRoles>> ObtenerUsuariosConRolesAsync()
    {
        var usuarios = await _repositorio.ObtenerUsuariosAsync();
        var roles = (await _repositorio.ObtenerRolesAsync()).ToDictionary(r => r.Id, r => r.Nombre);
        var relaciones = await _repositorio.ObtenerUsuarioRolesAsync();

        return usuarios.Select(u => new UsuarioConRoles
        {
            Usuario = u,
            Roles = relaciones.Where(r => r.IdUsuario == u.Id && roles.ContainsKey(r.IdRol)).Select(r => roles[r.IdRol]).ToList()
        }).ToList();
    }

    /// <summary>Cambia los roles de un usuario. Siempre conserva ReadOnly, el perfil base.</summary>
    public async Task AsignarRolesAsync(int idUsuario, IEnumerable<string> nombresRoles)
    {
        var nombres = nombresRoles.Append(Roles.ReadOnly).ToHashSet();
        var roles = await _repositorio.ObtenerRolesAsync();
        await _repositorio.ReemplazarRolesDeUsuarioAsync(idUsuario, roles.Where(r => nombres.Contains(r.Nombre)).Select(r => r.Id));
    }

    public Task<List<PrqRol>> ObtenerRolesAsync() => _repositorio.ObtenerRolesAsync();
    public Task<List<PrqRolPermiso>> ObtenerTodosLosPermisosAsync() => _repositorio.ObtenerPermisosAsync();
    public Task<PrqUsuario?> ObtenerUsuarioAsync(int idUsuario) => _repositorio.ObtenerUsuarioAsync(idUsuario);
}
