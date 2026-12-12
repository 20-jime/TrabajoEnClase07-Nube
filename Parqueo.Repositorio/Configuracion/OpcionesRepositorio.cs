namespace Parqueo.Repositorio.Configuracion;

public static class FuentesDeDatos
{
    public const string BaseDatos = "BaseDatos";
    public const string Json = "Json";
}

/// <summary>Operaciones del repositorio que se pueden dirigir a una fuente distinta desde appsettings.json.</summary>
public static class OperacionesRepositorio
{
    public const string Provincias = "Provincias";
    public const string Parqueos = "Parqueos";
    public const string Automoviles = "Automoviles";
    public const string Estadisticas = "Estadisticas";
    public const string Ingresos = "Ingresos";
    public const string Usuarios = "Usuarios";
    public const string Roles = "Roles";
}

/// <summary>Sección "Repositorio" de appsettings.json.</summary>
public class OpcionesRepositorio
{
    public const string Seccion = "Repositorio";

    /// <summary>Carpeta de los archivos JSON. Si es relativa, se toma desde la raíz del proyecto (ContentRoot).</summary>
    public string RutaArchivosJson { get; set; } = "../Datos";

    /// <summary>Fuente por operación, por ejemplo { "Provincias": "Json", "Estadisticas": "BaseDatos" }.</summary>
    public Dictionary<string, string> FuentesPorOperacion { get; set; } = new();

    /// <summary>Fuente a usar para una operación que no aparezca en <see cref="FuentesPorOperacion"/>.</summary>
    public string FuentePorDefecto { get; set; } = FuentesDeDatos.BaseDatos;

    /// <summary>Se calcula al arrancar a partir de <see cref="RutaArchivosJson"/>.</summary>
    public string RutaArchivosJsonAbsoluta { get; set; } = string.Empty;

    public string FuentePara(string operacion) =>
        FuentesPorOperacion.TryGetValue(operacion, out var fuente) ? fuente : FuentePorDefecto;
}
