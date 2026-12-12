using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Implementaciones;

/// <summary>Lógica común para armar las 24 horas del día y clasificar por tipo.</summary>
public static class CalculadoraEstadisticas
{
    /// <summary>Crea la lista de 24 horas (0-23) y copia los valores agrupados que vengan de la consulta.</summary>
    public static List<EstadisticaPorHora> CompletarHorasDelDia(IEnumerable<EstadisticaPorHora> agrupadas)
    {
        var porHora = agrupadas.ToDictionary(e => e.Hora);
        return Enumerable.Range(0, 24)
            .Select(h => porHora.TryGetValue(h, out var e) ? e : new EstadisticaPorHora { Hora = h })
            .ToList();
    }

    /// <summary>Agrupa en memoria pares (fecha del movimiento, tipo de automóvil). Usado por el repositorio JSON.</summary>
    public static List<EstadisticaPorHora> AgruparPorHora(IEnumerable<(DateTime Momento, string Tipo)> movimientos)
    {
        var agrupadas = movimientos
            .GroupBy(m => m.Momento.Hour)
            .Select(g => new EstadisticaPorHora
            {
                Hora = g.Key,
                Total = g.Count(),
                Sedan = g.Count(m => m.Tipo == TiposAutomovil.Sedan),
                CuatroPorCuatro = g.Count(m => m.Tipo == TiposAutomovil.CuatroPorCuatro),
                Otros = g.Count(m => m.Tipo != TiposAutomovil.Sedan && m.Tipo != TiposAutomovil.CuatroPorCuatro)
            });

        return CompletarHorasDelDia(agrupadas);
    }
}
