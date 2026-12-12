using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Implementaciones;

/// <summary>
/// Envía cada consulta de seguridad a la base de datos o a JSON según appsettings.json:
/// "Usuarios" (usuarios y su relación con roles) y "Roles" (catálogo de roles y permisos).
/// </summary>
public class UsuarioRepositorioSelector : IUsuarioRepositorio
{
    private readonly IServiceProvider _servicios;
    private readonly OpcionesRepositorio _opciones;

    public UsuarioRepositorioSelector(IServiceProvider servicios, IOptions<OpcionesRepositorio> opciones)
    {
        _servicios = servicios;
        _opciones = opciones.Value;
    }

    public string NombreFuente => "Selector";

    public string FuentePara(string operacion) => _opciones.FuentePara(operacion);

    private IUsuarioRepositorio Repo(string operacion) =>
        _servicios.GetRequiredKeyedService<IUsuarioRepositorio>(FuentePara(operacion));

    private IUsuarioRepositorio Usuarios => Repo(OperacionesRepositorio.Usuarios);
    private IUsuarioRepositorio Roles => Repo(OperacionesRepositorio.Roles);

    public Task<PrqUsuario?> BuscarUsuarioExternoAsync(string proveedor, string idExterno) => Usuarios.BuscarUsuarioExternoAsync(proveedor, idExterno);
    public Task<PrqUsuario?> ObtenerUsuarioAsync(int idUsuario) => Usuarios.ObtenerUsuarioAsync(idUsuario);
    public Task<List<PrqUsuario>> ObtenerUsuariosAsync() => Usuarios.ObtenerUsuariosAsync();
    public Task<PrqUsuario> CrearUsuarioAsync(PrqUsuario usuario, IEnumerable<int> idsRoles) => Usuarios.CrearUsuarioAsync(usuario, idsRoles);
    public Task ActualizarUltimoIngresoAsync(int idUsuario, DateTime fecha) => Usuarios.ActualizarUltimoIngresoAsync(idUsuario, fecha);
    public Task<List<PrqUsuarioRol>> ObtenerUsuarioRolesAsync() => Usuarios.ObtenerUsuarioRolesAsync();
    public Task ReemplazarRolesDeUsuarioAsync(int idUsuario, IEnumerable<int> idsRoles) => Usuarios.ReemplazarRolesDeUsuarioAsync(idUsuario, idsRoles);

    public Task<List<PrqRol>> ObtenerRolesAsync() => Roles.ObtenerRolesAsync();
    public Task<List<PrqRolPermiso>> ObtenerPermisosAsync() => Roles.ObtenerPermisosAsync();
}
