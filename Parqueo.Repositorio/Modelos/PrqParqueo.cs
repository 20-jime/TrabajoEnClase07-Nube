namespace Parqueo.Repositorio.Modelos;

/// <summary>Tabla PRQ_Parqueos.</summary>
public class PrqParqueo
{
    public int Id { get; set; }
    public string NombreProvincia { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public decimal PrecioPorHora { get; set; }
}
