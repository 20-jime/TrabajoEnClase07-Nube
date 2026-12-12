using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Parqueo.Repositorio.Configuracion;
using Parqueo.Repositorio.Contexto;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Implementaciones;

/// <summary>
/// Crea la base de datos SQLite (archivo parqueo.db) la primera vez que se ejecuta el proyecto
/// y la llena con datos de prueba: los parqueos y automóviles se copian de los archivos JSON,
/// y los ingresos se generan para los últimos 10 días y para hoy hasta la hora actual.
/// No hace falta instalar ningún servidor de base de datos.
/// </summary>
public static class InicializadorBaseDatos
{
    private static readonly int[] PesoPorHora = { 1, 1, 0, 0, 1, 2, 5, 9, 12, 10, 8, 9, 11, 10, 8, 8, 9, 11, 10, 7, 5, 4, 2, 1 };

    public static async Task InicializarAsync(IServiceProvider servicios)
    {
        // El API y el MVC arrancan al mismo tiempo: el Mutex evita que los dos creen la base a la vez.
        using var mutex = new Mutex(false, "ParqueoTiempoReal_InicializarBaseDatos");
        var tengoMutex = mutex.WaitOne(TimeSpan.FromSeconds(30));
        try
        {
            using var alcance = servicios.CreateScope();
            var contexto = alcance.ServiceProvider.GetRequiredService<ParqueoDbContext>();
            var opciones = alcance.ServiceProvider.GetRequiredService<IOptions<OpcionesRepositorio>>().Value;

            await contexto.Database.EnsureCreatedAsync();

            // Si el archivo parqueo.db viene del Trabajo en Clase 05 no tiene las tablas de seguridad:
            // EnsureCreated no agrega tablas a una base existente, así que se vuelve a crear.
            try
            {
                await contexto.Roles.AnyAsync();
            }
            catch (Exception)
            {
                await contexto.Database.EnsureDeletedAsync();
                await contexto.Database.EnsureCreatedAsync();
            }

            var carpeta = opciones.RutaArchivosJsonAbsoluta;

            // Roles y permisos (copiados de prq_roles.json y prq_rol_permisos.json)
            if (!await contexto.Roles.AnyAsync())
            {
                contexto.Roles.AddRange(LeerJson<PrqRol>(carpeta, "prq_roles.json"));
                await contexto.SaveChangesAsync();
                contexto.RolPermisos.AddRange(LeerJson<PrqRolPermiso>(carpeta, "prq_rol_permisos.json"));
                await contexto.SaveChangesAsync();
            }

            // Parqueos, automóviles e ingresos de prueba
            if (!await contexto.Parqueos.AnyAsync())
            {
                contexto.Parqueos.AddRange(LeerJson<PrqParqueo>(carpeta, "prq_parqueos.json"));
                var automoviles = LeerJson<PrqAutomovil>(carpeta, "prq_automoviles.json");
                contexto.Automoviles.AddRange(automoviles);
                await contexto.SaveChangesAsync();

                var idsParqueos = await contexto.Parqueos.Select(p => p.Id).ToListAsync();
                contexto.IngresoAutomoviles.AddRange(GenerarIngresos(idsParqueos, automoviles.Select(a => a.Id).ToList()));
                await contexto.SaveChangesAsync();
            }
        }
        finally
        {
            if (tengoMutex) mutex.ReleaseMutex();
        }
    }

    private static List<T> LeerJson<T>(string carpeta, string archivo)
    {
        var texto = File.ReadAllText(Path.Combine(carpeta, archivo));
        return JsonSerializer.Deserialize<List<T>>(texto, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
    }

    private static List<PrqIngresoAutomovil> GenerarIngresos(List<int> parqueos, List<int> automoviles)
    {
        var azar = new Random(2026);
        var ahora = DateTime.Now;
        var ingresos = new List<PrqIngresoAutomovil>();

        for (var dias = 10; dias >= 0; dias--)
        {
            var fecha = DateTime.Today.AddDays(-dias);
            foreach (var idParqueo in parqueos)
            {
                for (var hora = 0; hora < 24; hora++)
                {
                    var cantidad = (int)Math.Round(PesoPorHora[hora] * (0.3 + azar.NextDouble() * 0.4));
                    for (var i = 0; i < cantidad; i++)
                    {
                        var entrada = fecha.AddHours(hora).AddMinutes(azar.Next(60));
                        if (entrada > ahora) continue;          // nada en el futuro

                        var salida = entrada.AddMinutes(20 + azar.Next(240));
                        ingresos.Add(new PrqIngresoAutomovil
                        {
                            IdParqueo = idParqueo,
                            IdAutomovil = automoviles[azar.Next(automoviles.Count)],
                            FechaHoraEntrada = entrada,
                            FechaHoraSalida = salida <= ahora ? salida : null   // si no ha salido, queda vacío
                        });
                    }
                }
            }
        }
        return ingresos;
    }
}
