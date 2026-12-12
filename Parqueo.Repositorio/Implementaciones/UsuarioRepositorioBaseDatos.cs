using Microsoft.EntityFrameworkCore;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Contexto;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Implementaciones;

/// <summary>Tablas de seguridad en la base de datos (SQLite) con Entity Framework Core.</summary>
public class UsuarioRepositorioBaseDatos : IUsuarioRepositorio
{
    private readonly ParqueoDbContext _contexto;

    public UsuarioRepositorioBaseDatos(ParqueoDbContext contexto) => _contexto = contexto;

    public string NombreFuente => FuentesDeDatos.BaseDatos;

    public Task<PrqUsuario?> BuscarUsuarioExternoAsync(string proveedor, string idExterno) =>
        _contexto.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Proveedor == proveedor && u.IdExterno == idExterno);

    public Task<PrqUsuario?> ObtenerUsuarioAsync(int idUsuario) =>
        _contexto.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == idUsuario);

    public Task<List<PrqUsuario>> ObtenerUsuariosAsync() =>
        _contexto.Usuarios.AsNoTracking().OrderBy(u => u.NombreUsuario).ToListAsync();

    public async Task<PrqUsuario> CrearUsuarioAsync(PrqUsuario usuario, IEnumerable<int> idsRoles)
    {
        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync();
        _contexto.UsuarioRoles.AddRange(idsRoles.Distinct().Select(r => new PrqUsuarioRol { IdUsuario = usuario.Id, IdRol = r }));
        await _contexto.SaveChangesAsync();
        return usuario;
    }

    public async Task ActualizarUltimoIngresoAsync(int idUsuario, DateTime fecha)
    {
        var usuario = await _contexto.Usuarios.FirstOrDefaultAsync(u => u.Id == idUsuario);
        if (usuario is null) return;
        usuario.UltimoIngreso = fecha;
        await _contexto.SaveChangesAsync();
    }

    public Task<List<PrqUsuarioRol>> ObtenerUsuarioRolesAsync() =>
        _contexto.UsuarioRoles.AsNoTracking().ToListAsync();

    public async Task ReemplazarRolesDeUsuarioAsync(int idUsuario, IEnumerable<int> idsRoles)
    {
        var actuales = await _contexto.UsuarioRoles.Where(ur => ur.IdUsuario == idUsuario).ToListAsync();
        _contexto.UsuarioRoles.RemoveRange(actuales);
        _contexto.UsuarioRoles.AddRange(idsRoles.Distinct().Select(r => new PrqUsuarioRol { IdUsuario = idUsuario, IdRol = r }));
        await _contexto.SaveChangesAsync();
    }

    public Task<List<PrqRol>> ObtenerRolesAsync() =>
        _contexto.Roles.AsNoTracking().OrderBy(r => r.Id).ToListAsync();

    public Task<List<PrqRolPermiso>> ObtenerPermisosAsync() =>
        _contexto.RolPermisos.AsNoTracking().ToListAsync();
}
