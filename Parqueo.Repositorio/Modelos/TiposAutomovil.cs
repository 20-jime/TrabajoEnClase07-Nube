namespace Parqueo.Repositorio.Modelos;

/// <summary>
/// Tipos de automóvil. Las gráficas de detalle son Sedán y 4x4;
/// todo lo demás (Moto u otro tipo que se agregue) cae en "Otros".
/// </summary>
public static class TiposAutomovil
{
    public const string Sedan = "Sedán";
    public const string CuatroPorCuatro = "4x4";
    public const string Moto = "Moto";
}

public enum TipoMovimiento
{
    Entrada,
    Salida
}
