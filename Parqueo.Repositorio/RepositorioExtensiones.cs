using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Implementaciones;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;
using Parqueo.Repositorio.Servicios;
#if !VERIFICACION_LOCAL
using Microsoft.EntityFrameworkCore;
using Parqueo.Repositorio.Contexto;
#endif

namespace Parqueo.Repositorio;

public static class RepositorioExtensiones
{
    /// <summary>
    /// Registra el repositorio de parqueos. Lo usan tanto Parqueo.Api como Parqueo.Mvc,
    /// así ambos proyectos consultan a través de las mismas clases de repositorio.
    /// </summary>
    public static IServiceCollection AddRepositorioParqueo(
        this IServiceCollection services, IConfiguration configuracion, IHostEnvironment entorno)
    {
        services.Configure<OpcionesRepositorio>(configuracion.GetSection(OpcionesRepositorio.Seccion));
        services.PostConfigure<OpcionesRepositorio>(o =>
        {
            o.RutaArchivosJsonAbsoluta = Path.GetFullPath(
                Path.IsPathRooted(o.RutaArchivosJson)
                    ? o.RutaArchivosJson
                    : Path.Combine(entorno.ContentRootPath, o.RutaArchivosJson));
        });

#if !VERIFICACION_LOCAL
        // SQLite: la base es un archivo. Si la ruta es relativa se toma desde la raíz del proyecto,
        // así el API y el MVC usan el mismo archivo (por defecto ../Datos/parqueo.db).
        var rutaBaseDatos = configuracion.GetConnectionString("ParqueoDb") ?? "../Datos/parqueo.db";
        if (!Path.IsPathRooted(rutaBaseDatos))
            rutaBaseDatos = Path.GetFullPath(Path.Combine(entorno.ContentRootPath, rutaBaseDatos));
        services.AddDbContext<ParqueoDbContext>(opciones => opciones.UseSqlite($"Data Source={rutaBaseDatos}"));
        services.AddKeyedScoped<IParqueoRepositorio, ParqueoRepositorioBaseDatos>(FuentesDeDatos.BaseDatos);
        services.AddKeyedScoped<IUsuarioRepositorio, UsuarioRepositorioBaseDatos>(FuentesDeDatos.BaseDatos);
#endif
        services.AddKeyedScoped<IParqueoRepositorio, ParqueoRepositorioJson>(FuentesDeDatos.Json);
        services.AddScoped<ParqueoRepositorioSelector>();
        services.AddScoped<IParqueoRepositorio>(sp => sp.GetRequiredService<ParqueoRepositorioSelector>());

        // Seguridad (usuarios, roles y permisos)
        services.AddKeyedScoped<IUsuarioRepositorio, UsuarioRepositorioJson>(FuentesDeDatos.Json);
        services.AddScoped<UsuarioRepositorioSelector>();
        services.AddScoped<IUsuarioRepositorio>(sp => sp.GetRequiredService<UsuarioRepositorioSelector>());
        services.AddScoped<ServicioSeguridad>();
        services.AddScoped<ServicioCaja>();

        return services;
    }

    /// <summary>
    /// Crea y llena la base SQLite si todavía no existe. Se llama una vez al arrancar el API y el MVC.
    /// </summary>
    public static async Task InicializarBaseDatosParqueoAsync(this IServiceProvider servicios)
    {
        // En la nube la carpeta de datos empieza vacía: se copian los JSON que vienen con la publicación.
        var opciones = servicios.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpcionesRepositorio>>().Value;
        CopiarArchivosIniciales(Path.Combine(AppContext.BaseDirectory, "DatosIniciales"), opciones.RutaArchivosJsonAbsoluta);

#if !VERIFICACION_LOCAL
        await InicializadorBaseDatos.InicializarAsync(servicios);
#else
        await Task.CompletedTask;
#endif
    }

    /// <summary>
    /// Copia a la carpeta de datos los archivos JSON iniciales que todavía no existan.
    /// Localmente no hace nada (los archivos ya están en ../Datos); en Azure llena /home/datos la primera vez.
    /// </summary>
    public static void CopiarArchivosIniciales(string origen, string destino)
    {
        if (!Directory.Exists(origen)) return;
        Directory.CreateDirectory(destino);
        foreach (var archivo in Directory.GetFiles(origen, "*.json"))
        {
            var final = Path.Combine(destino, Path.GetFileName(archivo));
            if (!File.Exists(final)) File.Copy(archivo, final);
        }
    }

    /// <summary>
    /// Arma la respuesta completa (nombre del parqueo + 24 horas) llamando a los métodos del repositorio.
    /// Devuelve null si el parqueo no existe.
    /// </summary>
    public static async Task<EstadisticasParqueo?> ObtenerEstadisticasAsync(
        this IParqueoRepositorio repositorio, int idParqueo, DateTime fecha, TipoMovimiento movimiento)
    {
        var parqueo = await repositorio.ObtenerParqueoAsync(idParqueo);
        if (parqueo is null) return null;

        var horas = movimiento == TipoMovimiento.Entrada
            ? await repositorio.ObtenerEstadisticasEntradaPorHoraAsync(idParqueo, fecha)
            : await repositorio.ObtenerEstadisticasSalidaPorHoraAsync(idParqueo, fecha);

        return new EstadisticasParqueo
        {
            IdParqueo = parqueo.Id,
            NombreParqueo = parqueo.Nombre,
            Fecha = fecha.Date,
            Movimiento = movimiento.ToString(),
            FuenteDatos = repositorio is ParqueoRepositorioSelector selector
                ? selector.FuentePara(OperacionesRepositorio.Estadisticas)
                : repositorio.NombreFuente,
            Horas = horas
        };
    }
}
