namespace Parqueo.Repositorio.Modelos;

/// <summary>Tabla PRQ_Automoviles.</summary>
public class PrqAutomovil
{
    public int Id { get; set; }
    public string Color { get; set; } = string.Empty;
    public int Anio { get; set; }
    public string Fabricante { get; set; } = string.Empty;

    /// <summary>Sedán, 4x4 o Moto (ver <see cref="TiposAutomovil"/>).</summary>
    public string Tipo { get; set; } = string.Empty;
}
