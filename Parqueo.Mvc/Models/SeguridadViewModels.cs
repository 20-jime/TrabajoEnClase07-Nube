using Parqueo.Repositorio.Modelos;

namespace Parqueo.Mvc.Models;

public class IniciarSesionViewModel
{
    public string ReturnUrl { get; set; } = "/";
    public bool GitHubConfigurado { get; set; }
    public bool PermitirIngresoDePrueba { get; set; }
}

public class PerfilViewModel
{
    public PrqUsuario? Usuario { get; set; }
    public string Proveedor { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public Dictionary<string, string> Permisos { get; set; } = new();
}

public class UsuariosViewModel
{
    public List<UsuarioConRoles> Usuarios { get; set; } = new();
    public List<PrqRol> Roles { get; set; } = new();
    public List<PrqRolPermiso> Permisos { get; set; } = new();
    public string FuenteUsuarios { get; set; } = string.Empty;
    public string FuenteRoles { get; set; } = string.Empty;
}

public class EditarRolesViewModel
{
    public PrqUsuario Usuario { get; set; } = new();
    public List<PrqRol> Roles { get; set; } = new();
    public List<string> RolesAsignados { get; set; } = new();
}

public class CajaViewModel
{
    public List<PrqParqueo> Parqueos { get; set; } = new();
    public PrqParqueo? Parqueo { get; set; }
    public List<VehiculoEnParqueo> Vehiculos { get; set; } = new();
    public bool PuedeRegistrar { get; set; }
}

public class EntradaViewModel
{
    public PrqParqueo Parqueo { get; set; } = new();
    public List<PrqAutomovil> Automoviles { get; set; } = new();
}
