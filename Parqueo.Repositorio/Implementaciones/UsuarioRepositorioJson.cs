using System.Text.Json;
using Microsoft.Extensions.Options;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Implementaciones;

/// <summary>
/// Tablas de seguridad en archivos JSON:
/// prq_usuarios.json, prq_usuario_roles.json, prq_roles.json y prq_rol_permisos.json.
/// </summary>
public class UsuarioRepositorioJson : IUsuarioRepositorio
{
    private const string ArchivoUsuarios = "prq_usuarios.json";
    private const string ArchivoUsuarioRoles = "prq_usuario_roles.json";
    private const string ArchivoRoles = "prq_roles.json";
    private const string ArchivoPermisos = "prq_rol_permisos.json";

    private static readonly SemaphoreSlim Candado = new(1, 1);
    private static readonly JsonSerializerOptions OpcionesJson = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };

    private readonly string _carpeta;

    public UsuarioRepositorioJson(IOptions<OpcionesRepositorio> opciones) =>
        _carpeta = opciones.Value.RutaArchivosJsonAbsoluta;

    public string NombreFuente => FuentesDeDatos.Json;

    public async Task<PrqUsuario?> BuscarUsuarioExternoAsync(string proveedor, string idExterno) =>
        (await LeerAsync<PrqUsuario>(ArchivoUsuarios)).FirstOrDefault(u => u.Proveedor == proveedor && u.IdExterno == idExterno);

    public async Task<PrqUsuario?> ObtenerUsuarioAsync(int idUsuario) =>
        (await LeerAsync<PrqUsuario>(ArchivoUsuarios)).FirstOrDefault(u => u.Id == idUsuario);

    public async Task<List<PrqUsuario>> ObtenerUsuariosAsync() =>
        (await LeerAsync<PrqUsuario>(ArchivoUsuarios)).OrderBy(u => u.NombreUsuario).ToList();

    public async Task<PrqUsuario> CrearUsuarioAsync(PrqUsuario usuario, IEnumerable<int> idsRoles)
    {
        await Candado.WaitAsync();
        try
        {
            var usuarios = await LeerAsync<PrqUsuario>(ArchivoUsuarios);
            usuario.Id = usuarios.Count == 0 ? 1 : usuarios.Max(u => u.Id) + 1;
            usuarios.Add(usuario);
            await EscribirAsync(ArchivoUsuarios, usuarios);

            var relaciones = await LeerAsync<PrqUsuarioRol>(ArchivoUsuarioRoles);
            relaciones.AddRange(idsRoles.Distinct().Select(r => new PrqUsuarioRol { IdUsuario = usuario.Id, IdRol = r }));
            await EscribirAsync(ArchivoUsuarioRoles, relaciones);
            return usuario;
        }
        finally { Candado.Release(); }
    }

    public async Task ActualizarUltimoIngresoAsync(int idUsuario, DateTime fecha)
    {
        await Candado.WaitAsync();
        try
        {
            var usuarios = await LeerAsync<PrqUsuario>(ArchivoUsuarios);
            var usuario = usuarios.FirstOrDefault(u => u.Id == idUsuario);
            if (usuario is null) return;
            usuario.UltimoIngreso = fecha;
            await EscribirAsync(ArchivoUsuarios, usuarios);
        }
        finally { Candado.Release(); }
    }

    public Task<List<PrqUsuarioRol>> ObtenerUsuarioRolesAsync() => LeerAsync<PrqUsuarioRol>(ArchivoUsuarioRoles);

    public async Task ReemplazarRolesDeUsuarioAsync(int idUsuario, IEnumerable<int> idsRoles)
    {
        await Candado.WaitAsync();
        try
        {
            var relaciones = await LeerAsync<PrqUsuarioRol>(ArchivoUsuarioRoles);
            relaciones.RemoveAll(r => r.IdUsuario == idUsuario);
            relaciones.AddRange(idsRoles.Distinct().Select(r => new PrqUsuarioRol { IdUsuario = idUsuario, IdRol = r }));
            await EscribirAsync(ArchivoUsuarioRoles, relaciones);
        }
        finally { Candado.Release(); }
    }

    public async Task<List<PrqRol>> ObtenerRolesAsync() =>
        (await LeerAsync<PrqRol>(ArchivoRoles)).OrderBy(r => r.Id).ToList();

    public Task<List<PrqRolPermiso>> ObtenerPermisosAsync() => LeerAsync<PrqRolPermiso>(ArchivoPermisos);

    private async Task<List<T>> LeerAsync<T>(string archivo)
    {
        var ruta = Path.Combine(_carpeta, archivo);
        if (!File.Exists(ruta)) return new List<T>();
        await using var flujo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<List<T>>(flujo, OpcionesJson) ?? new List<T>();
    }

    private async Task EscribirAsync<T>(string archivo, List<T> datos)
    {
        Directory.CreateDirectory(_carpeta);
        var ruta = Path.Combine(_carpeta, archivo);
        var temporal = ruta + ".tmp";
        await using (var flujo = File.Create(temporal))
        {
            await JsonSerializer.SerializeAsync(flujo, datos, OpcionesJson);
        }
        File.Move(temporal, ruta, overwrite: true);
    }
}
