namespace Parqueo.Repositorio.Modelos;

/// <summary>Tabla PRQ_Usuarios: personas que han ingresado con un proveedor externo (GitHub).</summary>
public class PrqUsuario
{
    public int Id { get; set; }

    /// <summary>Proveedor de credenciales, por ejemplo "GitHub".</summary>
    public string Proveedor { get; set; } = string.Empty;

    /// <summary>Identificador del usuario en el proveedor (el id numérico de GitHub).</summary>
    public string IdExterno { get; set; } = string.Empty;

    public string NombreUsuario { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Correo { get; set; }
    public DateTime FechaRegistro { get; set; }
    public DateTime? UltimoIngreso { get; set; }
}

/// <summary>Tabla PRQ_Roles: perfiles del sistema.</summary>
public class PrqRol
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

/// <summary>Tabla PRQ_UsuarioRoles: relación muchos a muchos entre usuarios y roles.</summary>
public class PrqUsuarioRol
{
    public int IdUsuario { get; set; }
    public int IdRol { get; set; }
}

/// <summary>
/// Tabla PRQ_RolPermisos: qué puede hacer cada rol en cada controlador.
/// Si un rol no tiene fila para un controlador, no tiene acceso.
/// </summary>
public class PrqRolPermiso
{
    public int Id { get; set; }
    public int IdRol { get; set; }

    /// <summary>Nombre del controlador (ver <see cref="Recursos"/>).</summary>
    public string Controlador { get; set; } = string.Empty;

    /// <summary>"Lectura" o "Escritura" (ver <see cref="NivelesAcceso"/>).</summary>
    public string NivelAcceso { get; set; } = string.Empty;
}

/// <summary>Perfiles del sistema.</summary>
public static class Roles
{
    /// <summary>Perfil por defecto: solo consulta. Es el que recibe todo usuario nuevo y el invitado.</summary>
    public const string ReadOnly = "ReadOnly";
    public const string Cajero = "Cajero";
    public const string Administrador = "Administrador";
}

/// <summary>Controladores protegidos del MVC.</summary>
public static class Recursos
{
    public const string Graficas = "Graficas";
    public const string Parqueos = "Parqueos";
    public const string Automoviles = "Automoviles";
    public const string Ingresos = "Ingresos";
    public const string Usuarios = "Usuarios";

    public static readonly string[] Todos = { Graficas, Parqueos, Automoviles, Ingresos, Usuarios };
}

public static class NivelesAcceso
{
    public const string Lectura = "Lectura";
    public const string Escritura = "Escritura";

    /// <summary>Escritura incluye lectura.</summary>
    public static int Peso(string? nivel) => nivel switch
    {
        Escritura => 2,
        Lectura => 1,
        _ => 0
    };
}

/// <summary>Un usuario con los nombres de sus roles (para la pantalla de administración).</summary>
public class UsuarioConRoles
{
    public PrqUsuario Usuario { get; set; } = new();
    public List<string> Roles { get; set; } = new();
}

/// <summary>Resultado de registrar una salida: el ingreso cerrado y el monto a cobrar.</summary>
public class Cobro
{
    public PrqIngresoAutomovil Ingreso { get; set; } = new();
    public PrqParqueo Parqueo { get; set; } = new();
    public PrqAutomovil? Automovil { get; set; }
    public int HorasCobradas { get; set; }
    public decimal Monto { get; set; }
}

/// <summary>Vehículo que está dentro del parqueo (sin salida), con lo que lleva acumulado.</summary>
public class VehiculoEnParqueo
{
    public PrqIngresoAutomovil Ingreso { get; set; } = new();
    public PrqAutomovil? Automovil { get; set; }
    public int HorasTranscurridas { get; set; }
    public decimal MontoActual { get; set; }
}
